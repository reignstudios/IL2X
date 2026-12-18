using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

// System.Text.Json: the writer, the reader, the document, and the serializer on the metadata the JSON source
// generator of the .NET SDK writes into the contexts at the end of this file.

public enum Priority { Low, Normal, High }

[Flags]
public enum Access { None = 0, Read = 1, Write = 2, Admin = 4 }

public record Todo(int Id, string Title, bool Done, DateTime? Due = null);

public class Person
{
	public string Name { get; set; } = "";
	public int Age { get; set; }
	public double? Score { get; set; }
	[JsonPropertyName("mail")] public string? Email { get; set; }
	[JsonIgnore] public string Secret { get; set; } = "hidden";
	public Priority Priority { get; set; }
	public List<string> Tags { get; set; } = new List<string>();
	public Dictionary<string, int> Counts { get; set; } = new Dictionary<string, int>();
	public Todo[]? Todos { get; set; }
	public Person? Friend { get; set; }
	public long Big;
	[JsonInclude] public int Included;
	public required Guid Key { get; init; }
	public int Twice => Age * 2;
}

public struct Point
{
	public int X { get; set; }
	public int Y { get; set; }
}

public class Settings
{
	[JsonPropertyOrder(2)] public string First { get; set; } = "a";
	[JsonPropertyOrder(-1)] public string Second { get; set; } = "b";
	public string Third { get; set; } = "c";
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Maybe { get; set; }
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Count { get; set; }
	[JsonNumberHandling(JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString)] public int Quoted { get; set; }
	[JsonConverter(typeof(JsonStringEnumConverter<Priority>))] public Priority Level { get; set; }
	public Access Access { get; set; }
	public TimeSpan Duration { get; set; }
	public DateTimeOffset When { get; set; }
	public byte[]? Data { get; set; }
	public char Letter { get; set; } = 'x';
	public object? Anything { get; set; }
	public JsonElement Raw { get; set; }
	public Uri? Link { get; set; }
	public Temperature? Heat { get; set; }
}

[JsonConverter(typeof(TemperatureConverter))]
public class Temperature
{
	public Temperature(double degrees) { Degrees = degrees; }
	public double Degrees { get; }
}

public class TemperatureConverter : JsonConverter<Temperature>
{
	public override Temperature Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		string text = reader.GetString()!;
		if (!text.EndsWith("C")) throw new JsonException("A temperature ends with C.");
		return new Temperature(double.Parse(text.Substring(0, text.Length - 1), System.Globalization.CultureInfo.InvariantCulture));
	}

	public override void Write(Utf8JsonWriter writer, Temperature value, JsonSerializerOptions options)
	{
		writer.WriteStringValue(value.Degrees.ToString(System.Globalization.CultureInfo.InvariantCulture) + "C");
	}
}

public class Account
{
	[JsonConstructor]
	public Account(string owner, int balance = 100)
	{
		Owner = owner;
		Balance = balance;
	}

	public string Owner { get; }
	public int Balance { get; }
	public string? Note { get; set; }
}

public class Tracked : IJsonOnSerializing, IJsonOnSerialized, IJsonOnDeserializing, IJsonOnDeserialized
{
	public int Value { get; set; }
	[JsonIgnore] public string Log { get; set; } = "";

	public void OnSerializing() => Log += "serializing ";
	public void OnSerialized() => Log += "serialized ";
	public void OnDeserializing() => Log += "deserializing ";
	public void OnDeserialized() => Log += "deserialized(" + Value + ") ";
}

public class Shapes
{
	public Dictionary<string, Point> Named { get; set; } = new Dictionary<string, Point>();
	public Dictionary<int, string> ById { get; set; } = new Dictionary<int, string>();
	public Dictionary<Priority, bool> ByPriority { get; set; } = new Dictionary<Priority, bool>();
	public IReadOnlyList<int> Numbers { get; set; } = new int[0];
	public IEnumerable<string> Words { get; set; } = new string[0];
	public HashSet<int> Set { get; set; } = new HashSet<int>();
	public Queue<int> Queue { get; set; } = new Queue<int>();
	public int[][] Grid { get; set; } = new int[0][];
	public List<Point?> Maybe { get; set; } = new List<Point?>();
	public Point Origin { get; set; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Person))]
[JsonSerializable(typeof(List<Todo>))]
[JsonSerializable(typeof(Point))]
[JsonSerializable(typeof(Dictionary<string, object>))]
[JsonSerializable(typeof(Account))]
internal partial class AppJsonContext : JsonSerializerContext
{
}

