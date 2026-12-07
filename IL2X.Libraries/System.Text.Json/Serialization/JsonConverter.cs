using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using IL2X.Runtime;

namespace System.Text.Json.Serialization
{
	/// <summary>
	/// Reads and writes the values of one type as JSON. Every type the serializer handles has a converter:
	/// the built-in ones of numbers, strings and the like, the ones the serializer makes from the metadata of
	/// objects and collections, and the ones a program writes by deriving from <see cref="JsonConverter{T}"/>.
	/// </summary>
	public abstract class JsonConverter
	{
		internal JsonConverter() { }

		public abstract bool CanConvert(Type typeToConvert);

		/// <summary>The type the converter is for; null for a factory.</summary>
		public abstract Type? Type { get; }

		// the same as the methods of JsonConverter<T>, for callers that only know the type when the program runs
		internal abstract object? ReadAsObject(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNumberHandling handling);
		internal abstract void WriteAsObject(Utf8JsonWriter writer, object? value, JsonSerializerOptions options, JsonNumberHandling handling);
		internal abstract object ReadKeyAsObject(ref Utf8JsonReader reader, JsonSerializerOptions options);
		internal abstract void WriteKeyAsObject(Utf8JsonWriter writer, object value, JsonSerializerOptions options);
	}

	/// <summary>Makes the converters of several types, like the one of every enum.</summary>
	public abstract class JsonConverterFactory : JsonConverter
	{
		protected JsonConverterFactory() { }

		public sealed override Type? Type => null;

		public abstract JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options);

