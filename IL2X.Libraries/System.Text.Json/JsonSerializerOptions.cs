using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace System.Text.Json
{
	/// <summary>
	/// How <see cref="JsonSerializer"/> reads and writes: names, formatting, converters, and where the
	/// metadata of types comes from.
	///
	/// Deviations from .NET:
	/// - There is no serialization by reflection. The metadata of a type comes from the resolvers in
	///   <see cref="TypeInfoResolverChain"/> (the contexts the JSON source generator writes), like in a .NET
	///   Native AOT application. Without a resolver that knows a type, the serializer still handles the types
	///   that need no description (numbers, bool, string, char, DateTime, DateTimeOffset, TimeSpan, Guid, Uri,
	///   Version, byte[], JsonElement, JsonDocument, object, the nullable forms of the value types among
	///   them, string[], List&lt;string&gt;, object[], List&lt;object&gt; and Dictionary&lt;string, string / object&gt;),
	///   and types for which <see cref="Converters"/> holds a converter. For every other type GetTypeInfo
	///   throws NotSupportedException. (.NET with a context refuses also the simple types the context does
	///   not list; IL2X does not.)
	/// - Not supported: reference handling (setting ReferenceHandler throws NotSupportedException),
	///   polymorphism ([JsonDerivedType]), extension data, populating existing collections
	///   (PreferredObjectCreationHandling is kept only) and nullability checks (RespectNullableAnnotations and
	///   RespectRequiredConstructorParameters are kept only).
	/// - Streams are read to their end before they are parsed; DefaultBufferSize is kept only.
	/// </summary>
	public sealed class JsonSerializerOptions
	{
		private const int DefaultDepth = 64;

		private static JsonSerializerOptions? s_default;
		private static JsonSerializerOptions? s_web;

		private readonly Dictionary<Type, JsonTypeInfo?> _cache = new Dictionary<Type, JsonTypeInfo?>();
		private readonly ConverterList _converters;
		private readonly ResolverList _resolvers;
		private bool _readOnly;

		private JsonNamingPolicy? _propertyNamingPolicy;
		private JsonNamingPolicy? _dictionaryKeyPolicy;
		private JavaScriptEncoder? _encoder;
		private bool _propertyNameCaseInsensitive;
		private bool _writeIndented;
		private bool _includeFields;
		private bool _ignoreReadOnlyProperties;
		private bool _ignoreReadOnlyFields;
		private bool _allowTrailingCommas;
		private bool _allowOutOfOrderMetadataProperties;
		private bool _allowDuplicateProperties = true;
		private bool _respectNullableAnnotations;
		private bool _respectRequiredConstructorParameters;
		private JsonIgnoreCondition _defaultIgnoreCondition;
		private JsonNumberHandling _numberHandling;
		private JsonCommentHandling _readCommentHandling;
		private JsonUnmappedMemberHandling _unmappedMemberHandling;
		private JsonUnknownTypeHandling _unknownTypeHandling;
		private JsonObjectCreationHandling _preferredObjectCreationHandling;
		private int _maxDepth;
		private int _defaultBufferSize = 16384;
		private char _indentCharacter = ' ';
		private int _indentSize = 2;
		private string? _newLine;

		public JsonSerializerOptions()
		{
			_converters = new ConverterList(this);
			_resolvers = new ResolverList(this);
		}

		public JsonSerializerOptions(JsonSerializerDefaults defaults) : this()
		{
			if (defaults == JsonSerializerDefaults.Web)
			{
				_propertyNameCaseInsensitive = true;
				_propertyNamingPolicy = JsonNamingPolicy.CamelCase;
				_numberHandling = JsonNumberHandling.AllowReadingFromString;
			}
			else if (defaults != JsonSerializerDefaults.General)
			{
				throw new ArgumentOutOfRangeException("defaults");
			}
		}

		/// <summary>Copies the settings, the converters and the resolvers of other options; what those have looked up is not copied.</summary>
		public JsonSerializerOptions(JsonSerializerOptions options) : this()
		{
			if (options == null) throw new ArgumentNullException("options");

			_propertyNamingPolicy = options._propertyNamingPolicy;
			_dictionaryKeyPolicy = options._dictionaryKeyPolicy;
			_encoder = options._encoder;
			_propertyNameCaseInsensitive = options._propertyNameCaseInsensitive;
			_writeIndented = options._writeIndented;
			_includeFields = options._includeFields;
			_ignoreReadOnlyProperties = options._ignoreReadOnlyProperties;
			_ignoreReadOnlyFields = options._ignoreReadOnlyFields;
			_allowTrailingCommas = options._allowTrailingCommas;
			_allowOutOfOrderMetadataProperties = options._allowOutOfOrderMetadataProperties;
			_allowDuplicateProperties = options._allowDuplicateProperties;
			_respectNullableAnnotations = options._respectNullableAnnotations;
			_respectRequiredConstructorParameters = options._respectRequiredConstructorParameters;
			_defaultIgnoreCondition = options._defaultIgnoreCondition;
			_numberHandling = options._numberHandling;
			_readCommentHandling = options._readCommentHandling;
			_unmappedMemberHandling = options._unmappedMemberHandling;
			_unknownTypeHandling = options._unknownTypeHandling;
			_preferredObjectCreationHandling = options._preferredObjectCreationHandling;
			_maxDepth = options._maxDepth;
			_defaultBufferSize = options._defaultBufferSize;
			_indentCharacter = options._indentCharacter;
			_indentSize = options._indentSize;
			_newLine = options._newLine;

			foreach (JsonConverter converter in options._converters) _converters.AddUnchecked(converter);
			foreach (IJsonTypeInfoResolver resolver in options._resolvers) _resolvers.AddUnchecked(resolver);
		}

		/// <summary>Options with the default settings, that cannot be changed.</summary>
		public static JsonSerializerOptions Default
		{
			get
			{
				if (s_default == null)
				{
					var options = new JsonSerializerOptions();
					options._readOnly = true;
					s_default = options;
				}
				return s_default;
			}
		}

		/// <summary>Options with the settings web APIs use (<see cref="JsonSerializerDefaults.Web"/>), that cannot be changed.</summary>
		public static JsonSerializerOptions Web
		{
			get
			{
				if (s_web == null)
				{
					var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
					options._readOnly = true;
					s_web = options;
				}
				return s_web;
			}
		}

		// ---- settings ----

		internal void VerifyMutable()
		{
			if (_readOnly) throw new InvalidOperationException("This JsonSerializerOptions instance is read-only or has already been used in serialization or deserialization.");
		}

		/// <summary>Whether the options were used, after which they cannot be changed.</summary>
		public bool IsReadOnly => _readOnly;

		public void MakeReadOnly() => _readOnly = true;

		public void MakeReadOnly(bool populateMissingResolver) => _readOnly = true;

		/// <summary>How the names of properties are turned into names in JSON; null leaves them as they are.</summary>
		public JsonNamingPolicy? PropertyNamingPolicy
		{
			get => _propertyNamingPolicy;
			set { VerifyMutable(); _propertyNamingPolicy = value; }
		}

		/// <summary>How the keys of dictionaries that are strings are written.</summary>
		public JsonNamingPolicy? DictionaryKeyPolicy
		{
			get => _dictionaryKeyPolicy;
			set { VerifyMutable(); _dictionaryKeyPolicy = value; }
		}

		/// <summary>Which characters are escaped; null stands for <see cref="JavaScriptEncoder.Default"/>.</summary>
		public JavaScriptEncoder? Encoder
		{
			get => _encoder;
			set { VerifyMutable(); _encoder = value; }
		}

		/// <summary>Names of properties are found without regard to case when objects are read.</summary>
		public bool PropertyNameCaseInsensitive
		{
			get => _propertyNameCaseInsensitive;
			set { VerifyMutable(); _propertyNameCaseInsensitive = value; }
		}

		public bool WriteIndented
		{
			get => _writeIndented;
			set { VerifyMutable(); _writeIndented = value; }
		}

		public char IndentCharacter
		{
			get => _indentCharacter;
			set
			{
				if (value != ' ' && value != '\t') throw new ArgumentOutOfRangeException("value", "Supported indentation characters are space and horizontal tab.");
				VerifyMutable();
				_indentCharacter = value;
			}
		}

		public int IndentSize
		{
			get => _indentSize;
			set
			{
				if (value < 0 || value > 127) throw new ArgumentOutOfRangeException("value", "Indentation size must be between 0 and 127.");
				VerifyMutable();
				_indentSize = value;
			}
		}

		/// <summary>The end of a line of indented text; Environment.NewLine by default, which is "\n" in IL2X on every platform.</summary>
		public string NewLine
		{
			get => _newLine ?? Environment.NewLine;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				if (value != "\n" && value != "\r\n") throw new ArgumentOutOfRangeException("value", "New line can be only \"\\n\" or \"\\r\\n\".");
				VerifyMutable();
				_newLine = value;
			}
		}

		/// <summary>Public fields are written and read like properties.</summary>
		public bool IncludeFields
		{
			get => _includeFields;
			set { VerifyMutable(); _includeFields = value; }
		}

		public bool IgnoreReadOnlyProperties
		{
			get => _ignoreReadOnlyProperties;
			set { VerifyMutable(); _ignoreReadOnlyProperties = value; }
		}

		public bool IgnoreReadOnlyFields
		{
			get => _ignoreReadOnlyFields;
			set { VerifyMutable(); _ignoreReadOnlyFields = value; }
		}

		public bool AllowTrailingCommas
		{
			get => _allowTrailingCommas;
			set { VerifyMutable(); _allowTrailingCommas = value; }
		}

		public bool AllowOutOfOrderMetadataProperties
		{
			get => _allowOutOfOrderMetadataProperties;
			set { VerifyMutable(); _allowOutOfOrderMetadataProperties = value; }
		}

		/// <summary>Deviation from .NET: kept only; of a property that occurs several times the last value stays.</summary>
		public bool AllowDuplicateProperties
		{
			get => _allowDuplicateProperties;
			set { VerifyMutable(); _allowDuplicateProperties = value; }
		}

		public bool RespectNullableAnnotations
		{
			get => _respectNullableAnnotations;
			set { VerifyMutable(); _respectNullableAnnotations = value; }
		}

		public bool RespectRequiredConstructorParameters
		{
			get => _respectRequiredConstructorParameters;
			set { VerifyMutable(); _respectRequiredConstructorParameters = value; }
		}

		/// <summary>When properties are left out: never, when they are null, or when they have the default value of their type.</summary>
		public JsonIgnoreCondition DefaultIgnoreCondition
		{
			get => _defaultIgnoreCondition;
			set
			{
				if (value == JsonIgnoreCondition.Always) throw new ArgumentException("The value cannot be 'JsonIgnoreCondition.Always'.", "value");
				VerifyMutable();
				_defaultIgnoreCondition = value;
			}
		}

		public JsonNumberHandling NumberHandling
		{
			get => _numberHandling;
			set { VerifyMutable(); _numberHandling = value; }
		}

		/// <summary>Whether comments in JSON text that is read are an error or are read over.</summary>
		public JsonCommentHandling ReadCommentHandling
		{
			get => _readCommentHandling;
			set
			{
				if (value != JsonCommentHandling.Disallow && value != JsonCommentHandling.Skip) throw new ArgumentOutOfRangeException("value", "The JsonCommentHandling enum must be set to a valid value.");
				VerifyMutable();
				_readCommentHandling = value;
			}
		}

		public JsonUnmappedMemberHandling UnmappedMemberHandling
		{
			get => _unmappedMemberHandling;
			set { VerifyMutable(); _unmappedMemberHandling = value; }
		}

		/// <summary>Deviation from .NET: there is no JsonNode; a value read as object is always a JsonElement.</summary>
		public JsonUnknownTypeHandling UnknownTypeHandling
		{
			get => _unknownTypeHandling;
			set { VerifyMutable(); _unknownTypeHandling = value; }
		}

		public JsonObjectCreationHandling PreferredObjectCreationHandling
		{
			get => _preferredObjectCreationHandling;
			set { VerifyMutable(); _preferredObjectCreationHandling = value; }
		}

		/// <summary>The deepest nesting that is read and written; 0 stands for 64.</summary>
		public int MaxDepth
		{
			get => _maxDepth;
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException("value", "Max depth must be positive.");
				VerifyMutable();
				_maxDepth = value;
			}
		}

		internal int EffectiveMaxDepth => _maxDepth == 0 ? DefaultDepth : _maxDepth;

		public int DefaultBufferSize
		{
			get => _defaultBufferSize;
			set
			{
				if (value < 1) throw new ArgumentException("Buffer size must be at least 1.", "value");
				VerifyMutable();
				_defaultBufferSize = value;
			}
		}

		/// <summary>Deviation from .NET: reference handling is not supported; setting a handler throws NotSupportedException.</summary>
		public ReferenceHandler? ReferenceHandler
		{
			get => null;
			set
			{
				if (value != null) throw new NotSupportedException("Reference handling (ReferenceHandler.Preserve and IgnoreCycles) is not supported by IL2X.");
			}
		}

		/// <summary>Converters of the program; they come before the ones of the metadata of a type.</summary>
		public IList<JsonConverter> Converters => _converters;

		/// <summary>Where the metadata of types comes from; the resolvers are asked in their order.</summary>
		public IList<IJsonTypeInfoResolver> TypeInfoResolverChain => _resolvers;

		/// <summary>The resolver, or the combination of the resolvers of the chain.</summary>
		public IJsonTypeInfoResolver? TypeInfoResolver
		{
			get
			{
				if (_resolvers.Count == 0) return null;
				if (_resolvers.Count == 1) return _resolvers[0];

				var resolvers = new IJsonTypeInfoResolver[_resolvers.Count];
				_resolvers.CopyTo(resolvers, 0);
				return new JsonTypeInfoResolver.CombinedResolver(resolvers);
			}
			set
			{
				VerifyMutable();
				_resolvers.Clear();
				if (value is JsonTypeInfoResolver.CombinedResolver combined)
				{
					foreach (IJsonTypeInfoResolver resolver in combined.Resolvers) _resolvers.Add(resolver);
				}
				else if (value != null)
				{
					_resolvers.Add(value);
				}
			}
		}

		internal JsonWriterOptions WriterOptions
		{
			get
			{
				var options = new JsonWriterOptions();
				options.Encoder = _encoder;
				options.Indented = _writeIndented;
				options.IndentCharacter = _indentCharacter;
				options.IndentSize = _indentSize;
				options.SkipValidation = true;
				if (_newLine != null) options.NewLine = _newLine;
				return options;
			}
		}

		internal JsonReaderOptions ReaderOptions
		{
			get
			{
				var options = new JsonReaderOptions();
				options.AllowTrailingCommas = _allowTrailingCommas;
				options.CommentHandling = _readCommentHandling;
				options.MaxDepth = EffectiveMaxDepth;
				return options;
			}
		}

		// ---- metadata ----

		internal static string NoMetadataMessage(Type type)
		{
			return "JsonTypeInfo metadata for type '" + type.ToString() + "' was not provided by a TypeInfoResolver. IL2X has no reflection-based serialization: "
				+ "add [JsonSerializable(typeof(" + type.Name + "))] to a JsonSerializerContext and use that context, or set 'JsonSerializerOptions.TypeInfoResolver'.";
		}

		/// <summary>
		/// How the values of a type are read and written with these options. The first call for a type asks the
		/// resolvers; the answer is kept. NotSupportedException when nothing knows the type (see the class).
		/// </summary>
		public JsonTypeInfo GetTypeInfo(Type type)
		{
			if (!TryGetTypeInfo(type, out JsonTypeInfo? info)) throw new NotSupportedException(NoMetadataMessage(type));
			return info;
		}

		public bool TryGetTypeInfo(Type type, [NotNullWhen(true)] out JsonTypeInfo? typeInfo)
		{
			if (type == null) throw new ArgumentNullException("type");
			_readOnly = true;

			lock (_cache)
			{
				if (_cache.TryGetValue(type, out typeInfo)) return typeInfo != null;
			}

			JsonTypeInfo? resolved = Resolve(type);
			lock (_cache)
			{
				// another thread may have been faster: one JsonTypeInfo for each type
				if (!_cache.TryGetValue(type, out typeInfo))
				{
					_cache[type] = resolved;
					typeInfo = resolved;
				}
			}
			return typeInfo != null;
		}

		private JsonTypeInfo? Resolve(Type type)
		{
			for (int i = 0; i != _resolvers.Count; ++i)
			{
				JsonTypeInfo? info = _resolvers[i].GetTypeInfo(type, this);
				if (info != null)
				{
					if (info.Type != type) throw new InvalidOperationException("The IJsonTypeInfoResolver returned a JsonTypeInfo of type '" + info.Type.ToString() + "' for type '" + type.ToString() + "'.");
					return info;
				}
			}

			// a converter of the program for a type no resolver describes
			for (int i = 0; i != _converters.Count; ++i)
			{
				JsonConverter converter = _converters[i];
				if (!converter.CanConvert(type)) continue;

				if (converter is JsonConverterFactory factory)
				{
					converter = factory.CreateConverter(type, this) ?? throw new InvalidOperationException("The converter '" + factory.GetType().ToString() + "' cannot return null or a JsonConverterFactory instance.");
				}
				return new UntypedTypeInfo(type, this, converter);
			}

			return CreateBuiltInTypeInfo(type, this);
		}

		/// <summary>The converter that reads and writes a type with these options.</summary>
		public JsonConverter GetConverter(Type typeToConvert) => GetTypeInfo(typeToConvert).Converter;

		/// <summary>The metadata of a type whose values are only known in boxes: all the serializer needs is the converter.</summary>
		private sealed class UntypedTypeInfo : JsonTypeInfo
		{
			private readonly JsonConverter _converter;

			internal UntypedTypeInfo(Type type, JsonSerializerOptions options, JsonConverter converter) : base(type, options, JsonTypeInfoKind.None)
			{
				_converter = converter;
			}

			internal override JsonConverter ConverterCore => _converter;
			internal override Func<object>? UntypedCreator { get; set; }
			internal override JsonPropertyInfo[]? InitialProperties() => null;
		}

		private static JsonTypeInfo<T> Value<T>(JsonSerializerOptions options, JsonConverter<T> converter) => JsonMetadataServices.CreateValueInfo<T>(options, converter);

		private static JsonTypeInfo<T?> Nullable<T>(JsonSerializerOptions options) where T : struct
		{
			return JsonMetadataServices.CreateValueInfo<T?>(options, JsonMetadataServices.GetNullableConverter<T>(options));
		}

		/// <summary>The metadata of the types that need no description: see the class.</summary>
		internal static JsonTypeInfo? CreateBuiltInTypeInfo(Type type, JsonSerializerOptions options)
		{
			if (type == typeof(string)) return Value(options, JsonMetadataServices.StringConverter);
			if (type == typeof(int)) return Value(options, JsonMetadataServices.Int32Converter);
			if (type == typeof(bool)) return Value(options, JsonMetadataServices.BooleanConverter);
			if (type == typeof(long)) return Value(options, JsonMetadataServices.Int64Converter);
			if (type == typeof(double)) return Value(options, JsonMetadataServices.DoubleConverter);
			if (type == typeof(object)) return Value(options, JsonMetadataServices.ObjectConverter);
			if (type == typeof(JsonElement)) return Value(options, JsonMetadataServices.JsonElementConverter);
			if (type == typeof(DateTime)) return Value(options, JsonMetadataServices.DateTimeConverter);
			if (type == typeof(DateTimeOffset)) return Value(options, JsonMetadataServices.DateTimeOffsetConverter);
			if (type == typeof(Guid)) return Value(options, JsonMetadataServices.GuidConverter);
			if (type == typeof(float)) return Value(options, JsonMetadataServices.SingleConverter);
			if (type == typeof(byte)) return Value(options, JsonMetadataServices.ByteConverter);
			if (type == typeof(sbyte)) return Value(options, JsonMetadataServices.SByteConverter);
			if (type == typeof(short)) return Value(options, JsonMetadataServices.Int16Converter);
			if (type == typeof(ushort)) return Value(options, JsonMetadataServices.UInt16Converter);
			if (type == typeof(uint)) return Value(options, JsonMetadataServices.UInt32Converter);
			if (type == typeof(ulong)) return Value(options, JsonMetadataServices.UInt64Converter);
			if (type == typeof(char)) return Value(options, JsonMetadataServices.CharConverter);
			if (type == typeof(TimeSpan)) return Value(options, JsonMetadataServices.TimeSpanConverter);
			if (type == typeof(Uri)) return Value(options, JsonMetadataServices.UriConverter);
			if (type == typeof(Version)) return Value(options, JsonMetadataServices.VersionConverter);
			if (type == typeof(byte[])) return Value(options, JsonMetadataServices.ByteArrayConverter);
			if (type == typeof(JsonDocument)) return Value(options, JsonMetadataServices.JsonDocumentConverter);

			if (type == typeof(int?)) return Nullable<int>(options);
			if (type == typeof(bool?)) return Nullable<bool>(options);
			if (type == typeof(long?)) return Nullable<long>(options);
			if (type == typeof(double?)) return Nullable<double>(options);
			if (type == typeof(float?)) return Nullable<float>(options);
			if (type == typeof(byte?)) return Nullable<byte>(options);
			if (type == typeof(sbyte?)) return Nullable<sbyte>(options);
			if (type == typeof(short?)) return Nullable<short>(options);
			if (type == typeof(ushort?)) return Nullable<ushort>(options);
			if (type == typeof(uint?)) return Nullable<uint>(options);
			if (type == typeof(ulong?)) return Nullable<ulong>(options);
			if (type == typeof(char?)) return Nullable<char>(options);
			if (type == typeof(DateTime?)) return Nullable<DateTime>(options);
			if (type == typeof(DateTimeOffset?)) return Nullable<DateTimeOffset>(options);
			if (type == typeof(TimeSpan?)) return Nullable<TimeSpan>(options);
			if (type == typeof(Guid?)) return Nullable<Guid>(options);
			if (type == typeof(JsonElement?)) return Nullable<JsonElement>(options);

			if (type == typeof(string[])) return JsonMetadataServices.CreateArrayInfo<string>(options, new JsonCollectionInfoValues<string[]>());
			if (type == typeof(object[])) return JsonMetadataServices.CreateArrayInfo<object>(options, new JsonCollectionInfoValues<object[]>());
			if (type == typeof(List<string>)) return JsonMetadataServices.CreateListInfo<List<string>, string>(options, new JsonCollectionInfoValues<List<string>>());
			if (type == typeof(List<object>)) return JsonMetadataServices.CreateListInfo<List<object>, object>(options, new JsonCollectionInfoValues<List<object>>());
			if (type == typeof(Dictionary<string, string>))
			{
				return JsonMetadataServices.CreateDictionaryInfo<Dictionary<string, string>, string, string>(options, new JsonCollectionInfoValues<Dictionary<string, string>>());
			}
			if (type == typeof(Dictionary<string, object>))
			{
				return JsonMetadataServices.CreateDictionaryInfo<Dictionary<string, object>, string, object>(options, new JsonCollectionInfoValues<Dictionary<string, object>>());
			}
			return null;
		}

		// ---- the lists, which cannot be changed once the options were used ----

		private sealed class ConverterList : Collection<JsonConverter>
		{
			private readonly JsonSerializerOptions _options;

			internal ConverterList(JsonSerializerOptions options)
			{
				_options = options;
			}

			internal void AddUnchecked(JsonConverter converter) => base.InsertItem(Count, converter);

			protected override void InsertItem(int index, JsonConverter item)
			{
				if (item == null) throw new ArgumentNullException("item");
				_options.VerifyMutable();
				base.InsertItem(index, item);
			}

			protected override void SetItem(int index, JsonConverter item)
			{
				if (item == null) throw new ArgumentNullException("item");
				_options.VerifyMutable();
				base.SetItem(index, item);
			}

			protected override void RemoveItem(int index)
			{
				_options.VerifyMutable();
				base.RemoveItem(index);
			}

			protected override void ClearItems()
			{
				_options.VerifyMutable();
				base.ClearItems();
			}
		}

		private sealed class ResolverList : Collection<IJsonTypeInfoResolver>
		{
			private readonly JsonSerializerOptions _options;

			internal ResolverList(JsonSerializerOptions options)
			{
				_options = options;
			}

			internal void AddUnchecked(IJsonTypeInfoResolver resolver) => base.InsertItem(Count, resolver);

			protected override void InsertItem(int index, IJsonTypeInfoResolver item)
			{
				if (item == null) throw new ArgumentNullException("item");
				_options.VerifyMutable();
				base.InsertItem(index, item);
			}

			protected override void SetItem(int index, IJsonTypeInfoResolver item)
			{
				if (item == null) throw new ArgumentNullException("item");
				_options.VerifyMutable();
				base.SetItem(index, item);
			}

			protected override void RemoveItem(int index)
			{
				_options.VerifyMutable();
				base.RemoveItem(index);
			}

			protected override void ClearItems()
			{
				_options.VerifyMutable();
				base.ClearItems();
			}
		}
	}
}
