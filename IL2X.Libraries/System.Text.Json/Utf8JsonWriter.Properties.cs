// Generated: the overloads of Utf8JsonWriter that write the name of a property and its value in one call.
// Each is WritePropertyName followed by the method that writes the value.

namespace System.Text.Json
{
	public sealed partial class Utf8JsonWriter
	{
		public void WriteString(string propertyName, string? value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<char> propertyName, string? value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<byte> utf8PropertyName, string? value)
		{
			WritePropertyName(utf8PropertyName);
			WriteStringValue(value);
		}
		public void WriteString(JsonEncodedText propertyName, string? value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(string propertyName, ReadOnlySpan<char> value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<char> propertyName, ReadOnlySpan<char> value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<byte> utf8PropertyName, ReadOnlySpan<char> value)
		{
			WritePropertyName(utf8PropertyName);
			WriteStringValue(value);
		}
		public void WriteString(JsonEncodedText propertyName, ReadOnlySpan<char> value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(string propertyName, ReadOnlySpan<byte> utf8Value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(utf8Value);
		}
		public void WriteString(ReadOnlySpan<char> propertyName, ReadOnlySpan<byte> utf8Value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(utf8Value);
		}
		public void WriteString(ReadOnlySpan<byte> utf8PropertyName, ReadOnlySpan<byte> utf8Value)
		{
			WritePropertyName(utf8PropertyName);
			WriteStringValue(utf8Value);
		}
		public void WriteString(JsonEncodedText propertyName, ReadOnlySpan<byte> utf8Value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(utf8Value);
		}
		public void WriteString(string propertyName, JsonEncodedText value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<char> propertyName, JsonEncodedText value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<byte> utf8PropertyName, JsonEncodedText value)
		{
			WritePropertyName(utf8PropertyName);
			WriteStringValue(value);
		}
		public void WriteString(JsonEncodedText propertyName, JsonEncodedText value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(string propertyName, DateTime value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<char> propertyName, DateTime value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<byte> utf8PropertyName, DateTime value)
		{
			WritePropertyName(utf8PropertyName);
			WriteStringValue(value);
		}
		public void WriteString(JsonEncodedText propertyName, DateTime value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(string propertyName, DateTimeOffset value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<char> propertyName, DateTimeOffset value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<byte> utf8PropertyName, DateTimeOffset value)
		{
			WritePropertyName(utf8PropertyName);
			WriteStringValue(value);
		}
		public void WriteString(JsonEncodedText propertyName, DateTimeOffset value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(string propertyName, Guid value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<char> propertyName, Guid value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}
		public void WriteString(ReadOnlySpan<byte> utf8PropertyName, Guid value)
		{
			WritePropertyName(utf8PropertyName);
			WriteStringValue(value);
		}
		public void WriteString(JsonEncodedText propertyName, Guid value)
		{
			WritePropertyName(propertyName);
			WriteStringValue(value);
		}

		public void WriteNumber(string propertyName, int value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<char> propertyName, int value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<byte> utf8PropertyName, int value)
		{
			WritePropertyName(utf8PropertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(JsonEncodedText propertyName, int value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(string propertyName, long value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<char> propertyName, long value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<byte> utf8PropertyName, long value)
		{
			WritePropertyName(utf8PropertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(JsonEncodedText propertyName, long value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(string propertyName, uint value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<char> propertyName, uint value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<byte> utf8PropertyName, uint value)
		{
			WritePropertyName(utf8PropertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(JsonEncodedText propertyName, uint value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(string propertyName, ulong value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<char> propertyName, ulong value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<byte> utf8PropertyName, ulong value)
		{
			WritePropertyName(utf8PropertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(JsonEncodedText propertyName, ulong value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(string propertyName, float value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<char> propertyName, float value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<byte> utf8PropertyName, float value)
		{
			WritePropertyName(utf8PropertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(JsonEncodedText propertyName, float value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(string propertyName, double value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<char> propertyName, double value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(ReadOnlySpan<byte> utf8PropertyName, double value)
		{
			WritePropertyName(utf8PropertyName);
			WriteNumberValue(value);
		}
		public void WriteNumber(JsonEncodedText propertyName, double value)
		{
			WritePropertyName(propertyName);
			WriteNumberValue(value);
		}

		public void WriteBoolean(string propertyName, bool value)
		{
			WritePropertyName(propertyName);
			WriteBooleanValue(value);
		}
		public void WriteBoolean(ReadOnlySpan<char> propertyName, bool value)
		{
			WritePropertyName(propertyName);
			WriteBooleanValue(value);
		}
		public void WriteBoolean(ReadOnlySpan<byte> utf8PropertyName, bool value)
		{
			WritePropertyName(utf8PropertyName);
			WriteBooleanValue(value);
		}
		public void WriteBoolean(JsonEncodedText propertyName, bool value)
		{
			WritePropertyName(propertyName);
			WriteBooleanValue(value);
		}

		public void WriteNull(string propertyName)
		{
			WritePropertyName(propertyName);
			WriteNullValue();
		}
		public void WriteNull(ReadOnlySpan<char> propertyName)
		{
			WritePropertyName(propertyName);
			WriteNullValue();
		}
		public void WriteNull(ReadOnlySpan<byte> utf8PropertyName)
		{
			WritePropertyName(utf8PropertyName);
			WriteNullValue();
		}
		public void WriteNull(JsonEncodedText propertyName)
		{
			WritePropertyName(propertyName);
			WriteNullValue();
		}

		public void WriteBase64String(string propertyName, ReadOnlySpan<byte> bytes)
		{
			WritePropertyName(propertyName);
			WriteBase64StringValue(bytes);
		}
		public void WriteBase64String(ReadOnlySpan<char> propertyName, ReadOnlySpan<byte> bytes)
		{
			WritePropertyName(propertyName);
			WriteBase64StringValue(bytes);
		}
		public void WriteBase64String(ReadOnlySpan<byte> utf8PropertyName, ReadOnlySpan<byte> bytes)
		{
			WritePropertyName(utf8PropertyName);
			WriteBase64StringValue(bytes);
		}
		public void WriteBase64String(JsonEncodedText propertyName, ReadOnlySpan<byte> bytes)
		{
			WritePropertyName(propertyName);
			WriteBase64StringValue(bytes);
		}

		public void WriteStartObject(string propertyName)
		{
			WritePropertyName(propertyName);
			WriteStartObject();
		}
		public void WriteStartObject(ReadOnlySpan<char> propertyName)
		{
			WritePropertyName(propertyName);
			WriteStartObject();
		}
		public void WriteStartObject(ReadOnlySpan<byte> utf8PropertyName)
		{
			WritePropertyName(utf8PropertyName);
			WriteStartObject();
		}
		public void WriteStartObject(JsonEncodedText propertyName)
		{
			WritePropertyName(propertyName);
			WriteStartObject();
		}

		public void WriteStartArray(string propertyName)
		{
			WritePropertyName(propertyName);
			WriteStartArray();
		}
		public void WriteStartArray(ReadOnlySpan<char> propertyName)
		{
			WritePropertyName(propertyName);
			WriteStartArray();
		}
		public void WriteStartArray(ReadOnlySpan<byte> utf8PropertyName)
		{
			WritePropertyName(utf8PropertyName);
			WriteStartArray();
		}
		public void WriteStartArray(JsonEncodedText propertyName)
		{
			WritePropertyName(propertyName);
			WriteStartArray();
		}
	}
}
