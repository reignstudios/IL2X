using System.Diagnostics.CodeAnalysis;

// The attributes and enumerations of System.Text.Json.Serialization.
//
// IL2X keeps no metadata about properties and their attributes, so nothing here is looked at when a program
// runs. The attributes work the way they do with .NET Native AOT: the JSON source generator of the .NET SDK
// reads them when the program is built and writes what they say into the metadata of a
// JsonSerializerContext (see JsonTypeInfo.cs).

namespace System.Text.Json.Serialization
{
	/// <summary>Base class of the attributes of System.Text.Json.</summary>
	public abstract class JsonAttribute : Attribute
	{
	}

	/// <summary>When a property is left out.</summary>
	public enum JsonIgnoreCondition
	{
		/// <summary>The property is written and read.</summary>
		Never = 0,
		/// <summary>The property is neither written nor read.</summary>
		Always = 1,
		/// <summary>The property is not written when it has the default value of its type.</summary>
		WhenWritingDefault = 2,
		/// <summary>The property is not written when it is null.</summary>
		WhenWritingNull = 3,
		/// <summary>The property is read but not written.</summary>
		WhenWriting = 4,
		/// <summary>The property is written but not read.</summary>
		WhenReading = 5
	}

	[Flags]
	public enum JsonNumberHandling
	{
		/// <summary>Numbers are JSON numbers.</summary>
		Strict = 0,
		/// <summary>Numbers are also read from strings like "12".</summary>
		AllowReadingFromString = 1,
		/// <summary>Numbers are written as strings.</summary>
		WriteAsString = 2,
		/// <summary>"NaN", "Infinity" and "-Infinity" are read and written as strings.</summary>
		AllowNamedFloatingPointLiterals = 4
	}

	public enum JsonKnownNamingPolicy
	{
		Unspecified = 0,
		CamelCase = 1,
		SnakeCaseLower = 2,
		SnakeCaseUpper = 3,
		KebabCaseLower = 4,
		KebabCaseUpper = 5
	}

	[Flags]
	public enum JsonSourceGenerationMode
	{
		Default = 0,
		Metadata = 1,
		Serialization = 2
	}

	public enum JsonUnmappedMemberHandling
	{
		/// <summary>Properties of the JSON text that the type does not have are read over.</summary>
		Skip = 0,
		/// <summary>Such properties are an error (JsonException).</summary>
		Disallow = 1
	}

	public enum JsonObjectCreationHandling
	{
		Replace = 0,
		Populate = 1
	}

	public enum JsonUnknownTypeHandling
	{
		/// <summary>A value read as object is a JsonElement.</summary>
		JsonElement = 0,
		JsonNode = 1
	}

	public enum JsonUnknownDerivedTypeHandling
	{
		FailSerialization = 0,
		FallBackToBaseType = 1,
		FallBackToNearestAncestor = 2
	}

	public enum JsonKnownReferenceHandler
	{
		Unspecified = 0,
		Preserve = 1,
		IgnoreCycles = 2
	}

