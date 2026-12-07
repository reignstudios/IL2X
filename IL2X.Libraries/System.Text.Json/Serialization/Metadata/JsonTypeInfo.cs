using System.Collections.Generic;
using System.Reflection;
using System.Text.Json.Serialization.Converters;

// The metadata the serializer works with: for every type a JsonTypeInfo that says how its values are read
// and written.
//
// Deviation from .NET: the serializer never looks at types with reflection (IL2X keeps no metadata about
// properties and constructors). Metadata comes from where it comes from in .NET Native AOT: from the code
// the JSON source generator writes into a JsonSerializerContext, which calls JsonMetadataServices below
// with delegates that get and set the properties, or from a program's own IJsonTypeInfoResolver.
// The serialization handlers the generator also writes ("fast path") are kept but not called: values are
// always written through the metadata, which gives the same text.

namespace System.Text.Json.Serialization.Metadata
{
	public enum JsonTypeInfoKind
	{
		/// <summary>A value with a converter.</summary>
		None = 0,
		/// <summary>An object with properties.</summary>
		Object = 1,
		/// <summary>A collection that is a JSON array.</summary>
		Enumerable = 2,
		/// <summary>A dictionary that is a JSON object.</summary>
		Dictionary = 3
	}

	/// <summary>Finds the metadata of types.</summary>
	public interface IJsonTypeInfoResolver
	{
		/// <summary>The metadata of a type for the given options, or null when the resolver does not know the type.</summary>
		JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options);
	}

	public static class JsonTypeInfoResolver
	{
		/// <summary>A resolver that asks the given ones in their order.</summary>
		public static IJsonTypeInfoResolver Combine(params IJsonTypeInfoResolver?[] resolvers)
		{
			if (resolvers == null) throw new ArgumentNullException("resolvers");

			var list = new List<IJsonTypeInfoResolver>();
			foreach (IJsonTypeInfoResolver? resolver in resolvers)
			{
				if (resolver is CombinedResolver combined) list.AddRange(combined.Resolvers);
				else if (resolver != null) list.Add(resolver);
			}
			return new CombinedResolver(list.ToArray());
		}

		/// <summary>A resolver that hands the metadata the given one finds to a function that may change it.</summary>
		public static IJsonTypeInfoResolver WithAddedModifier(this IJsonTypeInfoResolver resolver, Action<JsonTypeInfo> modifier)
		{
			if (resolver == null) throw new ArgumentNullException("resolver");
			if (modifier == null) throw new ArgumentNullException("modifier");
			return new ModifyingResolver(resolver, modifier);
		}

		internal sealed class CombinedResolver : IJsonTypeInfoResolver
		{
			internal readonly IJsonTypeInfoResolver[] Resolvers;

			internal CombinedResolver(IJsonTypeInfoResolver[] resolvers)
			{
				Resolvers = resolvers;
			}

			public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options)
			{
				foreach (IJsonTypeInfoResolver resolver in Resolvers)
				{
					JsonTypeInfo? info = resolver.GetTypeInfo(type, options);
					if (info != null) return info;
				}
				return null;
			}
		}

		private sealed class ModifyingResolver : IJsonTypeInfoResolver
		{
			private readonly IJsonTypeInfoResolver _resolver;
			private readonly Action<JsonTypeInfo> _modifier;

			internal ModifyingResolver(IJsonTypeInfoResolver resolver, Action<JsonTypeInfo> modifier)
			{
				_resolver = resolver;
				_modifier = modifier;
			}

			public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options)
			{
				JsonTypeInfo? info = _resolver.GetTypeInfo(type, options);
				if (info != null) _modifier(info);
				return info;
			}
		}
	}

	/// <summary>
	/// The resolver .NET uses to look at types with reflection.
	/// Deviation from .NET: there is no reflection to look at properties with; this resolver knows the types
	/// that need none (numbers, strings, dates and the like, see JsonSerializerOptions.GetTypeInfo) and
	/// nothing else.
	/// </summary>
	public class DefaultJsonTypeInfoResolver : IJsonTypeInfoResolver
	{
		private List<Action<JsonTypeInfo>>? _modifiers;

		/// <summary>Functions that may change the metadata this resolver finds.</summary>
		public IList<Action<JsonTypeInfo>> Modifiers => _modifiers ??= new List<Action<JsonTypeInfo>>();

		public virtual JsonTypeInfo GetTypeInfo(Type type, JsonSerializerOptions options)
		{
			if (type == null) throw new ArgumentNullException("type");
			if (options == null) throw new ArgumentNullException("options");

			JsonTypeInfo? info = JsonSerializerOptions.CreateBuiltInTypeInfo(type, options);
			if (info == null) throw new NotSupportedException(JsonSerializerOptions.NoMetadataMessage(type));

			if (_modifiers != null)
			{
				foreach (Action<JsonTypeInfo> modifier in _modifiers) modifier(info);
			}
			return info;
		}

		JsonTypeInfo? IJsonTypeInfoResolver.GetTypeInfo(Type type, JsonSerializerOptions options)
		{
			if (JsonSerializerOptions.CreateBuiltInTypeInfo(type, options) == null) return null;
			return GetTypeInfo(type, options);
		}
	}

	/// <summary>How the values of a type are read and written with given options.</summary>
	public abstract class JsonTypeInfo
	{
		private List<JsonPropertyInfo>? _properties;
		private bool _readOnly;

		internal JsonTypeInfo(Type type, JsonSerializerOptions options, JsonTypeInfoKind kind)
		{
			Type = type;
			Options = options;
			Kind = kind;
		}

		public Type Type { get; }
		public JsonSerializerOptions Options { get; }
		public JsonTypeInfoKind Kind { get; }

		/// <summary>The converter that reads and writes the values.</summary>
		public JsonConverter Converter => ConverterCore;

		internal abstract JsonConverter ConverterCore { get; }

		/// <summary>The type of the elements of a collection or of the values of a dictionary.</summary>
		public Type? ElementType { get; internal set; }

		/// <summary>The type of the keys of a dictionary.</summary>
		public Type? KeyType { get; internal set; }

		/// <summary>The resolver that made this metadata.</summary>
		public IJsonTypeInfoResolver? OriginatingResolver { get; set; }

		public JsonNumberHandling? NumberHandling { get; set; }
		public JsonUnmappedMemberHandling? UnmappedMemberHandling { get; set; }
		public JsonObjectCreationHandling? PreferredPropertyObjectCreationHandling { get; set; }

		public Action<object>? OnSerializing { get; set; }
		public Action<object>? OnSerialized { get; set; }
		public Action<object>? OnDeserializing { get; set; }
		public Action<object>? OnDeserialized { get; set; }

		/// <summary>Makes an object of the type when one is read, in a box for value types.</summary>
		public Func<object>? CreateObject
		{
			get => UntypedCreator;
			set => UntypedCreator = value;
		}

		internal abstract Func<object>? UntypedCreator { get; set; }

		/// <summary>The properties of an object, in the order they are written. Empty for other kinds.</summary>
		public IList<JsonPropertyInfo> Properties
		{
			get
			{
				if (_properties == null)
				{
					_properties = new List<JsonPropertyInfo>();
					JsonPropertyInfo[]? initial = InitialProperties();
					if (initial != null)
					{
						foreach (JsonPropertyInfo property in initial)
						{
							if (property != null && !property.Dropped) _properties.Add(property);
						}
					}
				}
				return _properties;
			}
		}

		internal abstract JsonPropertyInfo[]? InitialProperties();

		public bool IsReadOnly => _readOnly;

		public void MakeReadOnly() => _readOnly = true;

		/// <summary>The converter of a type with given options.</summary>
		internal static JsonConverter<T> ConverterOf<T>(JsonSerializerOptions options)
		{
			JsonTypeInfo info = options.GetTypeInfo(typeof(T));
			if (info is JsonTypeInfo<T> typed) return typed.EffectiveConverter;
			return new CastingConverter<T>(info.Converter);
		}
	}

	/// <summary>How the values of <typeparamref name="T"/> are read and written.</summary>
	public sealed class JsonTypeInfo<T> : JsonTypeInfo
	{
		private Func<T>? _creator;
		private Func<object>? _untypedCreator;

		internal JsonTypeInfo(JsonSerializerOptions options, JsonTypeInfoKind kind) : base(typeof(T), options, kind)
		{
			EffectiveConverter = null!;
		}

		internal JsonConverter<T> EffectiveConverter;
		internal Func<JsonSerializerContext, JsonPropertyInfo[]>? PropertyInitializer;
		internal Func<object[], T>? ParameterizedCreator;
		internal Func<JsonParameterInfoValues[]?>? ParameterInitializer;

		internal override JsonConverter ConverterCore => EffectiveConverter;

		/// <summary>
		/// What the source generator wrote to serialize a value directly.
		/// Deviation from .NET: kept but not called, see the top of this file.
		/// </summary>
		public Action<Utf8JsonWriter, T>? SerializeHandler { get; internal set; }

		/// <summary>Makes an object of the type when one is read.</summary>
		public new Func<T>? CreateObject
		{
			get => _creator;
			set
			{
				_creator = value;
				_untypedCreator = null;
			}
		}

		internal override Func<object>? UntypedCreator
		{
			get
			{
				if (_untypedCreator == null && _creator != null)
				{
					Func<T> creator = _creator;
					_untypedCreator = () => creator()!;
				}
				return _untypedCreator;
			}
			set
			{
				_untypedCreator = value;
				if (value == null) _creator = null;
				else _creator = () => (T)value();
			}
		}

		internal override JsonPropertyInfo[]? InitialProperties()
		{
			return PropertyInitializer != null ? PropertyInitializer((OriginatingResolver as JsonSerializerContext)!) : null;
		}
	}

	/// <summary>A property (or a field) of an object: its name in JSON and how its value is got, set and converted.</summary>
	public abstract class JsonPropertyInfo
	{
		private string _name = string.Empty;

		internal JsonPropertyInfo(Type declaringType, Type propertyType, JsonSerializerOptions options)
		{
			DeclaringType = declaringType;
			PropertyType = propertyType;
			Options = options;
		}

		public Type DeclaringType { get; }
		public Type PropertyType { get; }
		public JsonSerializerOptions Options { get; }

		/// <summary>The name of the property in JSON.</summary>
		public string Name
		{
			get => _name;
			set => _name = value ?? throw new ArgumentNullException("value");
		}

		/// <summary>The converter of the value, when it is not the one of the type of the property.</summary>
		public JsonConverter? CustomConverter { get; set; }

		public JsonNumberHandling? NumberHandling { get; set; }

		/// <summary>Where the property is written: lower numbers first.</summary>
		public int Order { get; set; }

		/// <summary>The property has to be in the JSON text that is read (JsonException when it is not).</summary>
		public bool IsRequired { get; set; }

		/// <summary>Deviation from .NET: extension data is not collected; the flag is kept only.</summary>
		public bool IsExtensionData { get; set; }

		/// <summary>Deviation from .NET: nullability annotations are not enforced; the flags are kept only.</summary>
		public bool IsGetNullable { get; set; } = true;
		public bool IsSetNullable { get; set; } = true;

		public JsonObjectCreationHandling? ObjectCreationHandling { get; set; }

		/// <summary>Always null: IL2X does not describe properties, see System.Reflection.MemberInfo.</summary>
		public ICustomAttributeProvider? AttributeProvider { get; set; }

		/// <summary>Gets the value from an object; null when the property is not written.</summary>
		public Func<object, object?>? Get
		{
			get => UntypedGetter;
			set => UntypedGetter = value;
		}

		/// <summary>Sets the value of an object; null when the property is not read.</summary>
		public Action<object, object?>? Set
		{
			get => UntypedSetter;
			set => UntypedSetter = value;
		}

		/// <summary>Asked with the object and the value before the property is written.</summary>
		public Func<object, object?, bool>? ShouldSerialize { get; set; }

		internal abstract Func<object, object?>? UntypedGetter { get; set; }
		internal abstract Action<object, object?>? UntypedSetter { get; set; }

		// ---- what the converter of the object uses ----

		/// <summary>The name of the member in the program.</summary>
		internal string MemberName = string.Empty;

		/// <summary>The member is not part of the JSON of its type at all (not public, or a field while fields are not included).</summary>
		internal bool Dropped;

		/// <summary>The member is known but neither written nor read ([JsonIgnore]).</summary>
		internal bool Ignored;

		/// <summary>The position of the constructor parameter the value is passed as, or -1.</summary>
		internal int ParameterIndex = -1;

		/// <summary>The index among the properties of the object (for the required ones).</summary>
		internal int Index;

		internal JsonEncodedText EncodedName;
		internal JsonNumberHandling EffectiveHandling;

		internal abstract bool CanWrite { get; }
		internal abstract bool CanRead { get; }

		/// <summary>Finds the converter and what else is fixed once the property is used.</summary>
		internal abstract void Configure(JsonTypeInfo declaringInfo, JsonSerializerOptions options);

		/// <summary>Writes the name and the value, unless the property is to be left out for the value it has.</summary>
		internal abstract void Write(Utf8JsonWriter writer, object obj, JsonSerializerOptions options);

		/// <summary>Reads the value the reader is at and sets it.</summary>
		internal abstract void ReadAndSet(ref Utf8JsonReader reader, object obj, JsonSerializerOptions options);

		/// <summary>Reads the value the reader is at, for a constructor parameter or to be set later.</summary>
		internal abstract object? ReadBoxed(ref Utf8JsonReader reader, JsonSerializerOptions options);

		internal abstract void SetBoxed(object obj, object? value);

		/// <summary>The default value of the type of the property, in a box.</summary>
		internal abstract object? DefaultBoxed { get; }
	}

	internal sealed class JsonPropertyInfo<T> : JsonPropertyInfo
	{
		private Func<object, T?>? _getter;
		private Action<object, T?>? _setter;
		private Func<object, object?>? _untypedGetter;
		private Action<object, object?>? _untypedSetter;
		private JsonConverter<T>? _converter;

		internal bool SkipNull;
		internal bool SkipDefault;

		internal JsonPropertyInfo(Type declaringType, JsonSerializerOptions options) : base(declaringType, typeof(T), options)
		{
		}

		internal void SetAccessors(Func<object, T?>? getter, Action<object, T?>? setter)
		{
			_getter = getter;
			_setter = setter;
		}

		internal override Func<object, object?>? UntypedGetter
		{
			get
			{
				if (_untypedGetter == null && _getter != null)
				{
					Func<object, T?> getter = _getter;
					_untypedGetter = obj => getter(obj);
				}
				return _untypedGetter;
			}
			set
			{
				_untypedGetter = value;
				if (value == null) _getter = null;
				else _getter = obj => (T?)value(obj);
			}
		}

		internal override Action<object, object?>? UntypedSetter
		{
			get
			{
				if (_untypedSetter == null && _setter != null)
				{
					Action<object, T?> setter = _setter;
					_untypedSetter = (obj, value) => setter(obj, (T?)value);
				}
				return _untypedSetter;
			}
			set
			{
				_untypedSetter = value;
				if (value == null) _setter = null;
				else _setter = (obj, item) => value(obj, item);
			}
		}

		internal override bool CanWrite => _getter != null && !Ignored;
		internal override bool CanRead => _setter != null && !Ignored;
		internal override object? DefaultBoxed => default(T);

		internal override void Configure(JsonTypeInfo declaringInfo, JsonSerializerOptions options)
		{
			EncodedName = JsonEncodedText.Encode(Name, options.Encoder);
			EffectiveHandling = NumberHandling ?? declaringInfo.NumberHandling ?? options.NumberHandling;

			if (_converter == null)
			{
				JsonConverter? custom = CustomConverter;
				if (custom is JsonConverterFactory factory) custom = factory.CreateConverter(typeof(T), options);

				if (custom is JsonConverter<T> typed) _converter = typed;
				else if (custom != null) _converter = new CastingConverter<T>(custom);
				else _converter = JsonTypeInfo.ConverterOf<T>(options);
			}
		}

		internal override void Write(Utf8JsonWriter writer, object obj, JsonSerializerOptions options)
		{
			T? value = _getter!(obj);
			if (SkipNull && value is null) return;
			if (SkipDefault && EqualityComparer<T>.Default.Equals(value!, default!)) return;

			Func<object, object?, bool>? shouldSerialize = ShouldSerialize;
			if (shouldSerialize != null && !shouldSerialize(obj, value)) return;

			writer.WritePropertyName(EncodedName);
			_converter!.WriteCore(writer, value, options, EffectiveHandling);
		}

		internal override void ReadAndSet(ref Utf8JsonReader reader, object obj, JsonSerializerOptions options)
		{
			_setter!(obj, _converter!.ReadCore(ref reader, options, EffectiveHandling));
		}

		internal override object? ReadBoxed(ref Utf8JsonReader reader, JsonSerializerOptions options)
		{
			return _converter!.ReadCore(ref reader, options, EffectiveHandling);
		}

		internal override void SetBoxed(object obj, object? value)
		{
			_setter!(obj, (T?)value);
		}
	}

	// ---- what the source generator fills in ----

	/// <summary>What the source generator knows about an object type.</summary>
	public sealed class JsonObjectInfoValues<T>
	{
		/// <summary>Makes an object with the constructor without parameters.</summary>
		public Func<T>? ObjectCreator { get; init; }

		/// <summary>Makes an object with a constructor that has parameters, or with members that only an initializer can set.</summary>
		public Func<object[], T>? ObjectWithParameterizedConstructorCreator { get; init; }

		public Func<JsonSerializerContext, JsonPropertyInfo[]>? PropertyMetadataInitializer { get; init; }
		public Func<JsonParameterInfoValues[]?>? ConstructorParameterMetadataInitializer { get; init; }
		public Func<ICustomAttributeProvider>? ConstructorAttributeProviderFactory { get; init; }
		public JsonNumberHandling NumberHandling { get; init; }
		public Action<Utf8JsonWriter, T>? SerializeHandler { get; init; }
	}

	/// <summary>What the source generator knows about a property or a field.</summary>
	public sealed class JsonPropertyInfoValues<T>
	{
		public bool IsProperty { get; init; }
		public bool IsPublic { get; init; }
		public bool IsVirtual { get; init; }
		public Type DeclaringType { get; init; } = null!;
		public JsonTypeInfo PropertyTypeInfo { get; init; } = null!;
		public JsonConverter<T>? Converter { get; init; }
		public Func<object, T?>? Getter { get; init; }
		public Action<object, T?>? Setter { get; init; }
		public JsonIgnoreCondition? IgnoreCondition { get; init; }
		public bool HasJsonInclude { get; init; }
		public bool IsExtensionData { get; init; }
		public JsonNumberHandling? NumberHandling { get; init; }
		public string PropertyName { get; init; } = null!;
		public string? JsonPropertyName { get; init; }
		public Func<ICustomAttributeProvider>? AttributeProviderFactory { get; init; }
	}

	/// <summary>What the source generator knows about a parameter of the constructor objects are read with.</summary>
	public sealed class JsonParameterInfoValues
	{
		public string Name { get; init; } = null!;
		public Type ParameterType { get; init; } = null!;
		public int Position { get; init; }
		public bool HasDefaultValue { get; init; }
		public object? DefaultValue { get; init; }
		public bool IsNullable { get; init; }

		/// <summary>The "parameter" is a member that only an object initializer can set (required or init-only).</summary>
		public bool IsMemberInitializer { get; init; }
	}

	/// <summary>What the source generator knows about a collection type.</summary>
	public sealed class JsonCollectionInfoValues<TCollection>
	{
		public Func<TCollection>? ObjectCreator { get; init; }
		public JsonTypeInfo? KeyInfo { get; init; }
		public JsonTypeInfo? ElementInfo { get; init; }
		public JsonNumberHandling NumberHandling { get; init; }
		public Action<Utf8JsonWriter, TCollection>? SerializeHandler { get; init; }
	}

	// ---- the converters of objects and collections ----

	internal static class MetadataHelpers
	{
		/// <summary>
		/// Gives an exception that passes through an object or a collection the place it comes from, the way
		/// .NET reports it ("Path: $.items[2].name"). The exceptions of a reader that was asked for the wrong
		/// kind of value become JsonExceptions here. Null for exceptions that are not about JSON.
		/// </summary>
		internal static JsonException? WithPath(Exception error, string? property, int index, Type type)
		{
			JsonException? json = error as JsonException;
			if (json == null)
			{
				if (!(error is InvalidOperationException || error is FormatException) || error.Source != JsonHelpers.Rethrowable) return null;
				json = JsonException.Create("The JSON value could not be converted to " + type.ToString() + ".", error);
			}
			else
			{
				json.EnsureMessage(type);
			}

			if (property != null) json.PrependProperty(property);
			else if (index >= 0) json.PrependIndex(index);
			return json;
		}

		internal static JsonException Cycle(JsonSerializerOptions options)
		{
			return JsonException.Create("A possible object cycle was detected. This can either be due to a cycle or if the object depth is larger than the maximum allowed depth of "
				+ options.EffectiveMaxDepth + ". Consider using ReferenceHandler.Preserve on JsonSerializerOptions to support cycles.");
		}

		internal static NotSupportedException CannotCreate(Type type)
		{
			if (type.IsInterface || type.IsAbstract) return new NotSupportedException("Deserialization of interface or abstract types is not supported. Type '" + type.ToString() + "'.");
			return new NotSupportedException("Deserialization of types without a parameterless constructor, a singular parameterized constructor, or a parameterized constructor annotated with 'JsonConstructorAttribute' is not supported. Type '"
				+ type.ToString() + "'.");
		}
	}

	/// <summary>Reads and writes objects from the metadata of their properties.</summary>
	internal sealed class MetadataObjectConverter<T> : JsonConverter<T>
	{
		private readonly JsonTypeInfo<T> _info;
		private volatile bool _configured;

		private JsonPropertyInfo[] _all = null!;
		private JsonPropertyInfo[] _written = null!;
		private Dictionary<string, JsonPropertyInfo> _byName = null!;
		private int _requiredCount;
		private bool _disallowUnmapped;

		/// <summary>The values a constructor with parameters gets when the JSON text has none for them.</summary>
		private object?[]? _argumentDefaults;

		internal MetadataObjectConverter(JsonTypeInfo<T> info)
		{
			_info = info;
		}

		private void Configure(JsonSerializerOptions options)
		{
			lock (this)
			{
				if (_configured) return;

				IList<JsonPropertyInfo> properties = _info.Properties;
				var all = new JsonPropertyInfo[properties.Count];
				var byName = new Dictionary<string, JsonPropertyInfo>(options.PropertyNameCaseInsensitive ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
				int required = 0;

				for (int i = 0; i != all.Length; ++i)
				{
					JsonPropertyInfo property = properties[i];
					property.Index = i;
					property.Configure(_info, options);
					all[i] = property;
					byName[property.Name] = property;
					if (property.IsRequired) ++required;
				}

				// the properties that are written, by their order; properties of the same order stay as they are
				var written = new List<JsonPropertyInfo>(all.Length);
				foreach (JsonPropertyInfo property in all)
				{
					if (!property.CanWrite) continue;
					int at = written.Count;
					while (at != 0 && written[at - 1].Order > property.Order) --at;
					written.Insert(at, property);
				}

				JsonParameterInfoValues[]? parameters = _info.ParameterizedCreator != null && _info.ParameterInitializer != null ? _info.ParameterInitializer() : null;
				if (_info.ParameterizedCreator != null)
				{
					int count = 0;
					if (parameters != null)
					{
						foreach (JsonParameterInfoValues parameter in parameters) count = Math.Max(count, parameter.Position + 1);
					}

					var defaults = new object?[count];
					if (parameters != null)
					{
						foreach (JsonParameterInfoValues parameter in parameters)
						{
							JsonPropertyInfo? match = null;
							foreach (JsonPropertyInfo property in all)
							{
								if (property.MemberName == parameter.Name)
								{
									match = property;
									break;
								}
							}
							if (match == null)
							{
								foreach (JsonPropertyInfo property in all)
								{
									if (string.Equals(property.MemberName, parameter.Name, StringComparison.OrdinalIgnoreCase))
									{
										match = property;
										break;
									}
								}
							}

							if (match == null)
							{
								throw new InvalidOperationException("Each parameter in the deserialization constructor on type '" + typeof(T).ToString()
									+ "' must bind to an object property or field on deserialization. Each parameter name must match with a property or field on the object. Fields are only considered when 'JsonSerializerOptions.IncludeFields' is enabled. The match can be case-insensitive.");
							}

							match.ParameterIndex = parameter.Position;
							defaults[parameter.Position] = parameter.HasDefaultValue && parameter.DefaultValue != null ? parameter.DefaultValue : match.DefaultBoxed;
						}
					}
					_argumentDefaults = defaults;
				}

				_all = all;
				_written = written.ToArray();
				_byName = byName;
				_requiredCount = required;
				_disallowUnmapped = (_info.UnmappedMemberHandling ?? options.UnmappedMemberHandling) == JsonUnmappedMemberHandling.Disallow;
				_configured = true;
			}
		}

		public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
		{
			if (!_configured) Configure(options);
			if (writer.CurrentDepth >= options.EffectiveMaxDepth) throw MetadataHelpers.Cycle(options);

			object obj = value!;
			if (obj is IJsonOnSerializing serializing) serializing.OnSerializing();
			_info.OnSerializing?.Invoke(obj);

			writer.WriteStartObject();
			JsonPropertyInfo[] written = _written;
			for (int i = 0; i != written.Length; ++i) written[i].Write(writer, obj, options);
			writer.WriteEndObject();

			if (obj is IJsonOnSerialized serialized) serialized.OnSerialized();
			_info.OnSerialized?.Invoke(obj);
		}

		/// <summary>The property of the name the reader is at; properties usually come in the order they are written in.</summary>
		private JsonPropertyInfo? Find(ref Utf8JsonReader reader, ref int next, out string? name)
		{
			JsonPropertyInfo[] all = _all;
			if (next < all.Length && reader.ValueTextEquals(all[next].Name))
			{
				name = null;
				return all[next++];
			}

			name = reader.GetString()!;
			if (!_byName.TryGetValue(name, out JsonPropertyInfo? property)) return null;
			next = property.Index + 1;
			return property;
		}

		public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType != JsonTokenType.StartObject) throw ConverterHelpers.CannotConvert(typeof(T));
			if (!_configured) Configure(options);

			Func<object[], T>? parameterized = _info.ParameterizedCreator;
			Func<T>? creator = _info.CreateObject;
			if (creator == null && parameterized == null) throw MetadataHelpers.CannotCreate(typeof(T));

			object? obj = null;
			object?[]? arguments = null;
			List<JsonPropertyInfo>? laterProperties = null;
			List<int>? laterValues = null;

			if (parameterized == null)
			{
				obj = creator!()!;
				if (obj is IJsonOnDeserializing deserializing) deserializing.OnDeserializing();
				_info.OnDeserializing?.Invoke(obj);
			}
			else
			{
				arguments = (object?[])_argumentDefaults!.Clone();
			}

			bool[]? seen = _requiredCount != 0 ? new bool[_all.Length] : null;
			string? current = null;
			Type currentType = typeof(T);
			int next = 0;

			try
			{
				while (true)
				{
					reader.Read();
					if (reader.TokenType == JsonTokenType.EndObject) break;

					JsonPropertyInfo? property = Find(ref reader, ref next, out string? name);
					current = property != null ? property.Name : name;
					currentType = property != null ? property.PropertyType : typeof(T);
					reader.Read();

					if (property == null)
					{
						if (_disallowUnmapped)
						{
							throw JsonException.Create("The JSON property '" + name + "' could not be mapped to any .NET member contained in type '" + typeof(T).ToString() + "'.");
						}
						reader.Skip();
					}
					else if (property.Ignored)
					{
						reader.Skip();
					}
					else if (arguments != null)
					{
						if (property.ParameterIndex >= 0)
						{
							arguments[property.ParameterIndex] = property.ReadBoxed(ref reader, options);
							if (seen != null) seen[property.Index] = true;
						}
						else if (property.CanRead)
						{
							// like .NET: properties that are not arguments of the constructor are read when the
							// object exists, from the place of their value in the text
							laterProperties ??= new List<JsonPropertyInfo>();
							laterValues ??= new List<int>();
							laterProperties.Add(property);
							laterValues.Add((int)reader.TokenStartIndex);
							reader.Skip();
							laterValues.Add((int)reader.BytesConsumed);
							if (seen != null) seen[property.Index] = true;
						}
						else
						{
							reader.Skip();
						}
					}
					else if (property.CanRead)
					{
						property.ReadAndSet(ref reader, obj!, options);
						if (seen != null) seen[property.Index] = true;
					}
					else
					{
						reader.Skip();
					}

					current = null;
				}
			}
			catch (Exception error)
			{
				JsonException? json = MetadataHelpers.WithPath(error, current, -1, currentType);
				if (json == null || ReferenceEquals(json, error)) throw;
				throw json;
			}

			if (seen != null) CheckRequired(seen);

			if (arguments != null)
			{
				obj = parameterized!(arguments!)!;
				if (obj is IJsonOnDeserializing deserializing) deserializing.OnDeserializing();
				_info.OnDeserializing?.Invoke(obj);

				if (laterProperties != null)
				{
					JsonPropertyInfo? later = null;
					try
					{
						for (int i = 0; i != laterProperties.Count; ++i)
						{
							later = laterProperties[i];
							var value = new Utf8JsonReader(reader.Slice(laterValues![i * 2], laterValues[i * 2 + 1]), reader.Options);
							value.Read();
							later.ReadAndSet(ref value, obj, options);
						}
					}
					catch (Exception error)
					{
						JsonException? json = MetadataHelpers.WithPath(error, later!.Name, -1, later.PropertyType);
						if (json == null || ReferenceEquals(json, error)) throw;
						throw json;
					}
				}
			}

			if (obj is IJsonOnDeserialized deserialized) deserialized.OnDeserialized();
			_info.OnDeserialized?.Invoke(obj!);
			return (T)obj!;
		}

		private void CheckRequired(bool[] seen)
		{
			StringBuilder? missing = null;
			foreach (JsonPropertyInfo property in _all)
			{
				if (!property.IsRequired || seen[property.Index]) continue;

				if (missing == null) missing = new StringBuilder();
				else if (missing.Length >= 60) break;
				else missing.Append(", ");
				missing.Append('\'').Append(property.Name).Append('\'');
			}

			if (missing != null)
			{
				throw new JsonException("JSON deserialization for type '" + typeof(T).ToString() + "' was missing required properties including: " + missing.ToString() + ".");
			}
		}
	}

	/// <summary>
	/// Reads and writes collections as JSON arrays. Elements are read into a list first; what becomes of the
	/// list depends on the collection type.
	/// </summary>
	internal class EnumerableConverter<TCollection, TElement> : JsonConverter<TCollection>
	{
		private readonly Func<List<TElement>, TCollection> _finish;
		private JsonConverter<TElement>? _element;

		internal EnumerableConverter(Func<List<TElement>, TCollection> finish)
		{
			_finish = finish;
		}

		protected JsonConverter<TElement> Element(JsonSerializerOptions options) => _element ??= JsonTypeInfo.ConverterOf<TElement>(options);

		public sealed override TCollection? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => ReadValue(ref reader, options, options.NumberHandling);

		public sealed override void Write(Utf8JsonWriter writer, TCollection value, JsonSerializerOptions options) => WriteValue(writer, value, options, options.NumberHandling);

		internal sealed override TCollection? ReadValue(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			if (reader.TokenType != JsonTokenType.StartArray) throw ConverterHelpers.CannotConvert(typeof(TCollection));

			JsonConverter<TElement> element = Element(options);
			var list = new List<TElement>();
			try
			{
				while (true)
				{
					reader.Read();
					if (reader.TokenType == JsonTokenType.EndArray) break;
					list.Add(element.ReadCore(ref reader, options, handling)!);
				}
			}
			catch (Exception error)
			{
				JsonException? json = MetadataHelpers.WithPath(error, null, list.Count, typeof(TElement));
				if (json == null || ReferenceEquals(json, error)) throw;
				throw json;
			}
			return _finish(list);
		}

		internal sealed override void WriteValue(Utf8JsonWriter writer, TCollection value, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			if (writer.CurrentDepth >= options.EffectiveMaxDepth) throw MetadataHelpers.Cycle(options);

			writer.WriteStartArray();
			WriteElements(writer, value, Element(options), options, handling);
			writer.WriteEndArray();
		}

		protected virtual void WriteElements(Utf8JsonWriter writer, TCollection value, JsonConverter<TElement> element, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			foreach (TElement item in (IEnumerable<TElement>)value!) element.WriteCore(writer, item, options, handling);
		}
	}

	internal sealed class ArrayConverter<TElement> : EnumerableConverter<TElement[], TElement>
	{
		internal ArrayConverter() : base(static list => list.ToArray())
		{
		}

		protected override void WriteElements(Utf8JsonWriter writer, TElement[] value, JsonConverter<TElement> element, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			for (int i = 0; i != value.Length; ++i) element.WriteCore(writer, value[i], options, handling);
		}
	}

	internal sealed class ListConverter<TCollection, TElement> : EnumerableConverter<TCollection, TElement> where TCollection : List<TElement>
	{
		internal ListConverter(Func<List<TElement>, TCollection> finish) : base(finish)
		{
		}

		protected override void WriteElements(Utf8JsonWriter writer, TCollection value, JsonConverter<TElement> element, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			for (int i = 0; i < value.Count; ++i) element.WriteCore(writer, value[i], options, handling);
		}
	}

	/// <summary>Reads and writes dictionaries as JSON objects; the keys are the names of the properties.</summary>
	internal sealed class DictionaryConverter<TCollection, TKey, TValue> : JsonConverter<TCollection> where TKey : notnull
	{
		private readonly Func<TCollection> _create;
		private readonly Action<TCollection, TKey, TValue> _add;
		private JsonConverter<TKey>? _key;
		private JsonConverter<TValue>? _value;

		internal DictionaryConverter(Func<TCollection> create, Action<TCollection, TKey, TValue> add)
		{
			_create = create;
			_add = add;
		}

		public override TCollection? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => ReadValue(ref reader, options, options.NumberHandling);

		public override void Write(Utf8JsonWriter writer, TCollection value, JsonSerializerOptions options) => WriteValue(writer, value, options, options.NumberHandling);

		internal override TCollection? ReadValue(ref Utf8JsonReader reader, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			if (reader.TokenType != JsonTokenType.StartObject) throw ConverterHelpers.CannotConvert(typeof(TCollection));

			JsonConverter<TKey> keys = _key ??= JsonTypeInfo.ConverterOf<TKey>(options);
			JsonConverter<TValue> values = _value ??= JsonTypeInfo.ConverterOf<TValue>(options);
			TCollection collection = _create();
			string? current = null;
			try
			{
				while (true)
				{
					reader.Read();
					if (reader.TokenType == JsonTokenType.EndObject) break;

					current = reader.GetString();
					TKey key = keys.ReadAsPropertyName(ref reader, typeof(TKey), options);
					reader.Read();
					_add(collection, key, values.ReadCore(ref reader, options, handling)!);
					current = null;
				}
			}
			catch (Exception error)
			{
				JsonException? json = MetadataHelpers.WithPath(error, current, -1, typeof(TValue));
				if (json == null || ReferenceEquals(json, error)) throw;
				throw json;
			}
			return collection;
		}

		internal override void WriteValue(Utf8JsonWriter writer, TCollection value, JsonSerializerOptions options, JsonNumberHandling handling)
		{
			if (writer.CurrentDepth >= options.EffectiveMaxDepth) throw MetadataHelpers.Cycle(options);

			JsonConverter<TKey> keys = _key ??= JsonTypeInfo.ConverterOf<TKey>(options);
			JsonConverter<TValue> values = _value ??= JsonTypeInfo.ConverterOf<TValue>(options);

			writer.WriteStartObject();
			foreach (KeyValuePair<TKey, TValue> entry in (IEnumerable<KeyValuePair<TKey, TValue>>)value!)
			{
				keys.WriteAsPropertyName(writer, entry.Key, options);
				values.WriteCore(writer, entry.Value, options, handling);
			}
			writer.WriteEndObject();
		}
	}

	// ---- what the generated code calls ----

	/// <summary>Makes metadata from what the source generator knows about types, and holds the converters of the built-in types.</summary>
	public static class JsonMetadataServices
	{
		private static JsonConverter<bool>? s_boolean;
		private static JsonConverter<byte[]?>? s_byteArray;
		private static JsonConverter<byte>? s_byte;
		private static JsonConverter<char>? s_char;
		private static JsonConverter<DateTime>? s_dateTime;
		private static JsonConverter<DateTimeOffset>? s_dateTimeOffset;
		private static JsonConverter<double>? s_double;
		private static JsonConverter<Guid>? s_guid;
		private static JsonConverter<short>? s_int16;
		private static JsonConverter<int>? s_int32;
		private static JsonConverter<long>? s_int64;
		private static JsonConverter<JsonElement>? s_jsonElement;
		private static JsonConverter<JsonDocument?>? s_jsonDocument;
		private static JsonConverter<object?>? s_object;
		private static JsonConverter<float>? s_single;
		private static JsonConverter<sbyte>? s_sbyte;
		private static JsonConverter<string?>? s_string;
		private static JsonConverter<TimeSpan>? s_timeSpan;
		private static JsonConverter<ushort>? s_uint16;
		private static JsonConverter<uint>? s_uint32;
		private static JsonConverter<ulong>? s_uint64;
		private static JsonConverter<Uri?>? s_uri;
		private static JsonConverter<Version?>? s_version;

		public static JsonConverter<bool> BooleanConverter => s_boolean ??= new BooleanConverter();
		public static JsonConverter<byte[]?> ByteArrayConverter => s_byteArray ??= new ByteArrayConverter();
		public static JsonConverter<byte> ByteConverter => s_byte ??= new ByteConverter();
		public static JsonConverter<char> CharConverter => s_char ??= new CharConverter();
		public static JsonConverter<DateTime> DateTimeConverter => s_dateTime ??= new DateTimeConverter();
		public static JsonConverter<DateTimeOffset> DateTimeOffsetConverter => s_dateTimeOffset ??= new DateTimeOffsetConverter();
		public static JsonConverter<double> DoubleConverter => s_double ??= new DoubleConverter();
		public static JsonConverter<Guid> GuidConverter => s_guid ??= new GuidConverter();
		public static JsonConverter<short> Int16Converter => s_int16 ??= new Int16Converter();
		public static JsonConverter<int> Int32Converter => s_int32 ??= new Int32Converter();
		public static JsonConverter<long> Int64Converter => s_int64 ??= new Int64Converter();
		public static JsonConverter<JsonElement> JsonElementConverter => s_jsonElement ??= new JsonElementConverter();
		public static JsonConverter<JsonDocument?> JsonDocumentConverter => s_jsonDocument ??= new JsonDocumentConverter();
		public static JsonConverter<object?> ObjectConverter => s_object ??= new ObjectConverter();
		public static JsonConverter<float> SingleConverter => s_single ??= new SingleConverter();
		public static JsonConverter<sbyte> SByteConverter => s_sbyte ??= new SByteConverter();
		public static JsonConverter<string?> StringConverter => s_string ??= new StringConverter();
		public static JsonConverter<TimeSpan> TimeSpanConverter => s_timeSpan ??= new TimeSpanConverter();
		public static JsonConverter<ushort> UInt16Converter => s_uint16 ??= new UInt16Converter();
		public static JsonConverter<uint> UInt32Converter => s_uint32 ??= new UInt32Converter();
		public static JsonConverter<ulong> UInt64Converter => s_uint64 ??= new UInt64Converter();
		public static JsonConverter<Uri?> UriConverter => s_uri ??= new UriConverter();
		public static JsonConverter<Version?> VersionConverter => s_version ??= new VersionConverter();

		/// <summary>A converter for a type the serializer cannot handle: using it throws NotSupportedException.</summary>
		public static JsonConverter<T> GetUnsupportedTypeConverter<T>() => new UnsupportedTypeConverter<T>();

		/// <summary>The converter of an enum that writes numbers.</summary>
		public static JsonConverter<T> GetEnumConverter<T>(JsonSerializerOptions options) where T : struct, Enum
		{
			if (options == null) throw new ArgumentNullException("options");
			return new EnumConverter<T>(new EnumNames(typeof(T), false, null, true));
		}

		public static JsonConverter<T?> GetNullableConverter<T>(JsonTypeInfo<T> underlyingTypeInfo) where T : struct
		{
			if (underlyingTypeInfo == null) throw new ArgumentNullException("underlyingTypeInfo");
			return new NullableConverter<T>(underlyingTypeInfo.EffectiveConverter);
		}

		public static JsonConverter<T?> GetNullableConverter<T>(JsonSerializerOptions options) where T : struct
		{
			if (options == null) throw new ArgumentNullException("options");
			return new NullableConverter<T>(options);
		}

		/// <summary>The metadata of a type that is read and written by a converter.</summary>
		public static JsonTypeInfo<T> CreateValueInfo<T>(JsonSerializerOptions options, JsonConverter converter)
		{
			if (options == null) throw new ArgumentNullException("options");
			if (converter == null) throw new ArgumentNullException("converter");

			if (converter is JsonConverterFactory factory)
			{
				converter = factory.CreateConverter(typeof(T), options) ?? throw new InvalidOperationException("The converter '" + factory.GetType().ToString() + "' cannot return null or a JsonConverterFactory instance.");
			}

			var info = new JsonTypeInfo<T>(options, JsonTypeInfoKind.None);
			info.EffectiveConverter = converter as JsonConverter<T> ?? new CastingConverter<T>(converter);
			return info;
		}

		/// <summary>The metadata of an object with properties.</summary>
		public static JsonTypeInfo<T> CreateObjectInfo<T>(JsonSerializerOptions options, JsonObjectInfoValues<T> objectInfo) where T : notnull
		{
			if (options == null) throw new ArgumentNullException("options");
			if (objectInfo == null) throw new ArgumentNullException("objectInfo");

			var info = new JsonTypeInfo<T>(options, JsonTypeInfoKind.Object);
			info.CreateObject = objectInfo.ObjectCreator;
			info.ParameterizedCreator = objectInfo.ObjectWithParameterizedConstructorCreator;
			info.ParameterInitializer = objectInfo.ConstructorParameterMetadataInitializer;
			info.PropertyInitializer = objectInfo.PropertyMetadataInitializer;
			info.SerializeHandler = objectInfo.SerializeHandler;
			info.NumberHandling = objectInfo.NumberHandling;
			info.EffectiveConverter = new MetadataObjectConverter<T>(info);
			return info;
		}

		/// <summary>The metadata of a property or a field.</summary>
		public static JsonPropertyInfo CreatePropertyInfo<T>(JsonSerializerOptions options, JsonPropertyInfoValues<T> propertyInfo)
		{
			if (options == null) throw new ArgumentNullException("options");
			if (propertyInfo == null) throw new ArgumentNullException("propertyInfo");

			string memberName = propertyInfo.PropertyName ?? throw new InvalidOperationException("The property name is missing.");
			var info = new JsonPropertyInfo<T>(propertyInfo.DeclaringType, options);
			info.MemberName = memberName;
			info.CustomConverter = propertyInfo.Converter;
			info.NumberHandling = propertyInfo.NumberHandling;
			info.IsExtensionData = propertyInfo.IsExtensionData;

			JsonNamingPolicy? policy = options.PropertyNamingPolicy;
			info.Name = propertyInfo.JsonPropertyName ?? (policy != null ? policy.ConvertName(memberName) : memberName);

			// like .NET: members that are not public, and fields unless they are asked for, are not part of the JSON
			if (!propertyInfo.IsPublic && !propertyInfo.HasJsonInclude) info.Dropped = true;
			else if (!propertyInfo.IsProperty && !propertyInfo.HasJsonInclude && !options.IncludeFields) info.Dropped = true;

			JsonIgnoreCondition? condition = propertyInfo.IgnoreCondition;
			if (condition == JsonIgnoreCondition.Always || info.Dropped)
			{
				info.Ignored = true;
				return info;
			}

			Func<object, T?>? getter = propertyInfo.Getter;
			Action<object, T?>? setter = propertyInfo.Setter;
			if (condition == JsonIgnoreCondition.WhenWriting) getter = null;
			if (condition == JsonIgnoreCondition.WhenReading) setter = null;

			// members that can only be read are written unless the options say otherwise
			if (setter == null && (propertyInfo.IsProperty ? options.IgnoreReadOnlyProperties : options.IgnoreReadOnlyFields)) getter = null;

			info.SetAccessors(getter, setter);

			JsonIgnoreCondition effective = condition ?? options.DefaultIgnoreCondition;
			if (effective == JsonIgnoreCondition.WhenWritingDefault) info.SkipDefault = true;
			else if (effective == JsonIgnoreCondition.WhenWritingNull) info.SkipNull = default(T) is null;
			return info;
		}

		// ---- collections ----

		private static JsonTypeInfo<TCollection> Enumerable<TCollection, TElement>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo, JsonConverter<TCollection> converter)
		{
			if (options == null) throw new ArgumentNullException("options");
			if (collectionInfo == null) throw new ArgumentNullException("collectionInfo");

			var info = new JsonTypeInfo<TCollection>(options, JsonTypeInfoKind.Enumerable);
			info.CreateObject = collectionInfo.ObjectCreator;
			info.SerializeHandler = collectionInfo.SerializeHandler;
			info.NumberHandling = collectionInfo.NumberHandling;
			info.ElementType = typeof(TElement);
			info.EffectiveConverter = converter;
			return info;
		}

		/// <summary>The list the elements were read into, as the collection type, when a List or a HashSet can stand for it.</summary>
		private static TCollection FromList<TCollection, TElement>(List<TElement> list)
		{
			if (list is TCollection asList) return asList;

			object set = new HashSet<TElement>(list);
			if (set is TCollection asSet) return asSet;

			throw new NotSupportedException("The collection type '" + typeof(TCollection).ToString() + "' is abstract, an interface, or is read only, and could not be instantiated and populated.");
		}

		public static JsonTypeInfo<TElement[]> CreateArrayInfo<TElement>(JsonSerializerOptions options, JsonCollectionInfoValues<TElement[]> collectionInfo)
		{
			return Enumerable<TElement[], TElement>(options, collectionInfo, new ArrayConverter<TElement>());
		}

		public static JsonTypeInfo<TCollection> CreateListInfo<TCollection, TElement>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo) where TCollection : List<TElement>
		{
			Func<TCollection>? creator = collectionInfo?.ObjectCreator;
			return Enumerable<TCollection, TElement>(options, collectionInfo!, new ListConverter<TCollection, TElement>(list =>
			{
				if (creator == null) return FromList<TCollection, TElement>(list);
				TCollection collection = creator();
				collection.AddRange(list);
				return collection;
			}));
		}

		private static JsonTypeInfo<TCollection> CreateCollection<TCollection, TElement>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo) where TCollection : ICollection<TElement>
		{
			Func<TCollection>? creator = collectionInfo?.ObjectCreator;
			return Enumerable<TCollection, TElement>(options, collectionInfo!, new EnumerableConverter<TCollection, TElement>(list =>
			{
				if (creator == null) return FromList<TCollection, TElement>(list);
				TCollection collection = creator();
				foreach (TElement item in list) collection.Add(item);
				return collection;
			}));
		}

		public static JsonTypeInfo<TCollection> CreateIListInfo<TCollection, TElement>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo) where TCollection : IList<TElement>
		{
			return CreateCollection<TCollection, TElement>(options, collectionInfo);
		}

		public static JsonTypeInfo<TCollection> CreateICollectionInfo<TCollection, TElement>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo) where TCollection : ICollection<TElement>
		{
			return CreateCollection<TCollection, TElement>(options, collectionInfo);
		}

		public static JsonTypeInfo<TCollection> CreateISetInfo<TCollection, TElement>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo) where TCollection : ISet<TElement>
		{
			return CreateCollection<TCollection, TElement>(options, collectionInfo);
		}

		/// <summary>A collection that can only be gone through: read as a List when the type allows it.</summary>
		public static JsonTypeInfo<TCollection> CreateIEnumerableInfo<TCollection, TElement>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo) where TCollection : IEnumerable<TElement>
		{
			return Enumerable<TCollection, TElement>(options, collectionInfo, new EnumerableConverter<TCollection, TElement>(static list => FromList<TCollection, TElement>(list)));
		}

		public static JsonTypeInfo<TCollection> CreateQueueInfo<TCollection, TElement>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo) where TCollection : Queue<TElement>
		{
			Func<TCollection>? creator = collectionInfo?.ObjectCreator;
			return Enumerable<TCollection, TElement>(options, collectionInfo!, new EnumerableConverter<TCollection, TElement>(list =>
			{
				if (creator == null) throw MetadataHelpers.CannotCreate(typeof(TCollection));
				TCollection collection = creator();
				foreach (TElement item in list) collection.Enqueue(item);
				return collection;
			}));
		}

		/// <summary>Like .NET: the elements are pushed in the order of the text, so the last one is on top.</summary>
		public static JsonTypeInfo<TCollection> CreateStackInfo<TCollection, TElement>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo) where TCollection : Stack<TElement>
		{
			Func<TCollection>? creator = collectionInfo?.ObjectCreator;
			return Enumerable<TCollection, TElement>(options, collectionInfo!, new EnumerableConverter<TCollection, TElement>(list =>
			{
				if (creator == null) throw MetadataHelpers.CannotCreate(typeof(TCollection));
				TCollection collection = creator();
				foreach (TElement item in list) collection.Push(item);
				return collection;
			}));
		}

		/// <summary>A collection that is made from all of its elements at once.</summary>
		public static JsonTypeInfo<TCollection> CreateImmutableEnumerableInfo<TCollection, TElement>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo,
			Func<IEnumerable<TElement>, TCollection> createRangeFunc) where TCollection : IEnumerable<TElement>
		{
			if (createRangeFunc == null) throw new ArgumentNullException("createRangeFunc");
			return Enumerable<TCollection, TElement>(options, collectionInfo, new EnumerableConverter<TCollection, TElement>(list => createRangeFunc(list)));
		}

		private static JsonTypeInfo<TCollection> Dictionary<TCollection, TKey, TValue>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo,
			Func<TCollection> create, Action<TCollection, TKey, TValue> add) where TKey : notnull
		{
			if (options == null) throw new ArgumentNullException("options");
			if (collectionInfo == null) throw new ArgumentNullException("collectionInfo");

			var info = new JsonTypeInfo<TCollection>(options, JsonTypeInfoKind.Dictionary);
			info.CreateObject = collectionInfo.ObjectCreator;
			info.SerializeHandler = collectionInfo.SerializeHandler;
			info.NumberHandling = collectionInfo.NumberHandling;
			info.KeyType = typeof(TKey);
			info.ElementType = typeof(TValue);
			info.EffectiveConverter = new DictionaryConverter<TCollection, TKey, TValue>(create, add);
			return info;
		}

		private static TCollection NewDictionary<TCollection, TKey, TValue>() where TKey : notnull
		{
			object dictionary = new Dictionary<TKey, TValue>();
			if (dictionary is TCollection typed) return typed;
			throw MetadataHelpers.CannotCreate(typeof(TCollection));
		}

		/// <summary>Like .NET: of a key that occurs several times the last value stays.</summary>
		public static JsonTypeInfo<TCollection> CreateDictionaryInfo<TCollection, TKey, TValue>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo)
			where TCollection : Dictionary<TKey, TValue> where TKey : notnull
		{
			Func<TCollection> create = collectionInfo?.ObjectCreator ?? (static () => NewDictionary<TCollection, TKey, TValue>());
			return Dictionary<TCollection, TKey, TValue>(options, collectionInfo!, create, static (collection, key, value) => collection[key] = value);
		}

		public static JsonTypeInfo<TCollection> CreateIDictionaryInfo<TCollection, TKey, TValue>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo)
			where TCollection : IDictionary<TKey, TValue> where TKey : notnull
		{
			Func<TCollection> create = collectionInfo?.ObjectCreator ?? (static () => NewDictionary<TCollection, TKey, TValue>());
			return Dictionary<TCollection, TKey, TValue>(options, collectionInfo!, create, static (collection, key, value) => collection[key] = value);
		}

		/// <summary>A dictionary that can only be read: made as a Dictionary.</summary>
		public static JsonTypeInfo<TCollection> CreateIReadOnlyDictionaryInfo<TCollection, TKey, TValue>(JsonSerializerOptions options, JsonCollectionInfoValues<TCollection> collectionInfo)
			where TCollection : IReadOnlyDictionary<TKey, TValue> where TKey : notnull
		{
			return Dictionary<TCollection, TKey, TValue>(options, collectionInfo, static () => NewDictionary<TCollection, TKey, TValue>(),
				static (collection, key, value) => ((Dictionary<TKey, TValue>)(object)collection)[key] = value);
		}
	}
}