[JsonSerializable(typeof(Settings))]
[JsonSerializable(typeof(Tracked))]
[JsonSerializable(typeof(Shapes))]
[JsonSerializable(typeof(Todo))]
[JsonSerializable(typeof(int[]))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(double))]
internal partial class PlainContext : JsonSerializerContext
{
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, WriteIndented = true, NewLine = "\n", UseStringEnumConverter = true,
	DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, DictionaryKeyPolicy = JsonKnownNamingPolicy.SnakeCaseUpper)]
[JsonSerializable(typeof(Person))]
[JsonSerializable(typeof(Access))]
internal partial class WebContext : JsonSerializerContext
{
}

internal static class Program
{
	private static string Utf8(MemoryStream stream) => Encoding.UTF8.GetString(stream.ToArray());

	private static void Writer()
	{
		Console.WriteLine("-- writer");

		var stream = new MemoryStream();
		using (var writer = new Utf8JsonWriter(stream))
		{
			writer.WriteStartObject();
			writer.WriteString("text", "plain");
			writer.WriteString("escaped", "quote \" backslash \\ tab \t newline \n <tag> & 'apos' + caf\u00E9 \u20AC \uD83D\uDE00 \u0001");
			writer.WriteNumber("int", -42);
			writer.WriteNumber("long", long.MinValue);
			writer.WriteNumber("ulong", ulong.MaxValue);
			writer.WriteNumber("double", 1.5);
			writer.WriteNumber("small", 0.1);
			writer.WriteNumber("large", 1e20);
			writer.WriteNumber("float", 2.25f);
			writer.WriteBoolean("yes", true);
			writer.WriteBoolean("no", false);
			writer.WriteNull("nothing");
			writer.WriteString("null string", (string?)null);
			writer.WriteBase64String("bytes", new byte[] { 1, 2, 3, 254, 255 });
			writer.WriteString("utc", new DateTime(2024, 5, 17, 8, 30, 0, DateTimeKind.Utc));
			writer.WriteString("unspecified", new DateTime(2024, 5, 17, 8, 30, 0, 250));
			writer.WriteString("date", new DateTime(2024, 12, 31));
			writer.WriteString("offset", new DateTimeOffset(2024, 5, 17, 8, 30, 0, TimeSpan.FromHours(2)));
			writer.WriteString("guid", new Guid("01234567-89ab-cdef-0123-456789abcdef"));
			writer.WriteStartArray("array");
			writer.WriteNumberValue(1);
			writer.WriteStringValue("two");
			writer.WriteStartObject();
			writer.WriteEndObject();
			writer.WriteStartArray();
			writer.WriteEndArray();
			writer.WriteNullValue();
			writer.WriteEndArray();
			writer.WritePropertyName("raw");
			writer.WriteRawValue("{\"a\": [1, 2]}");
			writer.WriteStartObject(JsonEncodedText.Encode("encoded name <>"));
			writer.WriteEndObject();
			writer.WriteEndObject();

			Console.WriteLine("depth " + writer.CurrentDepth + ", pending " + (writer.BytesPending > 0) + ", committed " + writer.BytesCommitted);
			writer.Flush();
			Console.WriteLine("pending " + writer.BytesPending + ", committed " + (writer.BytesCommitted == stream.Length));
		}
		Console.WriteLine(Utf8(stream));

		var buffer = new ArrayBufferWriter<byte>();
		var options = new JsonWriterOptions { Indented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
		using (var writer = new Utf8JsonWriter(buffer, options))
		{
			writer.WriteStartObject();
			writer.WriteString("relaxed", "quote \" <tag> & 'apos' + caf\u00E9 \u20AC \u0001");
			writer.WriteStartArray("empty");
			writer.WriteEndArray();
			writer.WriteStartObject("none");
			writer.WriteEndObject();
			writer.WriteStartArray("list");
			writer.WriteNumberValue(1);
			writer.WriteStartObject();
			writer.WriteBoolean("deep", true);
			writer.WriteEndObject();
			writer.WriteEndArray();
			writer.WriteEndObject();
		}
		Console.WriteLine(Ascii(Encoding.UTF8.GetString(buffer.WrittenSpan)));

		var tabs = new MemoryStream();
		using (var writer = new Utf8JsonWriter(tabs, new JsonWriterOptions { Indented = true, NewLine = "\n", IndentCharacter = '\t', IndentSize = 1 }))
		{
			writer.WriteStartArray();
			writer.WriteStartArray();
			writer.WriteNumberValue(1);
			writer.WriteEndArray();
			writer.WriteEndArray();
		}
		Console.WriteLine(Utf8(tabs).Replace("\t", "<tab>"));

		Try("value in object", () => { using var w = new Utf8JsonWriter(new MemoryStream()); w.WriteStartObject(); w.WriteNumberValue(1); });
		Try("two roots", () => { using var w = new Utf8JsonWriter(new MemoryStream()); w.WriteNumberValue(1); w.WriteNumberValue(2); });
		Try("wrong end", () => { using var w = new Utf8JsonWriter(new MemoryStream()); w.WriteStartObject(); w.WriteEndArray(); });
		Try("NaN", () => { using var w = new Utf8JsonWriter(new MemoryStream()); w.WriteNumberValue(double.NaN); });
		Try("bad raw", () => { using var w = new Utf8JsonWriter(new MemoryStream()); w.WriteRawValue("{oops}"); });

		Console.WriteLine(JsonEncodedText.Encode("a\"b<c").ToString());
		Console.WriteLine(JsonNamingPolicy.CamelCase.ConvertName("URLValue") + " " + JsonNamingPolicy.CamelCase.ConvertName("FirstName") + " " + JsonNamingPolicy.CamelCase.ConvertName("ID"));
		Console.WriteLine(JsonNamingPolicy.SnakeCaseLower.ConvertName("FirstName2 URLValue") + " " + JsonNamingPolicy.SnakeCaseUpper.ConvertName("firstName") + " "
			+ JsonNamingPolicy.KebabCaseLower.ConvertName("XMLHttpRequest") + " " + JsonNamingPolicy.KebabCaseUpper.ConvertName("IOStream"));
	}

	private static void Try(string what, Action action)
	{
		try
		{
			action();
			Console.WriteLine(what + ": no exception");
		}
		catch (Exception e)
		{
			Console.WriteLine(what + ": " + (e is JsonException ? "JsonException" : e.GetType().Name));
		}
	}

	/// <summary>Text with the characters outside of ASCII as their numbers, so that the output does not depend on the encoding of the console.</summary>
	private static string Ascii(string text)
	{
		var result = new StringBuilder();
		foreach (char c in text)
		{
			if (c >= 0x20 && c < 0x7F || c == '\n') result.Append(c);
			else result.Append('{').Append(((int)c).ToString("X4")).Append('}');
		}
		return result.ToString();
	}

	private static void Tokens(string json, JsonReaderOptions options = default)
	{
		var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json), options);
		var line = new StringBuilder();
		try
		{
			while (reader.Read())
			{
				line.Append(reader.TokenType);
				switch (reader.TokenType)
				{
					case JsonTokenType.PropertyName:
					case JsonTokenType.String:
						line.Append('(').Append(Ascii(reader.GetString()!)).Append(')');
						break;
					case JsonTokenType.Number:
						line.Append('(').Append(Encoding.UTF8.GetString(reader.ValueSpan)).Append(')');
						break;
					case JsonTokenType.Comment:
						line.Append('(').Append(reader.GetComment()).Append(')');
						break;
				}
				line.Append('@').Append(reader.CurrentDepth).Append(' ');
			}
			Console.WriteLine(line.ToString().TrimEnd() + " | consumed " + reader.BytesConsumed);
		}
		catch (JsonException e)
		{
			Console.WriteLine(line.ToString() + "! " + e.Message);
		}
	}

	private static void Reader()
	{
		Console.WriteLine("-- reader");
		Tokens("{\"a\": 1, \"b\": [true, false, null, \"x\\ty\\u0041\\uD83D\\uDE00\"], \"c\": {\"d\": -1.5e3}}");
		Tokens("  [ ]  ");
		Tokens("42");
		Tokens("\"only\"");
		Tokens("[1, /* inner */ 2] // tail", new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip });
		Tokens("[1, /* inner */ 2] // tail", new JsonReaderOptions { CommentHandling = JsonCommentHandling.Allow });
		Tokens("[1, 2,]", new JsonReaderOptions { AllowTrailingCommas = true });
		Tokens("{\"a\": 1,}", new JsonReaderOptions { AllowTrailingCommas = true });
		Tokens("[[[1]]]", new JsonReaderOptions { MaxDepth = 2 });

		Tokens("");
		Tokens("[1, 2,]");
		Tokens("{\"a\": 1,}");
		Tokens("{\"a\" 1}");
		Tokens("{a: 1}");
		Tokens("[1 2]");
		Tokens("[01]");
		Tokens("[1.]");
		Tokens("[-]");
		Tokens("[tru]");
		Tokens("[nul");
		Tokens("\"open");
		Tokens("\"bad \\q escape\"");
		Tokens("\"line\nbreak\"");
		Tokens("{\"a\": 1} 2");
		Tokens("[1, 2");
		Tokens("{\"a\":");
		Tokens("[1] // comment");
		Tokens("{\n  \"a\": 1,\n  \"b\": ?\n}");
		Tokens("]");

		var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes("{\"skip\": {\"x\": [1, 2, {\"y\": 3}]}, \"n\": 12345678901, \"d\": 2.5, \"s\": \"text\", \"g\": \"01234567-89ab-cdef-0123-456789abcdef\","
			+ " \"t\": \"2024-05-17T08:30:00Z\", \"b\": \"AQID\", \"f\": 1e2}"));
		reader.Read();
		reader.Read();
		Console.WriteLine(reader.ValueTextEquals("skip") + " " + reader.ValueTextEquals("other"));
		reader.Skip();
		Console.WriteLine(reader.TokenType + " " + reader.CurrentDepth);
		reader.Read();
		reader.Read();
		Console.WriteLine(reader.TryGetInt32(out int _) + " " + reader.GetInt64() + " " + reader.GetDouble());
		reader.Read();
		reader.Read();
		Console.WriteLine(reader.GetDouble() + " " + reader.GetSingle() + " " + reader.TryGetInt64(out long _));
		reader.Read();
		reader.Read();
		Console.WriteLine(reader.GetString() + " " + reader.TryGetGuid(out Guid _) + " " + reader.TryGetDateTime(out DateTime _));
		reader.Read();
		reader.Read();
		Console.WriteLine(reader.GetGuid());
		reader.Read();
		reader.Read();
		DateTime time = reader.GetDateTime();
		Console.WriteLine(time.Ticks + " " + time.Kind);
		reader.Read();
		reader.Read();
		Console.WriteLine(string.Join(",", reader.GetBytesFromBase64()));
		reader.Read();
		reader.Read();
		Console.WriteLine(reader.TryGetInt32(out int _) + " " + reader.GetDouble());

		bool threw = false;
		try
		{
			reader.GetString();
		}
		catch (InvalidOperationException e)
		{
			threw = true;
			Console.WriteLine(e.Message);
		}
		Console.WriteLine(threw);

		// text in two pieces
		byte[] all = Encoding.UTF8.GetBytes("[\"first\", 123456, {\"k\": true}]");
		var state = new JsonReaderState();
		var pieces = new StringBuilder();
		int consumed = 0;
		foreach (int cut in new[] { 13, all.Length })
		{
			var piece = new Utf8JsonReader(new ReadOnlySpan<byte>(all, consumed, cut - consumed), cut == all.Length, state);
			while (piece.Read()) pieces.Append(piece.TokenType).Append(' ');
			consumed += (int)piece.BytesConsumed;
			state = piece.CurrentState;
			pieces.Append("| ");
		}
		Console.WriteLine(pieces.ToString().TrimEnd());
	}

	private static void Document()
	{
		Console.WriteLine("-- document");
		using JsonDocument document = JsonDocument.Parse("{\"name\": \"caf\\u00E9\", \"n\": [1, 2.5, -3e2, 18446744073709551615], \"o\": {\"t\": true, \"f\": false, \"z\": null}, \"dup\": 1, \"dup\": 2, \"e\": [], \"s\": \"\"}");
		JsonElement root = document.RootElement;
		Console.WriteLine(root.ValueKind + " " + root.GetPropertyCount());
		Console.WriteLine(Ascii(root.GetProperty("name").GetString()!) + " " + root.GetProperty("name").GetRawText() + " " + root.GetProperty("name").ValueEquals("caf\u00E9"));

		JsonElement numbers = root.GetProperty("n");
		Console.WriteLine(numbers.GetArrayLength() + " " + numbers[0].GetInt32() + " " + numbers[1].GetDouble() + " " + numbers[2].GetDouble() + " " + numbers[3].GetUInt64());
		Console.WriteLine(numbers[1].TryGetInt32(out int _) + " " + numbers[3].TryGetInt64(out long _) + " " + numbers[2].GetRawText() + " " + numbers.GetRawText());
		foreach (JsonElement item in numbers.EnumerateArray()) Console.Write(item.ValueKind + ":" + item.ToString() + " ");
		Console.WriteLine();

		foreach (JsonProperty property in root.GetProperty("o").EnumerateObject())
		{
			Console.Write(property.Name + "=" + property.Value.ValueKind + "/" + property.Value.ToString() + "/" + property.Value.GetRawText() + " ");
		}
		Console.WriteLine();
		Console.WriteLine(root.GetProperty("o").GetProperty("t").GetBoolean() + " " + root.GetProperty("dup").GetInt32() + " " + root.TryGetProperty("missing", out JsonElement _)
			+ " " + root.GetProperty("e").GetArrayLength() + " [" + root.GetProperty("s").GetString() + "] " + (root.GetProperty("o").GetProperty("z").GetString() == null));
		Console.WriteLine(root.GetProperty("o").ToString());

		var names = new List<string>();
		foreach (JsonProperty property in root.EnumerateObject()) names.Add(property.Name);
		Console.WriteLine(string.Join(",", names));

		Try("missing property", () => root.GetProperty("missing"));
		Try("wrong kind", () => root.GetProperty("name").GetInt32());
		Try("index", () => { JsonElement unused = numbers[9]; });
		Try("format", () => numbers[1].GetInt32());
		Try("parse", () => JsonDocument.Parse("{\"a\": }"));
		Try("comments", () => JsonDocument.Parse("[1] // x"));

		JsonElement copy = root.GetProperty("o").Clone();
		using (JsonDocument other = JsonDocument.Parse("[1, /* c */ 2,]", new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }))
		{
			Console.WriteLine(other.RootElement.GetArrayLength() + " " + other.RootElement.GetRawText());
		}
		Console.WriteLine(copy.GetProperty("f").GetBoolean() + " " + default(JsonElement).ValueKind);

		var stream = new MemoryStream();
		using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, NewLine = "\n" }))
		{
			root.WriteTo(writer);
		}
		Console.WriteLine(Ascii(Utf8(stream)));

		using JsonDocument fromStream = JsonDocument.Parse(new MemoryStream(Encoding.UTF8.GetBytes("\"text\"")));
		Console.WriteLine(fromStream.RootElement.ValueKind + " " + fromStream.RootElement);
		Console.WriteLine(JsonElement.DeepEquals(JsonDocument.Parse("{\"a\": 1, \"b\": [1.0, 2]}").RootElement, JsonDocument.Parse("{\"b\":[1,2],\"a\":1}").RootElement));
	}

	private static void Fail<T>(string what, Func<T> action)
	{
		try
		{
			T value = action();
			Console.WriteLine(what + ": no exception: " + value);
		}
		catch (JsonException e)
		{
			Console.WriteLine(what + ": JsonException: " + e.Message + " [" + e.Path + "]");
		}
		catch (Exception e)
		{
			Console.WriteLine(what + ": " + e.GetType().Name);
		}
	}

	// Several methods and not one: a method of that length becomes one C function, and the compiler of Firefox
	// for asm.js takes more memory the larger a function is (DOCS.md, "asm.js").
	private static void Serializer()
	{
		Console.WriteLine("-- serializer");

		SerializerPerson();
		SerializerLists();
		SerializerAttributes();
		SerializerCollections();
		SerializerCallbacks();
		SerializerTypes();
		SerializerFailures();
	}

	private static void SerializerPerson()
	{
		var person = new Person
		{
			Name = "Ada <Lovelace>",
			Age = 36,
			Score = 91.5,
			Email = "ada@example.org",
			Priority = Priority.High,
			Tags = { "math", "engine" },
			Counts = { ["notes"] = 7, ["Papers"] = 1 },
			Todos = new[] { new Todo(1, "Write", true), new Todo(2, "Publish", false, new DateTime(1843, 9, 1, 0, 0, 0, DateTimeKind.Utc)) },
			Friend = new Person { Name = "Charles", Key = Guid.Empty, Counts = { ["myKey"] = 1 } },
			Big = 5,
			Included = 9,
			Key = new Guid("01234567-89ab-cdef-0123-456789abcdef")
		};

		string json = JsonSerializer.Serialize(person, AppJsonContext.Default.Person);
		Console.WriteLine(json);

		Person back = JsonSerializer.Deserialize(json, AppJsonContext.Default.Person)!;
		Console.WriteLine(back.Name + " " + back.Age + " " + back.Score + " " + back.Email + " " + back.Secret + " " + back.Priority + " " + string.Join("+", back.Tags) + " " + back.Counts["notes"]
			+ " " + back.Todos!.Length + " " + back.Todos[0] + " " + back.Todos[1].Title + "/" + back.Todos[1].Due!.Value.Ticks + "/" + back.Todos[1].Due!.Value.Kind + " " + back.Friend!.Name + " " + (back.Friend.Friend == null) + " " + back.Big + " " + back.Included + " " + back.Key);
		Console.WriteLine(JsonSerializer.Serialize(back, AppJsonContext.Default.Person) == json);

		// the same type with other options: names, indentation, enums as text, nulls left out
		Console.WriteLine(JsonSerializer.Serialize(person.Friend, WebContext.Default.Person));
		Console.WriteLine(JsonSerializer.Serialize(Access.Read | Access.Admin, WebContext.Default.Access) + " " + JsonSerializer.Serialize((Access)64, WebContext.Default.Access)
			+ " " + JsonSerializer.Deserialize("\"write, READ\"", WebContext.Default.Access) + " " + JsonSerializer.Deserialize("4", WebContext.Default.Access));
		Person web = JsonSerializer.Deserialize("{\"NAME\": \"Upper\", \"age\": \"41\", \"priority\": \"normal\", \"key\": \"01234567-89ab-cdef-0123-456789abcdef\", \"unknown\": [1, {\"x\": 2}]}", WebContext.Default.Person)!;
		Console.WriteLine(web.Name + " " + web.Age + " " + web.Priority);
	}

	private static void SerializerLists()
	{
		// lists, records with constructors, structs, dictionaries of anything
		string list = JsonSerializer.Serialize(new List<Todo> { new Todo(1, "a", false), new Todo(2, "b", true, new DateTime(2024, 5, 17)) }, AppJsonContext.Default.ListTodo);
		Console.WriteLine(list);
		List<Todo> todos = JsonSerializer.Deserialize(list, AppJsonContext.Default.ListTodo)!;
		Console.WriteLine(todos.Count + " " + todos[0] + " " + todos[1].Title + "/" + todos[1].Due!.Value.Ticks + "/" + todos[1].Due!.Value.Kind);
		Console.WriteLine(JsonSerializer.Deserialize("{\"title\": \"partial\"}", PlainContext.Default.Todo) + " | " + JsonSerializer.Deserialize("{\"Title\": \"partial\", \"Id\": 3}", PlainContext.Default.Todo));

		Point point = JsonSerializer.Deserialize("{\"y\": 4, \"x\": 3, \"z\": 5}", AppJsonContext.Default.Point);
		Console.WriteLine(point.X + "," + point.Y + " " + JsonSerializer.Serialize(point, AppJsonContext.Default.Point));

		Account account = JsonSerializer.Deserialize("{\"note\": \"vip\", \"owner\": \"Grace\"}", AppJsonContext.Default.Account)!;
		Console.WriteLine(account.Owner + " " + account.Balance + " " + account.Note + " " + JsonSerializer.Serialize(account, AppJsonContext.Default.Account));

		var bag = new Dictionary<string, object> { ["text"] = "t", ["number"] = 1.5, ["flag"] = true, ["point"] = new Point { X = 1, Y = 2 }, ["nothing"] = null!, ["list"] = new List<Todo> { new Todo(7, "x", true) } };
		string bagJson = JsonSerializer.Serialize(bag, AppJsonContext.Default.DictionaryStringObject);
		Console.WriteLine(bagJson);
		Dictionary<string, object> bagBack = JsonSerializer.Deserialize(bagJson, AppJsonContext.Default.DictionaryStringObject)!;
		var kinds = new List<string>();
		foreach (KeyValuePair<string, object> entry in bagBack) kinds.Add(entry.Key + ":" + (entry.Value == null ? "null" : entry.Value.GetType().Name + "/" + ((JsonElement)entry.Value).ValueKind));
		Console.WriteLine(string.Join(" ", kinds));
	}

	private static void SerializerAttributes()
	{
		// attributes of properties and the built-in converters
		var settings = new Settings
		{
			Quoted = 12,
			Level = Priority.Normal,
			Access = Access.Read | Access.Write,
			Duration = new TimeSpan(1, 2, 3, 4, 5),
			When = new DateTimeOffset(2024, 5, 17, 8, 30, 0, 123, TimeSpan.FromMinutes(-150)),
			Data = new byte[] { 1, 2, 3 },
			Anything = new Todo(5, "boxed", true),
			Raw = JsonDocument.Parse("[1, {\"k\": null}]").RootElement,
			Link = new Uri("https://example.org/a b?q=1"),
			Heat = new Temperature(21.5)
		};
		string settingsJson = JsonSerializer.Serialize(settings, PlainContext.Default.Settings);
		Console.WriteLine(settingsJson);
		Settings settingsBack = JsonSerializer.Deserialize(settingsJson, PlainContext.Default.Settings)!;
		Console.WriteLine(settingsBack.Quoted + " " + settingsBack.Level + " " + settingsBack.Access + " " + settingsBack.Duration + " " + settingsBack.When.Ticks + "/" + settingsBack.When.Offset
			+ " " + settingsBack.Data!.Length + " " + settingsBack.Letter + " " + settingsBack.Anything!.GetType().Name + " " + settingsBack.Raw.GetArrayLength() + " " + settingsBack.Link + " " + settingsBack.Heat!.Degrees);
		Settings sparse = JsonSerializer.Deserialize("{\"Quoted\": 7, \"Level\": 2, \"Maybe\": \"m\", \"Count\": 3, \"Heat\": null, \"Letter\": \"\\u00e9\"}", PlainContext.Default.Settings)!;
		Console.WriteLine(sparse.Quoted + " " + sparse.Level + " " + sparse.Maybe + " " + sparse.Count + " " + (sparse.Heat == null) + " " + (int)sparse.Letter + " " + sparse.First);
		Try("element that is no value", () => JsonSerializer.Serialize(sparse, PlainContext.Default.Settings));
		sparse.Raw = JsonDocument.Parse("7").RootElement;
		Console.WriteLine(Ascii(JsonSerializer.Serialize(sparse, PlainContext.Default.Settings)));
	}

	private static void SerializerCollections()
	{
		// collections
		var shapes = new Shapes
		{
			Named = { ["a"] = new Point { X = 1 } },
			ById = { [7] = "seven", [-1] = "minus" },
			ByPriority = { [Priority.High] = true },
			Numbers = new List<int> { 1, 2, 3 },
			Words = new[] { "x", "y" },
			Set = { 5 },
			Queue = new Queue<int>(new[] { 1, 2 }),
			Grid = new[] { new[] { 1, 2 }, new int[0], new[] { 3 } },
			Maybe = { new Point { Y = 2 }, null },
			Origin = new Point { X = -1, Y = -2 }
		};
		string shapesJson = JsonSerializer.Serialize(shapes, PlainContext.Default.Shapes);
		Console.WriteLine(shapesJson);
		Shapes shapesBack = JsonSerializer.Deserialize(shapesJson, PlainContext.Default.Shapes)!;
		Console.WriteLine(JsonSerializer.Serialize(shapesBack, PlainContext.Default.Shapes) == shapesJson);
		Console.WriteLine(shapesBack.Named["a"].X + " " + shapesBack.ById[7] + " " + shapesBack.ByPriority[Priority.High] + " " + shapesBack.Numbers.Count + " " + shapesBack.Grid[2][0]
			+ " " + shapesBack.Maybe[0]!.Value.Y + " " + (shapesBack.Maybe[1] == null) + " " + shapesBack.Queue.Dequeue() + " " + shapesBack.Set.Contains(5));
	}

	private static void SerializerCallbacks()
	{
		// callbacks
		var tracked = new Tracked { Value = 3 };
		Console.WriteLine(JsonSerializer.Serialize(tracked, PlainContext.Default.Tracked) + " " + tracked.Log);
		Console.WriteLine(JsonSerializer.Deserialize("{\"Value\": 8}", PlainContext.Default.Tracked)!.Log);
	}

	private static void SerializerTypes()
	{
		// other ways to say which type
		Console.WriteLine(JsonSerializer.Serialize(new Todo(1, "by type", false), typeof(Todo), PlainContext.Default));
		Console.WriteLine(JsonSerializer.Serialize(new Todo(2, "by options", false), PlainContext.Default.Options));
		Console.WriteLine(JsonSerializer.Serialize((object)new Todo(3, "as object", false), PlainContext.Default.Options));
		Console.WriteLine(JsonSerializer.Deserialize<Todo>("{\"Id\": 4, \"Title\": \"generic\", \"Done\": true}", PlainContext.Default.Options));
		Console.WriteLine(JsonSerializer.Deserialize("{\"Id\": 5, \"Title\": \"typeof\", \"Done\": true}", typeof(Todo), PlainContext.Default));
		Console.WriteLine(Encoding.UTF8.GetString(JsonSerializer.SerializeToUtf8Bytes(new[] { 1, 2, 3 }, PlainContext.Default.Int32Array)) + " " + JsonSerializer.Serialize(true, PlainContext.Default.Boolean)
			+ " " + JsonSerializer.Serialize("s\"q", PlainContext.Default.String) + " " + JsonSerializer.Serialize(0.1 + 0.2, PlainContext.Default.Double)
			+ " " + JsonSerializer.Deserialize(" [ 4 , 5 ] ", PlainContext.Default.Int32Array)!.Length + " " + (JsonSerializer.Deserialize("null", PlainContext.Default.Todo) == null));

		JsonElement element = JsonSerializer.SerializeToElement(new Todo(6, "element", true), PlainContext.Default.Todo);
		Console.WriteLine(element.GetProperty("Title").GetString() + " " + JsonSerializer.Deserialize(element, PlainContext.Default.Todo));

		var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes("[{\"Id\": 1, \"Title\": \"r1\", \"Done\": false}, {\"Id\": 2, \"Title\": \"r2\", \"Done\": true}]"));
		reader.Read();
		reader.Read();
		Console.Write(JsonSerializer.Deserialize(ref reader, PlainContext.Default.Todo) + " " + reader.TokenType + " ");
		reader.Read();
		Console.WriteLine(JsonSerializer.Deserialize(ref reader, PlainContext.Default.Todo) + " " + reader.TokenType);

		var stream = new MemoryStream();
		using (var writer = new Utf8JsonWriter(stream))
		{
			writer.WriteStartObject();
			writer.WritePropertyName("todo");
			JsonSerializer.Serialize(writer, new Todo(7, "writer", false), PlainContext.Default.Todo);
			writer.WriteEndObject();
		}
		Console.WriteLine(Utf8(stream));
	}

	private static void SerializerFailures()
	{
		// what goes wrong
		Fail("wrong type", () => JsonSerializer.Deserialize("{\"name\": \"x\", \"age\": \"old\", \"key\": \"01234567-89ab-cdef-0123-456789abcdef\"}", AppJsonContext.Default.Person));
		Fail("nested", () => JsonSerializer.Deserialize("{\"key\": \"01234567-89ab-cdef-0123-456789abcdef\",\n \"todos\": [{\"id\": 1}, {\"id\": true}]}", AppJsonContext.Default.Person));
		Fail("dictionary", () => JsonSerializer.Deserialize("{\"key\": \"01234567-89ab-cdef-0123-456789abcdef\", \"counts\": {\"a b\": 1, \"c\": null}}", AppJsonContext.Default.Person));
		Fail("required", () => JsonSerializer.Deserialize("{\"name\": \"x\"}", AppJsonContext.Default.Person));
		Fail("not an object", () => JsonSerializer.Deserialize("[1]", AppJsonContext.Default.Person));
		Fail("syntax", () => JsonSerializer.Deserialize("{\"name\": \"x\", \"age\": }", AppJsonContext.Default.Person));
		Fail("trailing", () => JsonSerializer.Deserialize("{\"x\": 1} x", AppJsonContext.Default.Point));
		Fail("empty", () => JsonSerializer.Deserialize("", AppJsonContext.Default.Point));
		Fail("null struct", () => JsonSerializer.Deserialize("null", AppJsonContext.Default.Point));
		Fail("enum text", () => JsonSerializer.Deserialize("{\"key\": \"01234567-89ab-cdef-0123-456789abcdef\", \"priority\": \"High\"}", AppJsonContext.Default.Person));
		Fail("enum name", () => JsonSerializer.Deserialize("\"nothing\"", WebContext.Default.Access));
		Fail("guid", () => JsonSerializer.Deserialize("{\"key\": \"0123\"}", AppJsonContext.Default.Person));
		Fail("converter", () => JsonSerializer.Deserialize("{\"Heat\": \"21F\"}", PlainContext.Default.Settings));
		Fail("overflow", () => JsonSerializer.Deserialize("{\"x\": 3000000000}", AppJsonContext.Default.Point));
		Fail("fraction", () => JsonSerializer.Deserialize("{\"x\": 1.5}", AppJsonContext.Default.Point));
		Fail("char", () => JsonSerializer.Deserialize("{\"Letter\": \"ab\"}", PlainContext.Default.Settings));
		Fail("no metadata", () => JsonSerializer.Serialize(new Shapes(), typeof(Shapes), AppJsonContext.Default));

		var loop = new Person { Name = "loop", Key = Guid.Empty };
		loop.Friend = loop;
		Try("cycle", () => JsonSerializer.Serialize(loop, AppJsonContext.Default.Person));
	}

	private static async Task Streams()
	{
		Console.WriteLine("-- streams");
		var stream = new MemoryStream();
		await JsonSerializer.SerializeAsync(stream, new List<Todo> { new Todo(1, "async", true) }, AppJsonContext.Default.ListTodo);
		Console.WriteLine(Utf8(stream));

		stream.Position = 0;
		List<Todo>? todos = await JsonSerializer.DeserializeAsync(stream, AppJsonContext.Default.ListTodo);
		Console.WriteLine(todos!.Count + " " + todos[0]);

		var withMark = new MemoryStream(new byte[] { 0xEF, 0xBB, 0xBF, (byte)'[', (byte)'1', (byte)']' });
		Console.WriteLine(JsonSerializer.Deserialize(withMark, PlainContext.Default.Int32Array)![0]);

		var sync = new MemoryStream();
		JsonSerializer.Serialize(sync, new Point { X = 1, Y = 2 }, AppJsonContext.Default.Point);
		Console.WriteLine(Utf8(sync));
	}

	private static int Main()
	{
		Writer();
		Reader();
		Document();
		Serializer();
		Streams().GetAwaiter().GetResult();
		return 0;
	}
}