	/// <summary>Tells the source generator to write the metadata of a type into the context the attribute is on.</summary>
	[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
	public sealed class JsonSerializableAttribute : JsonAttribute
	{
		public JsonSerializableAttribute(Type type) { }

		/// <summary>The name of the property of the context for the type.</summary>
		public string? TypeInfoPropertyName { get; set; }

		public JsonSourceGenerationMode GenerationMode { get; set; }
	}

	/// <summary>The options the source generator builds into a context.</summary>
	[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
	public sealed class JsonSourceGenerationOptionsAttribute : JsonAttribute
	{
		public JsonSourceGenerationOptionsAttribute() { }
		public JsonSourceGenerationOptionsAttribute(JsonSerializerDefaults defaults) { Defaults = defaults; }

		public JsonSerializerDefaults Defaults { get; }
		public bool AllowDuplicateProperties { get; set; }
		public bool AllowOutOfOrderMetadataProperties { get; set; }
		public bool AllowTrailingCommas { get; set; }
		public Type[]? Converters { get; set; }
		public int DefaultBufferSize { get; set; }
		public JsonIgnoreCondition DefaultIgnoreCondition { get; set; }
		public JsonKnownNamingPolicy DictionaryKeyPolicy { get; set; }
		public bool IgnoreReadOnlyFields { get; set; }
		public bool IgnoreReadOnlyProperties { get; set; }
		public bool IncludeFields { get; set; }
		public int MaxDepth { get; set; }
		public JsonNumberHandling NumberHandling { get; set; }
		public JsonObjectCreationHandling PreferredObjectCreationHandling { get; set; }
		public bool PropertyNameCaseInsensitive { get; set; }
		public JsonKnownNamingPolicy PropertyNamingPolicy { get; set; }
		public JsonCommentHandling ReadCommentHandling { get; set; }
		public JsonKnownReferenceHandler ReferenceHandler { get; set; }
		public bool RespectNullableAnnotations { get; set; }
		public bool RespectRequiredConstructorParameters { get; set; }
		public JsonUnknownTypeHandling UnknownTypeHandling { get; set; }
		public JsonUnmappedMemberHandling UnmappedMemberHandling { get; set; }
		public bool WriteIndented { get; set; }
		public char IndentCharacter { get; set; }
		public int IndentSize { get; set; }
		public JsonSourceGenerationMode GenerationMode { get; set; }
		public bool UseStringEnumConverter { get; set; }
		public string? NewLine { get; set; }
	}

	/// <summary>The name of a property in JSON.</summary>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
	public sealed class JsonPropertyNameAttribute : JsonAttribute
	{
		public JsonPropertyNameAttribute(string name) { Name = name; }
		public string Name { get; }
	}

	/// <summary>Leaves a property out, always or under a condition.</summary>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
	public sealed class JsonIgnoreAttribute : JsonAttribute
	{
		public JsonIgnoreCondition Condition { get; set; } = JsonIgnoreCondition.Always;
	}

	/// <summary>Includes a field, or a property that is not public.</summary>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
	public sealed class JsonIncludeAttribute : JsonAttribute
	{
	}

	/// <summary>The property has to be in the JSON text that is read.</summary>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
	public sealed class JsonRequiredAttribute : JsonAttribute
	{
	}

	/// <summary>Where a property is written: lower numbers first, the default is 0.</summary>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
	public sealed class JsonPropertyOrderAttribute : JsonAttribute
	{
		public JsonPropertyOrderAttribute(int order) { Order = order; }
		public int Order { get; }
	}

	/// <summary>The converter of a type or of a property.</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Interface, AllowMultiple = false)]
	public class JsonConverterAttribute : JsonAttribute
	{
		public JsonConverterAttribute(Type converterType) { ConverterType = converterType; }
		protected JsonConverterAttribute() { }

		public Type? ConverterType { get; }

		public virtual JsonConverter? CreateConverter(Type typeToConvert) => null;
	}

	/// <summary>The constructor objects are made with when they are read.</summary>
	[AttributeUsage(AttributeTargets.Constructor, AllowMultiple = false)]
	public sealed class JsonConstructorAttribute : JsonAttribute
	{
	}

	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
	public sealed class JsonNumberHandlingAttribute : JsonAttribute
	{
		public JsonNumberHandlingAttribute(JsonNumberHandling handling) { Handling = handling; }
		public JsonNumberHandling Handling { get; }
	}

	/// <summary>Deviation from .NET: extension data (properties of the JSON text without a member) is not collected.</summary>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
	public sealed class JsonExtensionDataAttribute : JsonAttribute
	{
	}

	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface, AllowMultiple = false, Inherited = false)]
	public sealed class JsonUnmappedMemberHandlingAttribute : JsonAttribute
	{
		public JsonUnmappedMemberHandlingAttribute(JsonUnmappedMemberHandling unmappedMemberHandling) { UnmappedMemberHandling = unmappedMemberHandling; }
		public JsonUnmappedMemberHandling UnmappedMemberHandling { get; }
	}

	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface | AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
	public sealed class JsonObjectCreationHandlingAttribute : JsonAttribute
	{
		public JsonObjectCreationHandlingAttribute(JsonObjectCreationHandling handling) { Handling = handling; }
		public JsonObjectCreationHandling Handling { get; }
	}

	/// <summary>Deviation from .NET: the name is not used; the members of an enum have their own names in JSON.</summary>
	[AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
	public sealed class JsonStringEnumMemberNameAttribute : Attribute
	{
		public JsonStringEnumMemberNameAttribute(string name) { Name = name; }
		public string Name { get; }
	}

	/// <summary>Deviation from .NET: polymorphism is not supported; a value is written with the properties of the type it is declared as.</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, AllowMultiple = true, Inherited = false)]
	public class JsonDerivedTypeAttribute : JsonAttribute
	{
		public JsonDerivedTypeAttribute(Type derivedType) { DerivedType = derivedType; }
		public JsonDerivedTypeAttribute(Type derivedType, string typeDiscriminator) { DerivedType = derivedType; TypeDiscriminator = typeDiscriminator; }
		public JsonDerivedTypeAttribute(Type derivedType, int typeDiscriminator) { DerivedType = derivedType; TypeDiscriminator = typeDiscriminator; }

		public Type DerivedType { get; }
		public object? TypeDiscriminator { get; }
	}

	/// <summary>Deviation from .NET: see <see cref="JsonDerivedTypeAttribute"/>.</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, AllowMultiple = false, Inherited = false)]
	public sealed class JsonPolymorphicAttribute : JsonAttribute
	{
		public string? TypeDiscriminatorPropertyName { get; set; }
		public JsonUnknownDerivedTypeHandling UnknownDerivedTypeHandling { get; set; }
		public bool IgnoreUnrecognizedTypeDiscriminators { get; set; }
	}

	/// <summary>Called before an object is written.</summary>
	public interface IJsonOnSerializing
	{
		void OnSerializing();
	}

	/// <summary>Called after an object was written.</summary>
	public interface IJsonOnSerialized
	{
		void OnSerialized();
	}

	/// <summary>Called when an object was made and before its properties are read.</summary>
	public interface IJsonOnDeserializing
	{
		void OnDeserializing();
	}

	/// <summary>Called after the properties of an object were read.</summary>
	public interface IJsonOnDeserialized
	{
		void OnDeserialized();
	}

	/// <summary>
	/// How objects that are referenced several times are written.
	/// Deviation from .NET: not supported; setting <see cref="JsonSerializerOptions.ReferenceHandler"/> throws
	/// NotSupportedException. An object graph with a cycle ends in a JsonException at the depth limit.
	/// </summary>
	public abstract class ReferenceHandler
	{
		private static readonly ReferenceHandler s_preserve = new Known();
		private static readonly ReferenceHandler s_ignoreCycles = new Known();

		public static ReferenceHandler Preserve => s_preserve;
		public static ReferenceHandler IgnoreCycles => s_ignoreCycles;

		private sealed class Known : ReferenceHandler
		{
		}
	}
}