		internal sealed override object? ReadAsObject(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNumberHandling handling) => throw new InvalidOperationException("A JsonConverterFactory does not convert values itself.");
		internal sealed override void WriteAsObject(Utf8JsonWriter writer, object? value, JsonSerializerOptions options, JsonNumberHandling handling) => throw new InvalidOperationException("A JsonConverterFactory does not convert values itself.");
		internal sealed override object ReadKeyAsObject(ref Utf8JsonReader reader, JsonSerializerOptions options) => throw new InvalidOperationException("A JsonConverterFactory does not convert values itself.");
		internal sealed override void WriteKeyAsObject(Utf8JsonWriter writer, object value, JsonSerializerOptions options) => throw new InvalidOperationException("A JsonConverterFactory does not convert values itself.");
	}

	/// <summary>
	/// Reads and writes values of <typeparamref name="T"/>.
	/// Like in .NET, null is not given to a converter unless <see cref="HandleNull"/> says so: it is written
	/// as null, and read as null where <typeparamref name="T"/> can be null. (Null for a value type that
	/// cannot be null is given to <see cref="Read"/>, which is expected to throw.)
	/// </summary>
	public abstract class JsonConverter<T> : JsonConverter
	{
		private readonly bool _canBeNull = default(T) is null;

		protected internal JsonConverter() { }

		public override bool CanConvert(Type typeToConvert) => typeToConvert == typeof(T);

		public sealed override Type? Type => typeof(T);

		/// <summary>Whether <see cref="Read"/> and <see cref="Write"/> are called for null.</summary>
		public virtual bool HandleNull => false;

		/// <summary>Reads the value the reader is at; for an object or an array up to its end.</summary>
		public abstract T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options);

		public abstract void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options);

		/// <summary>Reads a key of a dictionary from the property name the reader is at.</summary>
		public virtual T ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			throw new NotSupportedException("The type '" + typeof(T).ToString() + "' is not a supported dictionary key using converter of type '" + GetType().ToString() + "'.");
		}

		/// <summary>Writes a key of a dictionary as a property name.</summary>
		public virtual void WriteAsPropertyName(Utf8JsonWriter writer, [DisallowNull] T value, JsonSerializerOptions options)
		{
			throw new NotSupportedException("The type '" + typeof(T).ToString() + "' is not a supported dictionary key using converter of type '" + GetType().ToString() + "'.");
		}

		// ---- what the serializer calls ----

		internal T? ReadCore(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			if (reader.TokenType == JsonTokenType.Null && _canBeNull && !HandleNull) return default;
			return ReadValue(ref reader, options, handling);
		}

		internal void WriteCore(Utf8JsonWriter writer, T? value, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			if (value is null && !HandleNull)
			{
				writer.WriteNullValue();
				return;
			}
			WriteValue(writer, value!, options, handling);
		}

		/// <summary>Read and Write with the number handling of the property the value is of (the built-in converters of numbers use it).</summary>
		internal virtual T? ReadValue(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNumberHandling handling) => Read(ref reader, typeof(T), options);

		internal virtual void WriteValue(Utf8JsonWriter writer, T value, JsonSerializerOptions options, JsonNumberHandling handling) => Write(writer, value, options);

		internal sealed override object? ReadAsObject(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNumberHandling handling) => ReadCore(ref reader, options, handling);

		internal sealed override void WriteAsObject(Utf8JsonWriter writer, object? value, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			if (value == null && !_canBeNull) throw JsonException.Create("The JSON value could not be converted to " + typeof(T).ToString() + ".");
			WriteCore(writer, (T?)value, options, handling);
		}

		internal sealed override object ReadKeyAsObject(ref Utf8JsonReader reader, JsonSerializerOptions options) => ReadAsPropertyName(ref reader, typeof(T), options)!;

		internal sealed override void WriteKeyAsObject(Utf8JsonWriter writer, object value, JsonSerializerOptions options) => WriteAsPropertyName(writer, (T)value, options);
	}

	/// <summary>
	/// Writes enums as the names of their members instead of numbers, and reads names (without regard to
	/// case) and, unless told otherwise, numbers.
	///
	/// Deviation from .NET: the converter needs the enum type as a type argument when it is made
	/// (<see cref="JsonStringEnumConverter{TEnum}"/>, which is what the source generator uses, and what .NET
	/// requires for Native AOT). This class without a type argument works for the enum types it is asked for
	/// through boxed values. JsonStringEnumMemberNameAttribute is not looked at.
	/// </summary>
	public class JsonStringEnumConverter : JsonConverterFactory
	{
		private readonly JsonNamingPolicy? _namingPolicy;
		private readonly bool _allowIntegerValues;

		public JsonStringEnumConverter() : this(null, true)
		{
		}

		public JsonStringEnumConverter(JsonNamingPolicy? namingPolicy = null, bool allowIntegerValues = true)
		{
			_namingPolicy = namingPolicy;
			_allowIntegerValues = allowIntegerValues;
		}

		public sealed override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

		public sealed override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
		{
			if (!typeToConvert.IsEnum) throw new ArgumentOutOfRangeException("typeToConvert");
			return new Converters.BoxedEnumConverter(typeToConvert, new Converters.EnumNames(typeToConvert, true, _namingPolicy, _allowIntegerValues));
		}
	}

	/// <summary>Writes the values of one enum as the names of their members; see <see cref="JsonStringEnumConverter"/>.</summary>
	public class JsonStringEnumConverter<TEnum> : JsonConverterFactory where TEnum : struct, Enum
	{
		private readonly JsonNamingPolicy? _namingPolicy;
		private readonly bool _allowIntegerValues;

		public JsonStringEnumConverter() : this(null, true)
		{
		}

		public JsonStringEnumConverter(JsonNamingPolicy? namingPolicy = null, bool allowIntegerValues = true)
		{
			_namingPolicy = namingPolicy;
			_allowIntegerValues = allowIntegerValues;
		}

		public sealed override bool CanConvert(Type typeToConvert) => typeToConvert == typeof(TEnum);

		public sealed override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
		{
			if (typeToConvert != typeof(TEnum)) throw new ArgumentOutOfRangeException("typeToConvert");
			return new Converters.EnumConverter<TEnum>(new Converters.EnumNames(typeof(TEnum), true, _namingPolicy, _allowIntegerValues));
		}
	}
}

namespace System.Text.Json.Serialization.Converters
{
	/// <summary>The exceptions of converters, and what several of them share.</summary>
	internal static class ConverterHelpers
	{
		internal static JsonException CannotConvert(Type type)
		{
			return JsonException.Create("The JSON value could not be converted to " + type.ToString() + ".");
		}

		/// <summary>Text that is ASCII as bytes (numbers that are read from strings).</summary>
		internal static byte[] Ascii(string text)
		{
			var bytes = new byte[text.Length];
			for (int i = 0; i != text.Length; ++i) bytes[i] = text[i] < 0x80 ? (byte)text[i] : (byte)'?';
			return bytes;
		}

