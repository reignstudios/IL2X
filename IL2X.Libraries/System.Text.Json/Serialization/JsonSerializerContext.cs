using System.Text.Json.Serialization.Metadata;

namespace System.Text.Json.Serialization
{
	/// <summary>
	/// Base class of the classes the JSON source generator of the .NET SDK completes: a partial class that
	/// derives from this one and names types with [JsonSerializable] gets the metadata of those types
	/// written into it when the program is built. In IL2X this is where the serializer learns about the
	/// types of a program (there is no reflection), like in .NET Native AOT.
	/// </summary>
	public abstract class JsonSerializerContext : IJsonTypeInfoResolver
	{
		private JsonSerializerOptions? _options;

		/// <summary>Makes a context and, when options are given, makes it the resolver of those options.</summary>
		protected JsonSerializerContext(JsonSerializerOptions? options)
		{
			if (options != null)
			{
				options.VerifyMutable();
				options.TypeInfoResolver = this;
				options.MakeReadOnly();
				_options = options;
			}
		}

		/// <summary>The options the metadata of this context is made for.</summary>
		public JsonSerializerOptions Options
		{
			get
			{
				JsonSerializerOptions? options = _options;
				if (options == null)
				{
					options = new JsonSerializerOptions();
					options.TypeInfoResolver = this;
					options.MakeReadOnly();
					_options = options;
				}
				return options;
			}
		}

		/// <summary>The options the source generator built from [JsonSourceGenerationOptions].</summary>
		protected abstract JsonSerializerOptions? GeneratedSerializerOptions { get; }

		/// <summary>The metadata of a type for the options of this context, or null when the context does not know the type.</summary>
		public abstract JsonTypeInfo? GetTypeInfo(Type type);

		// the generated class implements the interface again, with the options it is given
		JsonTypeInfo? IJsonTypeInfoResolver.GetTypeInfo(Type type, JsonSerializerOptions options)
		{
			if (options != null && options != _options)
			{
				throw new InvalidOperationException("The JsonSerializerContext was made for other JsonSerializerOptions than the ones it is asked with.");
			}
			return GetTypeInfo(type);
		}
	}
}
