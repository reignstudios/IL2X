namespace System.Text.Json
{
	/// <summary>
	/// What a <see cref="Utf8JsonReader"/> has to remember between two pieces of JSON text, for text that
	/// arrives in pieces.
	/// </summary>
	public readonly struct JsonReaderState
	{
		internal readonly JsonReaderOptions _options;
		internal readonly ulong _stackBits;
		internal readonly bool[]? _stackDeep;
		internal readonly int _depth;
		internal readonly bool _inObject;
		internal readonly bool _afterComma;
		internal readonly JsonTokenType _tokenType;
		internal readonly JsonTokenType _last;
		internal readonly long _line;
		internal readonly long _positionInLine;

		public JsonReaderState(JsonReaderOptions options = default)
		{
			_options = options;
			_stackBits = 0;
			_stackDeep = null;
			_depth = 0;
			_inObject = false;
			_afterComma = false;
			_tokenType = JsonTokenType.None;
			_last = JsonTokenType.None;
			_line = 0;
			_positionInLine = 0;
		}

		internal JsonReaderState(JsonReaderOptions options, ulong stackBits, bool[]? stackDeep, int depth, bool inObject, bool afterComma, JsonTokenType tokenType, JsonTokenType last,
			long line, long positionInLine)
		{
			_options = options;
			_stackBits = stackBits;
			_stackDeep = stackDeep;
			_depth = depth;
			_inObject = inObject;
			_afterComma = afterComma;
			_tokenType = tokenType;
			_last = last;
			_line = line;
			_positionInLine = positionInLine;
		}

		public JsonReaderOptions Options => _options;
	}

	/// <summary>
	/// Reads JSON text that is UTF-8 token by token, forward only, and checks while doing so that the text is
	/// JSON (RFC 8259): <see cref="JsonException"/> with the line and the position where it is not.
	///
	/// Deviations from .NET:
	/// - The text is one span; there is no ReadOnlySequence (HasValueSequence is always false).
	/// - Strings are not checked to be valid UTF-8; bytes that are not become U+FFFD in GetString.
	/// - No Decimal, and no GetSByte, GetUInt16 and their kind beyond the ones below.
	/// - The messages of the exceptions follow .NET for the usual mistakes but not for each one.
	/// </summary>
	public ref struct Utf8JsonReader
	{
		private const int DefaultMaxDepth = 64;

		private ReadOnlySpan<byte> _buffer;
		private readonly bool _isFinalBlock;
		private readonly JsonReaderOptions _options;
		private readonly long _lineBase;
		private readonly long _positionBase;

		private int _position;
		private int _tokenStart;
		private int _valueStart;
		private int _valueLength;
		private bool _valueIsEscaped;

		/// <summary>The token last read, and the last one that was not a comment (for what may follow).</summary>
		private JsonTokenType _tokenType;
		private JsonTokenType _last;
		private bool _afterComma;

		/// <summary>Whether each open object or array is an object: the first 64 as bits, deeper ones in an array.</summary>
		private ulong _stackBits;
		private bool[]? _stackDeep;
		private int _depth;
		private bool _inObject;

		public Utf8JsonReader(ReadOnlySpan<byte> jsonData, JsonReaderOptions options = default) : this(jsonData, true, new JsonReaderState(options))
		{
		}

		public Utf8JsonReader(ReadOnlySpan<byte> jsonData, bool isFinalBlock, JsonReaderState state)
		{
			_buffer = jsonData;
			_isFinalBlock = isFinalBlock;
			_options = state._options;
			_lineBase = state._line;
			_positionBase = state._positionInLine;
			_position = 0;
			_tokenStart = 0;
			_valueStart = 0;
			_valueLength = 0;
			_valueIsEscaped = false;
			_tokenType = state._tokenType;
			_last = state._last;
			_afterComma = state._afterComma;
			_stackBits = state._stackBits;
			_stackDeep = state._stackDeep;
			_depth = state._depth;
			_inObject = state._inObject;
		}

		public JsonTokenType TokenType => _tokenType;

		/// <summary>The bytes of the token: for strings and property names what is between the quotes, as written.</summary>
		public ReadOnlySpan<byte> ValueSpan => _buffer.Slice(_valueStart, _valueLength);

		/// <summary>Whether the string or the property name contains escape sequences.</summary>
		public bool ValueIsEscaped => _valueIsEscaped;

		public bool HasValueSequence => false;
		public long BytesConsumed => _position;
		public long TokenStartIndex => _tokenStart;
		public bool IsFinalBlock => _isFinalBlock;

		/// <summary>The number of objects and arrays the token is inside of; a start and its end have the depth of what surrounds them.</summary>
		public int CurrentDepth => _tokenType == JsonTokenType.StartObject || _tokenType == JsonTokenType.StartArray ? _depth - 1 : _depth;

		public JsonReaderState CurrentState
		{
			get
			{
				GetPosition(_position, out long line, out long positionInLine);
				return new JsonReaderState(_options, _stackBits, _stackDeep, _depth, _inObject, _afterComma, _tokenType, _last, line, positionInLine);
			}
		}

		internal JsonReaderOptions Options => _options;

		/// <summary>The text from an offset of the buffer to another (for values that are taken as they are).</summary>
		internal ReadOnlySpan<byte> Slice(int start, int end) => _buffer.Slice(start, end - start);

		// ---- errors ----

		private void GetPosition(int offset, out long line, out long positionInLine)
		{
			JsonHelpers.GetPosition(_buffer, offset, out long lines, out long position);
			line = _lineBase + lines;
			positionInLine = lines == 0 ? _positionBase + position : position;
		}

		private JsonException Error(string message, int offset)
		{
			GetPosition(offset, out long line, out long positionInLine);
			JsonException error = JsonException.Create(message);
			error.LineNumber = line;
			error.BytePositionInLine = positionInLine;
			return error;
		}

		/// <summary>An exception of the serializer that says where in the text the reader is.</summary>
		internal JsonException ErrorHere(string message)
		{
			return Error(message, _position);
		}

		internal void GetCurrentPosition(out long line, out long positionInLine) => GetPosition(_position, out line, out positionInLine);

		private static string Show(byte value)
		{
			if (value >= 0x20 && value < 0x7F) return "'" + ((char)value).ToString() + "'";
			return "'0x" + value.ToString("X2") + "'";
		}

		// ---- reading ----

		/// <summary>
		/// Goes to the next token. False at the end of the text; for text in pieces also when the token is not
		/// complete in this piece (nothing is consumed then).
		/// </summary>
		public bool Read()
		{
			Utf8JsonReader saved = this;
			if (ReadCore()) return true;

			// nothing was read: the last token stays. At the end of the text what follows it (white space,
			// comments) counts as consumed, like in .NET; of a piece nothing does.
			int position = _position;
			this = saved;
			if (_isFinalBlock) _position = position;
			return false;
		}

		private void SkipWhiteSpace()
		{
			while (_position < _buffer.Length)
			{
				byte c = _buffer[_position];
				if (c != (byte)' ' && c != (byte)'\n' && c != (byte)'\r' && c != (byte)'\t') break;
				++_position;
			}
		}

		private bool AtEnd()
		{
			if (!_isFinalBlock) return false;

			if (_last == JsonTokenType.None && _depth == 0)
			{
				throw Error("The input does not contain any JSON tokens. Expected the input to start with a valid JSON token, when isFinalBlock is true.", _position);
			}
			if (_depth != 0) throw Error("Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed.", _position);
			return false;
		}

		private bool ReadCore()
		{
			while (true)
			{
				SkipWhiteSpace();
				if (_position >= _buffer.Length) return AtEnd();

				byte c = _buffer[_position];
				if (c == (byte)'/' && _options.CommentHandling != JsonCommentHandling.Disallow)
				{
					if (!ReadComment()) return false;
					if (_options.CommentHandling == JsonCommentHandling.Allow)
					{
						_tokenType = JsonTokenType.Comment;
						return true;
					}
					continue;
				}

				if (_afterComma)
				{
					if (_inObject)
					{
						if (c == (byte)'}')
						{
							if (!_options.AllowTrailingCommas) throw Error("The JSON object contains a trailing comma at the end which is not supported in this mode. Change the reader options.", _position);
							return ReadEnd(true);
						}
						if (c != (byte)'"') throw Error(Show(c) + " is an invalid start of a property name. Expected a '\"'.", _position);
						return ReadPropertyName();
					}

					if (c == (byte)']')
					{
						if (!_options.AllowTrailingCommas) throw Error("The JSON array contains a trailing comma at the end which is not supported in this mode. Change the reader options.", _position);
						return ReadEnd(false);
					}
					return ReadValue(c);
				}

				switch (_last)
				{
					case JsonTokenType.None:
					case JsonTokenType.PropertyName:
						return ReadValue(c);

					case JsonTokenType.StartObject:
						if (c == (byte)'}') return ReadEnd(true);
						if (c != (byte)'"') throw Error(Show(c) + " is an invalid start of a property name. Expected a '\"'.", _position);
						return ReadPropertyName();

					case JsonTokenType.StartArray:
						if (c == (byte)']') return ReadEnd(false);
						return ReadValue(c);

					default:
						if (_depth == 0)
						{
							if (_options.AllowMultipleValues) return ReadValue(c);
							throw Error(Show(c) + " is invalid after a single JSON value. Expected end of data.", _position);
						}

						if (c == (byte)',')
						{
							++_position;
							_afterComma = true;
							continue;
						}
						if (c == (byte)'}' && _inObject) return ReadEnd(true);
						if (c == (byte)']' && !_inObject) return ReadEnd(false);
						throw Error(Show(c) + " is invalid after a value. Expected either ',', '}', or ']'.", _position);
				}
			}
		}

		private void Token(JsonTokenType tokenType, int valueStart, int valueLength, bool escaped)
		{
			_tokenType = tokenType;
			_last = tokenType;
			_afterComma = false;
			_valueStart = valueStart;
			_valueLength = valueLength;
			_valueIsEscaped = escaped;
		}

		private void Push(bool isObject)
		{
			if (_depth < 64)
			{
				if (isObject) _stackBits |= 1UL << _depth;
				else _stackBits &= ~(1UL << _depth);
			}
			else
			{
				int index = _depth - 64;
				if (_stackDeep == null) _stackDeep = new bool[64];
				else if (index == _stackDeep.Length) Array.Resize(ref _stackDeep, index * 2);
				_stackDeep[index] = isObject;
			}
			++_depth;
			_inObject = isObject;
		}

		private bool ReadEnd(bool isObject)
		{
			_tokenStart = _position;
			--_depth;
			if (_depth == 0) _inObject = false;
			else if (_depth <= 64) _inObject = (_stackBits & (1UL << (_depth - 1))) != 0;
			else _inObject = _stackDeep![_depth - 65];

			Token(isObject ? JsonTokenType.EndObject : JsonTokenType.EndArray, _position, 1, false);
			++_position;
			return true;
		}

		private bool ReadValue(byte c)
		{
			_tokenStart = _position;
			switch (c)
			{
				case (byte)'{':
				case (byte)'[':
				{
					int maxDepth = _options.MaxDepth == 0 ? DefaultMaxDepth : _options.MaxDepth;
					if (_depth >= maxDepth)
					{
						throw Error("The maximum configured depth of " + maxDepth + " has been exceeded. Cannot read next JSON " + (c == (byte)'{' ? "object" : "array") + ".", _position);
					}

					Push(c == (byte)'{');
					Token(c == (byte)'{' ? JsonTokenType.StartObject : JsonTokenType.StartArray, _position, 1, false);
					++_position;
					return true;
				}

				case (byte)'"':
				{
					if (!ScanString(out int end, out bool escaped)) return false;
					Token(JsonTokenType.String, _position + 1, end - _position - 1, escaped);
					_position = end + 1;
					return true;
				}

				case (byte)'t': return ReadLiteral("true", JsonTokenType.True);
				case (byte)'f': return ReadLiteral("false", JsonTokenType.False);
				case (byte)'n': return ReadLiteral("null", JsonTokenType.Null);

				default:
					if (c == (byte)'-' || (c >= (byte)'0' && c <= (byte)'9')) return ReadNumber();
					throw Error(Show(c) + " is an invalid start of a value.", _position);
			}
		}

		private bool ReadLiteral(string literal, JsonTokenType tokenType)
		{
			for (int i = 0; i != literal.Length; ++i)
			{
				bool atEnd = _position + i >= _buffer.Length;
				if (atEnd && !_isFinalBlock) return false;
				if (atEnd || _buffer[_position + i] != (byte)literal[i])
				{
					// like .NET: the message shows what is there in place of the literal
					int length = Math.Min(literal.Length, _buffer.Length - _position);
					var shown = new StringBuilder();
					for (int k = 0; k != length; ++k)
					{
						byte b = _buffer[_position + k];
						shown.Append(b >= 0x20 && b < 0x7F ? (char)b : '?');
					}
					throw Error("'" + shown.ToString() + "' is an invalid JSON literal. Expected the literal '" + literal + "'.", _position + i);
				}
			}

			Token(tokenType, _position, literal.Length, false);
			_position += literal.Length;
			return true;
		}

		/// <summary>Finds the quote that ends the string that starts at the position; false when the text ends before (of a piece).</summary>
		private bool ScanString(out int end, out bool escaped)
		{
			escaped = false;
			end = 0;
			int i = _position + 1;
			while (i < _buffer.Length)
			{
				byte c = _buffer[i];
				if (c == (byte)'"')
				{
					end = i;
					return true;
				}

				if (c == (byte)'\\')
				{
					escaped = true;
					if (i + 1 >= _buffer.Length) break;

					byte kind = _buffer[i + 1];
					if (kind == (byte)'u')
					{
						if (i + 6 > _buffer.Length)
						{
							// the digits that are there have to be digits
							for (int k = i + 2; k < _buffer.Length; ++k)
							{
								if (!IsHexDigit(_buffer[k])) throw Error(Show(_buffer[k]) + " is not a hex digit following '\\u' within a JSON string. The string should be correctly escaped.", k);
							}
							break;
						}
						for (int k = i + 2; k != i + 6; ++k)
						{
							if (!IsHexDigit(_buffer[k])) throw Error(Show(_buffer[k]) + " is not a hex digit following '\\u' within a JSON string. The string should be correctly escaped.", k);
						}
						i += 6;
					}
					else if (kind == (byte)'"' || kind == (byte)'\\' || kind == (byte)'/' || kind == (byte)'b' || kind == (byte)'f' || kind == (byte)'n' || kind == (byte)'r' || kind == (byte)'t')
					{
						i += 2;
					}
					else
					{
						throw Error(Show(kind) + " is an invalid escapable character within a JSON string. The string should be correctly escaped.", i + 1);
					}
				}
				else if (c < 0x20)
				{
					throw Error(Show(c) + " is invalid within a JSON string. The string should be correctly escaped.", i);
				}
				else
				{
					++i;
				}
			}

			if (!_isFinalBlock) return false;
			throw Error("Expected end of string, but instead reached end of data.", _buffer.Length);
		}

		private static bool IsHexDigit(byte c) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

		private bool ReadPropertyName()
		{
			_tokenStart = _position;
			if (!ScanString(out int end, out bool escaped)) return false;

			int start = _position + 1;
			_position = end + 1;
			SkipWhiteSpace();
			if (_position >= _buffer.Length)
			{
				if (!_isFinalBlock) return false;
				throw Error("Expected a value, but instead reached end of data.", _position);
			}
			if (_buffer[_position] != (byte)':') throw Error(Show(_buffer[_position]) + " is invalid after a property name. Expected a ':'.", _position);
			++_position;

			Token(JsonTokenType.PropertyName, start, end - start, escaped);
			return true;
		}

		private static bool IsDigit(byte c) => c >= (byte)'0' && c <= (byte)'9';

		private bool ReadNumber()
		{
			int i = _position;
			int length = _buffer.Length;

			if (_buffer[i] == (byte)'-')
			{
				++i;
				if (i >= length) return NumberEndsText(i);
				if (!IsDigit(_buffer[i])) throw Error(Show(_buffer[i]) + " is invalid within a number, immediately after a sign character ('+' or '-'). Expected a digit ('0'-'9').", i);
			}

			if (_buffer[i] == (byte)'0')
			{
				++i;
				if (i < length && IsDigit(_buffer[i])) throw Error("Invalid leading zero before '" + ((char)_buffer[i]).ToString() + "'.", i);
			}
			else
			{
				while (i < length && IsDigit(_buffer[i])) ++i;
			}

			if (i < length && _buffer[i] == (byte)'.')
			{
				++i;
				if (i >= length) return NumberEndsText(i);
				if (!IsDigit(_buffer[i])) throw Error(Show(_buffer[i]) + " is invalid within a number, immediately after a decimal point ('.'). Expected a digit ('0'-'9').", i);
				while (i < length && IsDigit(_buffer[i])) ++i;
			}

			if (i < length && (_buffer[i] == (byte)'e' || _buffer[i] == (byte)'E'))
			{
				++i;
				if (i >= length) return NumberEndsText(i);
				if (_buffer[i] == (byte)'+' || _buffer[i] == (byte)'-')
				{
					++i;
					if (i >= length) return NumberEndsText(i);
				}
				if (!IsDigit(_buffer[i])) throw Error(Show(_buffer[i]) + " is invalid within a number, immediately after a sign character ('+' or '-'). Expected a digit ('0'-'9').", i);
				while (i < length && IsDigit(_buffer[i])) ++i;
			}

			if (i < length)
			{
				byte c = _buffer[i];
				if (c != (byte)',' && c != (byte)'}' && c != (byte)']' && c != (byte)' ' && c != (byte)'\n' && c != (byte)'\r' && c != (byte)'\t' && c != (byte)'/')
				{
					throw Error(Show(c) + " is an invalid end of a number. Expected a delimiter.", i);
				}
			}
			else if (!_isFinalBlock)
			{
				// more digits may follow in the next piece
				return false;
			}
			else if (_depth != 0)
			{
				// the text ends inside an object or an array
				throw Error(Show(_buffer[i - 1]) + " is an invalid end of a number. Expected a delimiter.", i);
			}

			Token(JsonTokenType.Number, _position, i - _position, false);
			_position = i;
			return true;
		}

		private bool NumberEndsText(int offset)
		{
			if (!_isFinalBlock) return false;
			throw Error("Expected a digit ('0'-'9'), but instead reached end of data.", offset);
		}

		private bool ReadComment()
		{
			int start = _position;
			if (start + 1 >= _buffer.Length)
			{
				if (!_isFinalBlock) return false;
				throw Error("Unexpected end of data while reading a comment.", _buffer.Length);
			}

			byte kind = _buffer[start + 1];
			if (kind == (byte)'/')
			{
				int i = start + 2;
				while (i < _buffer.Length && _buffer[i] != (byte)'\n' && _buffer[i] != (byte)'\r') ++i;
				if (i >= _buffer.Length && !_isFinalBlock) return false;

				_tokenStart = start;
				_valueStart = start + 2;
				_valueLength = i - start - 2;
				_valueIsEscaped = false;
				_position = i;
				return true;
			}

			if (kind == (byte)'*')
			{
				int i = start + 2;
				while (i + 1 < _buffer.Length && !(_buffer[i] == (byte)'*' && _buffer[i + 1] == (byte)'/')) ++i;
				if (i + 1 >= _buffer.Length)
				{
					if (!_isFinalBlock) return false;
					throw Error("Unexpected end of data while reading a comment.", _buffer.Length);
				}

				_tokenStart = start;
				_valueStart = start + 2;
				_valueLength = i - start - 2;
				_valueIsEscaped = false;
				_position = i + 2;
				return true;
			}

			throw Error(Show(kind) + " is invalid after '/' at the beginning of the comment. Expected either '/' or '*'.", start + 1);
		}

		/// <summary>Reads over the value of the property name the reader is at, or to the end of the object or array that starts here.</summary>
		public void Skip()
		{
			if (!_isFinalBlock)
			{
				throw new InvalidOperationException("Cannot skip tokens on partial JSON. Either get the whole payload and create a Utf8JsonReader instance where isFinalBlock is true or call TrySkip.");
			}
			SkipCore();
		}

		public bool TrySkip()
		{
			if (_isFinalBlock)
			{
				SkipCore();
				return true;
			}

			Utf8JsonReader saved = this;
			if (SkipCore()) return true;
			this = saved;
			return false;
		}

		private bool SkipCore()
		{
			if (_tokenType == JsonTokenType.PropertyName)
			{
				if (!Read()) return false;
			}

			if (_tokenType == JsonTokenType.StartObject || _tokenType == JsonTokenType.StartArray)
			{
				int depth = CurrentDepth;
				do
				{
					if (!Read()) return false;
				}
				while (depth < CurrentDepth);
			}
			return true;
		}

		// ---- values ----

		private InvalidOperationException WrongToken(string expected)
		{
			return JsonHelpers.InvalidOperation("Cannot get the value of a token type '" + _tokenType.ToString() + "' as a " + expected + ".");
		}

		/// <summary>The text of a string or a property name, without quotes and escape sequences; null for the token null.</summary>
		public string? GetString()
		{
			if (_tokenType == JsonTokenType.Null) return null;
			if (_tokenType != JsonTokenType.String && _tokenType != JsonTokenType.PropertyName) throw WrongToken("string");
			return JsonHelpers.GetString(ValueSpan, _valueIsEscaped);
		}

		/// <summary>The text of a comment, without what starts and ends it.</summary>
		public string GetComment()
		{
			if (_tokenType != JsonTokenType.Comment) throw WrongToken("comment");
			return Encoding.UTF8.GetString(ValueSpan);
		}

		public bool GetBoolean()
		{
			if (_tokenType == JsonTokenType.True) return true;
			if (_tokenType == JsonTokenType.False) return false;
			throw WrongToken("boolean");
		}

		/// <summary>Copies the text of a string or a property name; returns the number of characters.</summary>
		public int CopyString(Span<char> destination)
		{
			if (_tokenType != JsonTokenType.String && _tokenType != JsonTokenType.PropertyName) throw WrongToken("string");
			string text = JsonHelpers.GetString(ValueSpan, _valueIsEscaped);
			if (text.Length > destination.Length) throw new ArgumentException("Destination is too short.", "destination");
			text.AsSpan().CopyTo(destination);
			return text.Length;
		}

		public int CopyString(Span<byte> utf8Destination)
		{
			if (_tokenType != JsonTokenType.String && _tokenType != JsonTokenType.PropertyName) throw WrongToken("string");
			byte[] bytes = _valueIsEscaped ? Encoding.UTF8.GetBytes(JsonHelpers.GetString(ValueSpan, true)) : ValueSpan.ToArray();
			if (bytes.Length > utf8Destination.Length) throw new ArgumentException("Destination is too short.", "utf8Destination");
			new ReadOnlySpan<byte>(bytes).CopyTo(utf8Destination);
			return bytes.Length;
		}

		/// <summary>Whether the string or the property name is this text; escape sequences count as the characters they stand for.</summary>
		public bool ValueTextEquals(string? text) => ValueTextEquals(text.AsSpan());

		public bool ValueTextEquals(ReadOnlySpan<char> text)
		{
			if (_tokenType != JsonTokenType.String && _tokenType != JsonTokenType.PropertyName) throw new InvalidOperationException("Cannot compare the value of a token type '" + _tokenType.ToString() + "' to text.");

			if (!_valueIsEscaped)
			{
				// compare without making a string when the text is ASCII
				ReadOnlySpan<byte> value = ValueSpan;
				bool ascii = value.Length == text.Length;
				for (int i = 0; i != value.Length && ascii; ++i)
				{
					if (value[i] >= 0x80) ascii = false;
					else if (value[i] != text[i]) return false;
				}
				if (ascii) return true;
			}
			return JsonHelpers.GetString(ValueSpan, _valueIsEscaped).AsSpan().SequenceEqual(text);
		}

		public bool ValueTextEquals(ReadOnlySpan<byte> utf8Text)
		{
			if (_tokenType != JsonTokenType.String && _tokenType != JsonTokenType.PropertyName) throw new InvalidOperationException("Cannot compare the value of a token type '" + _tokenType.ToString() + "' to text.");
			if (!_valueIsEscaped) return ValueSpan.SequenceEqual(utf8Text);
			return new ReadOnlySpan<byte>(Encoding.UTF8.GetBytes(JsonHelpers.GetString(ValueSpan, true))).SequenceEqual(utf8Text);
		}

		private void CheckNumber()
		{
			if (_tokenType != JsonTokenType.Number) throw WrongToken("number");
		}

		private static FormatException OutOfRange(string type)
		{
			return JsonHelpers.Format("Either the JSON value is not in a supported format, or is out of bounds for " + type + ".");
		}

		public bool TryGetInt64(out long value)
		{
			CheckNumber();
			return JsonHelpers.TryParseInt64(ValueSpan, out value);
		}

		public long GetInt64()
		{
			if (!TryGetInt64(out long value)) throw OutOfRange("an Int64");
			return value;
		}

		public bool TryGetUInt64(out ulong value)
		{
			CheckNumber();
			return JsonHelpers.TryParseUInt64(ValueSpan, out value);
		}

		public ulong GetUInt64()
		{
			if (!TryGetUInt64(out ulong value)) throw OutOfRange("a UInt64");
			return value;
		}

		public bool TryGetInt32(out int value)
		{
			CheckNumber();
			bool fits = JsonHelpers.TryParseInt64(ValueSpan, out long wide) && wide >= int.MinValue && wide <= int.MaxValue;
			value = fits ? (int)wide : 0;
			return fits;
		}

		public int GetInt32()
		{
			if (!TryGetInt32(out int value)) throw OutOfRange("an Int32");
			return value;
		}

		public bool TryGetUInt32(out uint value)
		{
			CheckNumber();
			bool fits = JsonHelpers.TryParseUInt64(ValueSpan, out ulong wide) && wide <= uint.MaxValue;
			value = fits ? (uint)wide : 0;
			return fits;
		}

		public uint GetUInt32()
		{
			if (!TryGetUInt32(out uint value)) throw OutOfRange("a UInt32");
			return value;
		}

		public bool TryGetInt16(out short value)
		{
			CheckNumber();
			bool fits = JsonHelpers.TryParseInt64(ValueSpan, out long wide) && wide >= short.MinValue && wide <= short.MaxValue;
			value = fits ? (short)wide : (short)0;
			return fits;
		}

		public short GetInt16()
		{
			if (!TryGetInt16(out short value)) throw OutOfRange("an Int16");
			return value;
		}

		public bool TryGetUInt16(out ushort value)
		{
			CheckNumber();
			bool fits = JsonHelpers.TryParseUInt64(ValueSpan, out ulong wide) && wide <= ushort.MaxValue;
			value = fits ? (ushort)wide : (ushort)0;
			return fits;
		}

		public ushort GetUInt16()
		{
			if (!TryGetUInt16(out ushort value)) throw OutOfRange("a UInt16");
			return value;
		}

		public bool TryGetByte(out byte value)
		{
			CheckNumber();
			bool fits = JsonHelpers.TryParseUInt64(ValueSpan, out ulong wide) && wide <= byte.MaxValue;
			value = fits ? (byte)wide : (byte)0;
			return fits;
		}

		public byte GetByte()
		{
			if (!TryGetByte(out byte value)) throw OutOfRange("a Byte");
			return value;
		}

		public bool TryGetSByte(out sbyte value)
		{
			CheckNumber();
			bool fits = JsonHelpers.TryParseInt64(ValueSpan, out long wide) && wide >= sbyte.MinValue && wide <= sbyte.MaxValue;
			value = fits ? (sbyte)wide : (sbyte)0;
			return fits;
		}

		public sbyte GetSByte()
		{
			if (!TryGetSByte(out sbyte value)) throw OutOfRange("an SByte");
			return value;
		}

		public bool TryGetDouble(out double value)
		{
			CheckNumber();
			return JsonHelpers.TryParseDouble(ValueSpan, out value);
		}

		public double GetDouble()
		{
			if (!TryGetDouble(out double value)) throw OutOfRange("a Double");
			return value;
		}

		public bool TryGetSingle(out float value)
		{
			CheckNumber();
			bool parsed = JsonHelpers.TryParseDouble(ValueSpan, out double wide);
			value = (float)wide;
			return parsed;
		}

		public float GetSingle()
		{
			if (!TryGetSingle(out float value)) throw OutOfRange("a Single");
			return value;
		}

		private string StringValue()
		{
			if (_tokenType != JsonTokenType.String) throw WrongToken("string");
			return JsonHelpers.GetString(ValueSpan, _valueIsEscaped);
		}

		/// <summary>A date and time in ISO 8601, like "2024-05-17T08:30:00Z".</summary>
		public bool TryGetDateTime(out DateTime value) => JsonHelpers.TryParseDateTime(StringValue(), out value);

		public DateTime GetDateTime()
		{
			if (!TryGetDateTime(out DateTime value)) throw JsonHelpers.Format("The JSON value is not in a supported DateTime format.");
			return value;
		}

		public bool TryGetDateTimeOffset(out DateTimeOffset value) => JsonHelpers.TryParseDateTimeOffset(StringValue(), out value);

		public DateTimeOffset GetDateTimeOffset()
		{
			if (!TryGetDateTimeOffset(out DateTimeOffset value)) throw JsonHelpers.Format("The JSON value is not in a supported DateTimeOffset format.");
			return value;
		}

		/// <summary>A Guid with hyphens, "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx".</summary>
		public bool TryGetGuid(out Guid value)
		{
			string text = StringValue();
			value = default;
			return text.Length == 36 && Guid.TryParse(text, out value);
		}

		public Guid GetGuid()
		{
			if (!TryGetGuid(out Guid value)) throw JsonHelpers.Format("The JSON value is not in a supported Guid format.");
			return value;
		}

		public bool TryGetBytesFromBase64(out byte[]? value)
		{
			string text = StringValue();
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

		public byte[] GetBytesFromBase64()
		{
			if (!TryGetBytesFromBase64(out byte[]? value)) throw JsonHelpers.Format("The JSON value is not in a supported Base64 format.");
			return value!;
		}
	}
}