		/// <summary>"[-][d.]hh:mm:ss[.fffffff]", what TimeSpan.ToString() writes.</summary>
		internal static bool TryParseTimeSpan(string text, out TimeSpan value)
		{
			value = default;
			int i = 0;
			bool negative = false;
			if (text.Length != 0 && text[0] == '-')
			{
				negative = true;
				i = 1;
			}

			if (!Number(text, ref i, 8, out long first)) return false;
			long days = 0;
			long hours;
			if (i < text.Length && text[i] == '.')
			{
				days = first;
				++i;
				if (!Number(text, ref i, 2, out hours)) return false;
			}
			else
			{
				hours = first;
			}

			if (i >= text.Length || text[i] != ':') return false;
			++i;
			if (!Number(text, ref i, 2, out long minutes)) return false;
			if (i >= text.Length || text[i] != ':') return false;
			++i;
			if (!Number(text, ref i, 2, out long seconds)) return false;
			if (hours > 23 || minutes > 59 || seconds > 59) return false;

			long fraction = 0;
			if (i < text.Length)
			{
				if (text[i] != '.') return false;
				++i;
				int digits = 0;
				long scale = 1000000;
				while (i < text.Length && text[i] >= '0' && text[i] <= '9')
				{
					if (digits == 7) return false;
					fraction += (text[i] - '0') * scale;
					scale /= 10;
					++digits;
					++i;
				}
				if (digits == 0 || i != text.Length) return false;
			}

			if (days > 10675199) return false;
			long ticks = ((days * 24 + hours) * 60 + minutes) * 60 * 10000000L + seconds * 10000000L + fraction;
			value = new TimeSpan(negative ? -ticks : ticks);
			return true;
		}

		private static bool Number(string text, ref int index, int maxDigits, out long value)
		{
			value = 0;
			int start = index;
			while (index < text.Length && index - start < maxDigits && text[index] >= '0' && text[index] <= '9')
			{
				value = value * 10 + (text[index] - '0');
				++index;
			}
			return index != start;
		}
	}

	// ---- numbers ----

	/// <summary>
	/// Base of the converters of numbers: a number is a JSON number, or with
	/// <see cref="JsonNumberHandling"/> a string that holds one.
	/// </summary>
	internal abstract class NumberConverter<T> : JsonConverter<T>
	{
		/// <summary>The number from its text as JSON writes it.</summary>
		protected abstract bool TryParse(ReadOnlySpan<byte> text, out T value);
		protected abstract void WriteNumber(Utf8JsonWriter writer, T value);
		protected abstract string Format(T value);

		/// <summary>"NaN", "Infinity" and "-Infinity" for the types that have them.</summary>
		protected virtual bool TryParseNamed(string text, out T value)
		{
			value = default!;
			return false;
		}

		protected virtual bool IsNamed(T value) => false;

		public sealed override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => ReadValue(ref reader, options, options.NumberHandling)!;

		public sealed override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => WriteValue(writer, value, options, options.NumberHandling);

		internal sealed override T ReadValue(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			T value;
			if (reader.TokenType == JsonTokenType.Number)
			{
				if (TryParse(reader.ValueSpan, out value)) return value;
			}
			else if (reader.TokenType == JsonTokenType.String && (handling & (JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.AllowNamedFloatingPointLiterals)) != 0)
			{
				string text = reader.GetString()!;
				if ((handling & JsonNumberHandling.AllowNamedFloatingPointLiterals) != 0 && TryParseNamed(text, out value)) return value;
				if ((handling & JsonNumberHandling.AllowReadingFromString) != 0 && TryParse(ConverterHelpers.Ascii(text), out value)) return value;
			}
			throw ConverterHelpers.CannotConvert(typeof(T));
		}

		internal sealed override void WriteValue(Utf8JsonWriter writer, T value, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			if (IsNamed(value))
			{
				if ((handling & JsonNumberHandling.AllowNamedFloatingPointLiterals) == 0)
				{
					throw new ArgumentException("'" + Format(value) + "' is not a valid JSON number. Either enable 'JsonNumberHandling.AllowNamedFloatingPointLiterals' or write the value as a string.");
				}
				writer.WriteStringValue(Format(value));
			}
			else if ((handling & JsonNumberHandling.WriteAsString) != 0)
			{
				writer.WriteStringValue(Format(value));
			}
			else
			{
				WriteNumber(writer, value);
			}
		}

		public sealed override T ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			string text = reader.GetString()!;
			if (!TryParse(ConverterHelpers.Ascii(text), out T value) && !TryParseNamed(text, out value)) throw ConverterHelpers.CannotConvert(typeof(T));
			return value;
		}

		public sealed override void WriteAsPropertyName(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WritePropertyName(Format(value));
	}

	internal sealed class Int32Converter : NumberConverter<int>
	{
		protected override bool TryParse(ReadOnlySpan<byte> text, out int value)
		{
			bool fits = JsonHelpers.TryParseInt64(text, out long wide) && wide >= int.MinValue && wide <= int.MaxValue;
			value = fits ? (int)wide : 0;
			return fits;
		}

		protected override void WriteNumber(Utf8JsonWriter writer, int value) => writer.WriteNumberValue((long)value);
		protected override string Format(int value) => value.ToString();
	}

	internal sealed class Int64Converter : NumberConverter<long>
	{
		protected override bool TryParse(ReadOnlySpan<byte> text, out long value) => JsonHelpers.TryParseInt64(text, out value);
		protected override void WriteNumber(Utf8JsonWriter writer, long value) => writer.WriteNumberValue(value);
		protected override string Format(long value) => value.ToString();
	}

	internal sealed class Int16Converter : NumberConverter<short>
	{
		protected override bool TryParse(ReadOnlySpan<byte> text, out short value)
		{
			bool fits = JsonHelpers.TryParseInt64(text, out long wide) && wide >= short.MinValue && wide <= short.MaxValue;
			value = fits ? (short)wide : (short)0;
			return fits;
		}

		protected override void WriteNumber(Utf8JsonWriter writer, short value) => writer.WriteNumberValue((long)value);
		protected override string Format(short value) => value.ToString();
	}

	internal sealed class SByteConverter : NumberConverter<sbyte>
	{
		protected override bool TryParse(ReadOnlySpan<byte> text, out sbyte value)
		{
			bool fits = JsonHelpers.TryParseInt64(text, out long wide) && wide >= sbyte.MinValue && wide <= sbyte.MaxValue;
			value = fits ? (sbyte)wide : (sbyte)0;
			return fits;
		}

		protected override void WriteNumber(Utf8JsonWriter writer, sbyte value) => writer.WriteNumberValue((long)value);
		protected override string Format(sbyte value) => value.ToString();
	}

	internal sealed class UInt64Converter : NumberConverter<ulong>
	{
		protected override bool TryParse(ReadOnlySpan<byte> text, out ulong value) => JsonHelpers.TryParseUInt64(text, out value);
		protected override void WriteNumber(Utf8JsonWriter writer, ulong value) => writer.WriteNumberValue(value);
		protected override string Format(ulong value) => value.ToString();
	}

	internal sealed class UInt32Converter : NumberConverter<uint>
	{
		protected override bool TryParse(ReadOnlySpan<byte> text, out uint value)
		{
			bool fits = JsonHelpers.TryParseUInt64(text, out ulong wide) && wide <= uint.MaxValue;
			value = fits ? (uint)wide : 0;
			return fits;
		}

		protected override void WriteNumber(Utf8JsonWriter writer, uint value) => writer.WriteNumberValue((ulong)value);
		protected override string Format(uint value) => value.ToString();
	}

	internal sealed class UInt16Converter : NumberConverter<ushort>
	{
		protected override bool TryParse(ReadOnlySpan<byte> text, out ushort value)
		{
			bool fits = JsonHelpers.TryParseUInt64(text, out ulong wide) && wide <= ushort.MaxValue;
			value = fits ? (ushort)wide : (ushort)0;
			return fits;
		}

		protected override void WriteNumber(Utf8JsonWriter writer, ushort value) => writer.WriteNumberValue((ulong)value);
		protected override string Format(ushort value) => value.ToString();
	}

	internal sealed class ByteConverter : NumberConverter<byte>
	{
		protected override bool TryParse(ReadOnlySpan<byte> text, out byte value)
		{
			bool fits = JsonHelpers.TryParseUInt64(text, out ulong wide) && wide <= byte.MaxValue;
			value = fits ? (byte)wide : (byte)0;
			return fits;
		}

		protected override void WriteNumber(Utf8JsonWriter writer, byte value) => writer.WriteNumberValue((ulong)value);
		protected override string Format(byte value) => value.ToString();
	}

	internal sealed class DoubleConverter : NumberConverter<double>
	{
		protected override bool TryParse(ReadOnlySpan<byte> text, out double value) => JsonHelpers.TryParseDouble(text, out value);
		protected override void WriteNumber(Utf8JsonWriter writer, double value) => writer.WriteNumberValue(value);
		protected override string Format(double value) => IsNamed(value) ? JsonHelpers.NamedDouble(value) : value.ToString(CultureInfo.InvariantCulture);
		protected override bool IsNamed(double value) => double.IsNaN(value) || double.IsInfinity(value);

		protected override bool TryParseNamed(string text, out double value)
		{
			value = text == "NaN" ? double.NaN : text == "Infinity" ? double.PositiveInfinity : double.NegativeInfinity;
			return text == "NaN" || text == "Infinity" || text == "-Infinity";
		}
	}

	internal sealed class SingleConverter : NumberConverter<float>
	{
		protected override bool TryParse(ReadOnlySpan<byte> text, out float value)
		{
			bool parsed = JsonHelpers.TryParseDouble(text, out double wide);
			value = (float)wide;
			return parsed;
		}

		protected override void WriteNumber(Utf8JsonWriter writer, float value) => writer.WriteNumberValue(value);
		protected override string Format(float value) => IsNamed(value) ? JsonHelpers.NamedDouble(value) : value.ToString(CultureInfo.InvariantCulture);
		protected override bool IsNamed(float value) => float.IsNaN(value) || float.IsInfinity(value);

		protected override bool TryParseNamed(string text, out float value)
		{
			value = text == "NaN" ? float.NaN : text == "Infinity" ? float.PositiveInfinity : float.NegativeInfinity;
			return text == "NaN" || text == "Infinity" || text == "-Infinity";
		}
	}

	// ---- other values ----

	internal sealed class BooleanConverter : JsonConverter<bool>
	{
		public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType == JsonTokenType.True) return true;
			if (reader.TokenType == JsonTokenType.False) return false;
			throw ConverterHelpers.CannotConvert(typeof(bool));
		}

		public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) => writer.WriteBooleanValue(value);

		public override bool ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			string text = reader.GetString()!;
			if (string.Equals(text, "true", StringComparison.OrdinalIgnoreCase)) return true;
			if (string.Equals(text, "false", StringComparison.OrdinalIgnoreCase)) return false;
			throw ConverterHelpers.CannotConvert(typeof(bool));
		}

		public override void WriteAsPropertyName(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) => writer.WritePropertyName(value ? "True" : "False");
	}

	internal sealed class StringConverter : JsonConverter<string?>
	{
		public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType != JsonTokenType.String) throw ConverterHelpers.CannotConvert(typeof(string));
			return reader.GetString();
		}

		public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options) => writer.WriteStringValue(value);

		public override string ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetString()!;

		public override void WriteAsPropertyName(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
		{
			JsonNamingPolicy? policy = options.DictionaryKeyPolicy;
			writer.WritePropertyName(policy != null ? policy.ConvertName(value) : value);
		}
	}

	internal sealed class CharConverter : JsonConverter<char>
	{
		public override char Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType != JsonTokenType.String) throw ConverterHelpers.CannotConvert(typeof(char));
			string text = reader.GetString()!;
			if (text.Length != 1) throw ConverterHelpers.CannotConvert(typeof(char));
			return text[0];
		}

		public override void Write(Utf8JsonWriter writer, char value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());

		public override char ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			string text = reader.GetString()!;
			if (text.Length != 1) throw ConverterHelpers.CannotConvert(typeof(char));
			return text[0];
		}

		public override void WriteAsPropertyName(Utf8JsonWriter writer, char value, JsonSerializerOptions options) => writer.WritePropertyName(value.ToString());
	}

	internal sealed class DateTimeConverter : JsonConverter<DateTime>
	{
		private static DateTime Parse(ref Utf8JsonReader reader)
		{
			if (!JsonHelpers.TryParseDateTime(reader.GetString()!, out DateTime value)) throw ConverterHelpers.CannotConvert(typeof(DateTime));
			return value;
		}

		public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType != JsonTokenType.String) throw ConverterHelpers.CannotConvert(typeof(DateTime));
			return Parse(ref reader);
		}

		public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options) => writer.WriteStringValue(value);
		public override DateTime ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => Parse(ref reader);
		public override void WriteAsPropertyName(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options) => writer.WritePropertyName(JsonHelpers.FormatDateTime(value));
	}

	internal sealed class DateTimeOffsetConverter : JsonConverter<DateTimeOffset>
	{
		private static DateTimeOffset Parse(ref Utf8JsonReader reader)
		{
			if (!JsonHelpers.TryParseDateTimeOffset(reader.GetString()!, out DateTimeOffset value)) throw ConverterHelpers.CannotConvert(typeof(DateTimeOffset));
			return value;
		}

		public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType != JsonTokenType.String) throw ConverterHelpers.CannotConvert(typeof(DateTimeOffset));
			return Parse(ref reader);
		}

		public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) => writer.WriteStringValue(value);
		public override DateTimeOffset ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => Parse(ref reader);
		public override void WriteAsPropertyName(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) => writer.WritePropertyName(JsonHelpers.FormatDateTimeOffset(value));
	}

	internal sealed class GuidConverter : JsonConverter<Guid>
	{
		private static Guid Parse(ref Utf8JsonReader reader)
		{
			string text = reader.GetString()!;
			if (text.Length != 36 || !Guid.TryParse(text, out Guid value)) throw ConverterHelpers.CannotConvert(typeof(Guid));
			return value;
		}

		public override Guid Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType != JsonTokenType.String) throw ConverterHelpers.CannotConvert(typeof(Guid));
			return Parse(ref reader);
		}

		public override void Write(Utf8JsonWriter writer, Guid value, JsonSerializerOptions options) => writer.WriteStringValue(value);
		public override Guid ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => Parse(ref reader);
		public override void WriteAsPropertyName(Utf8JsonWriter writer, Guid value, JsonSerializerOptions options) => writer.WritePropertyName(value.ToString());
	}

	internal sealed class TimeSpanConverter : JsonConverter<TimeSpan>
	{
		private static TimeSpan Parse(ref Utf8JsonReader reader)
		{
			if (!ConverterHelpers.TryParseTimeSpan(reader.GetString()!, out TimeSpan value)) throw ConverterHelpers.CannotConvert(typeof(TimeSpan));
			return value;
		}

		public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType != JsonTokenType.String) throw ConverterHelpers.CannotConvert(typeof(TimeSpan));
			return Parse(ref reader);
		}

		public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
		public override TimeSpan ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => Parse(ref reader);
		public override void WriteAsPropertyName(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options) => writer.WritePropertyName(value.ToString());
	}

	internal sealed class UriConverter : JsonConverter<Uri?>
	{
		public override Uri? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType != JsonTokenType.String) throw ConverterHelpers.CannotConvert(typeof(Uri));
			if (!Uri.TryCreate(reader.GetString(), UriKind.RelativeOrAbsolute, out Uri? value)) throw ConverterHelpers.CannotConvert(typeof(Uri));
			return value;
		}

		public override void Write(Utf8JsonWriter writer, Uri? value, JsonSerializerOptions options) => writer.WriteStringValue(value!.OriginalString);
	}

	internal sealed class VersionConverter : JsonConverter<Version?>
	{
		public override Version? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType != JsonTokenType.String) throw ConverterHelpers.CannotConvert(typeof(Version));
			if (!Version.TryParse(reader.GetString(), out Version? value)) throw ConverterHelpers.CannotConvert(typeof(Version));
			return value;
		}

		public override void Write(Utf8JsonWriter writer, Version? value, JsonSerializerOptions options) => writer.WriteStringValue(value!.ToString());
	}

	/// <summary>Bytes are a string in Base64.</summary>
	internal sealed class ByteArrayConverter : JsonConverter<byte[]?>
	{
		public override byte[]? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType != JsonTokenType.String || !reader.TryGetBytesFromBase64(out byte[]? value)) throw ConverterHelpers.CannotConvert(typeof(byte[]));
			return value;
		}

		public override void Write(Utf8JsonWriter writer, byte[]? value, JsonSerializerOptions options) => writer.WriteBase64StringValue(value);
	}

	internal sealed class JsonElementConverter : JsonConverter<JsonElement>
	{
		public override JsonElement Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => JsonElement.ParseValue(ref reader);

		/// <summary>Like .NET: an element that is no value (default(JsonElement)) cannot be written, InvalidOperationException.</summary>
		public override void Write(Utf8JsonWriter writer, JsonElement value, JsonSerializerOptions options) => value.WriteTo(writer);
	}

	internal sealed class JsonDocumentConverter : JsonConverter<JsonDocument?>
	{
		public override JsonDocument? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => JsonDocument.ParseValue(ref reader);
		public override void Write(Utf8JsonWriter writer, JsonDocument? value, JsonSerializerOptions options) => value!.WriteTo(writer);
	}

	/// <summary>
	/// A value declared as object: written as what it is (the metadata of its type is looked up when the
	/// program runs), read as a <see cref="JsonElement"/>.
	/// </summary>
	internal sealed class ObjectConverter : JsonConverter<object?>
	{
		public override object? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => JsonElement.ParseValue(ref reader);

		public override void Write(Utf8JsonWriter writer, object? value, JsonSerializerOptions options)
		{
			Type type = value!.GetType();
			if (type == typeof(object))
			{
				writer.WriteStartObject();
				writer.WriteEndObject();
				return;
			}
			options.GetTypeInfo(type).Converter.WriteAsObject(writer, value, options, options.NumberHandling);
		}

		public override object ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetString()!;

		public override void WriteAsPropertyName(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
		{
			Type type = value.GetType();
			if (type == typeof(object)) throw new NotSupportedException("The type 'System.Object' is not a supported dictionary key.");
			options.GetTypeInfo(type).Converter.WriteKeyAsObject(writer, value, options);
		}
	}

	/// <summary>The converter of a type the serializer knows it cannot handle: every use throws NotSupportedException.</summary>
	internal sealed class UnsupportedTypeConverter<T> : JsonConverter<T>
	{
		private string Message => "Serialization and deserialization of '" + typeof(T).ToString() + "' instances is not supported.";

		public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw new NotSupportedException(Message);
		public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => throw new NotSupportedException(Message);
	}

	/// <summary>T? on top of the converter of T; null is handled by the serializer.</summary>
	internal sealed class NullableConverter<T> : JsonConverter<T?> where T : struct
	{
		private readonly JsonSerializerOptions? _options;
		private JsonConverter<T>? _inner;

		internal NullableConverter(JsonConverter<T> inner)
		{
			_inner = inner;
		}

		/// <summary>The converter of T is looked up when it is first needed.</summary>
		internal NullableConverter(JsonSerializerOptions options)
		{
			_options = options;
		}

		private JsonConverter<T> Inner(JsonSerializerOptions options) => _inner ??= Metadata.JsonTypeInfo.ConverterOf<T>(_options ?? options);

		public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => ReadValue(ref reader, options, options.NumberHandling);

		public override void Write(Utf8JsonWriter writer, T? value, JsonSerializerOptions options) => WriteValue(writer, value, options, options.NumberHandling);

		internal override T? ReadValue(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			JsonConverter<T> inner = Inner(options);
			if (reader.TokenType == JsonTokenType.Null && !inner.HandleNull) return null;
			return inner.ReadCore(ref reader, options, handling);
		}

		internal override void WriteValue(Utf8JsonWriter writer, T? value, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			Inner(options).WriteCore(writer, value.GetValueOrDefault(), options, handling);
		}
	}

	/// <summary>Makes a converter that is not a JsonConverter&lt;T&gt; (one of a base type, or one for boxed values) usable for T.</summary>
	internal sealed class CastingConverter<T> : JsonConverter<T>
	{
		private readonly JsonConverter _inner;

		internal CastingConverter(JsonConverter inner)
		{
			_inner = inner;
		}

		public override bool HandleNull => true;

		public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => (T?)_inner.ReadAsObject(ref reader, options, options.NumberHandling);

		public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => _inner.WriteAsObject(writer, value, options, options.NumberHandling);

		public override T ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => (T)_inner.ReadKeyAsObject(ref reader, options);

		public override void WriteAsPropertyName(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => _inner.WriteKeyAsObject(writer, value!, options);
	}

	// ---- enums ----

	/// <summary>
	/// What the converters of enums share: whether values are names or numbers, and the names in JSON when
	/// a naming policy changes them.
	/// </summary>
	internal sealed class EnumNames
	{
		private readonly Type _type;
		private readonly bool _strings;
		private readonly bool _allowIntegers;
		private readonly bool _unsigned;
		private readonly Dictionary<string, string>? _toJson;
		private readonly Dictionary<string, string>? _fromJson;

		internal EnumNames(Type type, bool strings, JsonNamingPolicy? policy, bool allowIntegers)
		{
			_type = type;
			_strings = strings;
			_allowIntegers = allowIntegers;

			Type underlying = Enum.GetUnderlyingType(type);
			_unsigned = underlying == typeof(byte) || underlying == typeof(ushort) || underlying == typeof(uint) || underlying == typeof(ulong);

			if (strings && policy != null)
			{
				_toJson = new Dictionary<string, string>();
				_fromJson = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
				foreach (string name in Enum.GetNames(type))
				{
					string json = policy.ConvertName(name);
					_toJson[name] = json;
					_fromJson[json] = name;
				}
			}
		}

		private static bool IsNumber(string text) => text.Length != 0 && ((text[0] >= '0' && text[0] <= '9') || text[0] == '-' || text[0] == '+');

		private string ToJson(string names)
		{
			if (_toJson == null) return names;
			if (_toJson.TryGetValue(names, out string? single)) return single;

			// the members of a [Flags] value
			string[] parts = names.Split(',');
			var text = new StringBuilder();
			for (int i = 0; i != parts.Length; ++i)
			{
				string part = parts[i].Trim();
				if (i != 0) text.Append(", ");
				text.Append(_toJson.TryGetValue(part, out string? json) ? json : part);
			}
			return text.ToString();
		}

		private string FromJson(string names)
		{
			if (_fromJson == null) return names;
			if (_fromJson.TryGetValue(names, out string? single)) return single;

			string[] parts = names.Split(',');
			var text = new StringBuilder();
			for (int i = 0; i != parts.Length; ++i)
			{
				string part = parts[i].Trim();
				if (i != 0) text.Append(", ");
				text.Append(_fromJson.TryGetValue(part, out string? name) ? name : part);
			}
			return text.ToString();
		}

		/// <summary>Reads a value, in a box of the enum type.</summary>
		internal object Read(ref Utf8JsonReader reader)
		{
			if (reader.TokenType == JsonTokenType.Number)
			{
				if (!_strings || _allowIntegers)
				{
					if (_unsigned)
					{
						if (reader.TryGetUInt64(out ulong number)) return Enum.ToObject(_type, number);
					}
					else if (reader.TryGetInt64(out long number))
					{
						return Enum.ToObject(_type, number);
					}
				}
			}
			else if (reader.TokenType == JsonTokenType.String && _strings)
			{
				return Parse(reader.GetString()!);
			}
			throw ConverterHelpers.CannotConvert(_type);
		}

		internal object Parse(string text)
		{
			if (IsNumber(text) && !_allowIntegers && _strings) throw ConverterHelpers.CannotConvert(_type);
			if (!Enum.TryParse(_type, FromJson(text), true, out object? value) || value == null) throw ConverterHelpers.CannotConvert(_type);
			return value;
		}

		/// <summary>The name of a value in JSON, or null when it is written as a number.</summary>
		internal string? Name(object boxed)
		{
			string name = boxed.ToString()!;
			if (IsNumber(name)) return null;
			return ToJson(name);
		}

		internal void Write(Utf8JsonWriter writer, object boxed)
		{
			if (_strings)
			{
				string? name = Name(boxed);
				if (name != null)
				{
					writer.WriteStringValue(name);
					return;
				}
				if (!_allowIntegers) throw ConverterHelpers.CannotConvert(_type);
			}

			if (_unsigned) writer.WriteNumberValue((ulong)ReflectionNative.BoxedIntegerValue(boxed, false));
			else writer.WriteNumberValue(ReflectionNative.BoxedIntegerValue(boxed, true));
		}

		internal void WriteKey(Utf8JsonWriter writer, object boxed)
		{
			string? name = Name(boxed);
			if (name != null) writer.WritePropertyName(name);
			else if (_unsigned) writer.WritePropertyName(((ulong)ReflectionNative.BoxedIntegerValue(boxed, false)).ToString());
			else writer.WritePropertyName(ReflectionNative.BoxedIntegerValue(boxed, true).ToString());
		}
	}

	/// <summary>The converter of an enum: numbers by default, names with <see cref="JsonStringEnumConverter{TEnum}"/>.</summary>
	internal sealed class EnumConverter<T> : JsonConverter<T> where T : struct, Enum
	{
		private readonly EnumNames _names;

		internal EnumConverter(EnumNames names)
		{
			_names = names;
		}

		public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => (T)_names.Read(ref reader);
		public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => _names.Write(writer, value);
		public override T ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => (T)_names.Parse(reader.GetString()!);
		public override void WriteAsPropertyName(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => _names.WriteKey(writer, value);
	}

	/// <summary>The converter of an enum type that is only known when the program runs; its values are in boxes.</summary>
	internal sealed class BoxedEnumConverter : JsonConverter
	{
		private readonly Type _type;
		private readonly EnumNames _names;

		internal BoxedEnumConverter(Type type, EnumNames names)
		{
			_type = type;
			_names = names;
		}

		public override bool CanConvert(Type typeToConvert) => typeToConvert == _type;
		public override Type? Type => _type;

		internal override object? ReadAsObject(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNumberHandling handling) => _names.Read(ref reader);

		internal override void WriteAsObject(Utf8JsonWriter writer, object? value, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			if (value == null) throw ConverterHelpers.CannotConvert(_type);
			_names.Write(writer, value);
		}

		internal override object ReadKeyAsObject(ref Utf8JsonReader reader, JsonSerializerOptions options) => _names.Parse(reader.GetString()!);
		internal override void WriteKeyAsObject(Utf8JsonWriter writer, object value, JsonSerializerOptions options) => _names.WriteKey(writer, value);
	}
}
