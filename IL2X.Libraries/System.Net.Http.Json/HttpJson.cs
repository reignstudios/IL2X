using System.IO;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;

// JSON over HTTP: sending objects as JSON and reading responses as objects.
//
// Like everywhere in IL2X there is no serialization by reflection: the overloads that take a JsonTypeInfo
// (of a JsonSerializerContext of the program) work with every type, the ones that take options or nothing
// need options that know the type (a context in their TypeInfoResolverChain) or a type that is built in.
//
// Deviations from .NET: the JSON of a request is made when the content is created (it is sent with its
// length rather than in chunks), responses are read to their end before they are parsed, a response in
// another encoding than UTF-8 is not converted, and there are no methods for IAsyncEnumerable.

namespace System.Net.Http.Json
{
	/// <summary>A body that is the JSON of an object.</summary>
	public sealed class JsonContent : HttpContent
	{
		private readonly byte[] _json;

		private JsonContent(byte[] json, Type objectType, object? value, MediaTypeHeaderValue? mediaType)
		{
			_json = json;
			ObjectType = objectType;
			Value = value;
			Headers.ContentType = mediaType ?? new MediaTypeHeaderValue("application/json", "utf-8");
		}

		public Type ObjectType { get; }
		public object? Value { get; }

		internal static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

		public static JsonContent Create<T>(T inputValue, JsonTypeInfo<T> jsonTypeInfo, MediaTypeHeaderValue? mediaType = null)
		{
			if (jsonTypeInfo == null) throw new ArgumentNullException("jsonTypeInfo");
			return new JsonContent(JsonSerializer.SerializeToUtf8Bytes(inputValue, jsonTypeInfo), typeof(T), inputValue, mediaType);
		}

		public static JsonContent Create<T>(T inputValue, MediaTypeHeaderValue? mediaType = null, JsonSerializerOptions? options = null)
		{
			return new JsonContent(JsonSerializer.SerializeToUtf8Bytes(inputValue, options ?? s_defaultOptions), typeof(T), inputValue, mediaType);
		}

		public static JsonContent Create(object? inputValue, Type inputType, MediaTypeHeaderValue? mediaType = null, JsonSerializerOptions? options = null)
		{
			if (inputType == null) throw new ArgumentNullException("inputType");
			return new JsonContent(JsonSerializer.SerializeToUtf8Bytes(inputValue, inputType, options ?? s_defaultOptions), inputType, inputValue, mediaType);
		}

		protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
		{
			return stream.WriteAsync(_json, 0, _json.Length);
		}

		protected override bool TryComputeLength(out long length)
		{
			length = _json.Length;
			return true;
		}
	}

	public static class HttpClientJsonExtensions
	{
		private static async Task<TValue?> ReadAsync<TValue>(Task<HttpResponseMessage> request, JsonTypeInfo<TValue>? jsonTypeInfo, JsonSerializerOptions? options, CancellationToken cancellationToken)
		{
			using HttpResponseMessage response = await request.ConfigureAwait(false);
			response.EnsureSuccessStatusCode();
			return jsonTypeInfo != null
				? await response.Content.ReadFromJsonAsync(jsonTypeInfo, cancellationToken).ConfigureAwait(false)
				: await response.Content.ReadFromJsonAsync<TValue>(options, cancellationToken).ConfigureAwait(false);
		}

		// ---- GET ----

		public static Task<TValue?> GetFromJsonAsync<TValue>(this HttpClient client, string? requestUri, JsonTypeInfo<TValue> jsonTypeInfo, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			if (jsonTypeInfo == null) throw new ArgumentNullException("jsonTypeInfo");
			return ReadAsync(client.GetAsync(requestUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken), jsonTypeInfo, null, cancellationToken);
		}

		public static Task<TValue?> GetFromJsonAsync<TValue>(this HttpClient client, Uri? requestUri, JsonTypeInfo<TValue> jsonTypeInfo, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			if (jsonTypeInfo == null) throw new ArgumentNullException("jsonTypeInfo");
			return ReadAsync(client.GetAsync(requestUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken), jsonTypeInfo, null, cancellationToken);
		}

		public static Task<TValue?> GetFromJsonAsync<TValue>(this HttpClient client, string? requestUri, JsonSerializerOptions? options, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return ReadAsync<TValue>(client.GetAsync(requestUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken), null, options, cancellationToken);
		}

		public static Task<TValue?> GetFromJsonAsync<TValue>(this HttpClient client, Uri? requestUri, JsonSerializerOptions? options, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return ReadAsync<TValue>(client.GetAsync(requestUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken), null, options, cancellationToken);
		}

		public static Task<TValue?> GetFromJsonAsync<TValue>(this HttpClient client, string? requestUri, CancellationToken cancellationToken = default)
		{
			return GetFromJsonAsync<TValue>(client, requestUri, (JsonSerializerOptions?)null, cancellationToken);
		}

		public static Task<TValue?> GetFromJsonAsync<TValue>(this HttpClient client, Uri? requestUri, CancellationToken cancellationToken = default)
		{
			return GetFromJsonAsync<TValue>(client, requestUri, (JsonSerializerOptions?)null, cancellationToken);
		}

		// ---- DELETE ----

		public static Task<TValue?> DeleteFromJsonAsync<TValue>(this HttpClient client, string? requestUri, JsonTypeInfo<TValue> jsonTypeInfo, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			if (jsonTypeInfo == null) throw new ArgumentNullException("jsonTypeInfo");
			return ReadAsync(client.DeleteAsync(requestUri, cancellationToken), jsonTypeInfo, null, cancellationToken);
		}

		public static Task<TValue?> DeleteFromJsonAsync<TValue>(this HttpClient client, string? requestUri, JsonSerializerOptions? options, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return ReadAsync<TValue>(client.DeleteAsync(requestUri, cancellationToken), null, options, cancellationToken);
		}

		public static Task<TValue?> DeleteFromJsonAsync<TValue>(this HttpClient client, string? requestUri, CancellationToken cancellationToken = default)
		{
			return DeleteFromJsonAsync<TValue>(client, requestUri, (JsonSerializerOptions?)null, cancellationToken);
		}

		// ---- POST ----

		public static Task<HttpResponseMessage> PostAsJsonAsync<TValue>(this HttpClient client, string? requestUri, TValue value, JsonTypeInfo<TValue> jsonTypeInfo, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return client.PostAsync(requestUri, JsonContent.Create(value, jsonTypeInfo), cancellationToken);
		}

		public static Task<HttpResponseMessage> PostAsJsonAsync<TValue>(this HttpClient client, Uri? requestUri, TValue value, JsonTypeInfo<TValue> jsonTypeInfo, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return client.PostAsync(requestUri, JsonContent.Create(value, jsonTypeInfo), cancellationToken);
		}

		public static Task<HttpResponseMessage> PostAsJsonAsync<TValue>(this HttpClient client, string? requestUri, TValue value, JsonSerializerOptions? options = null, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return client.PostAsync(requestUri, JsonContent.Create(value, null, options), cancellationToken);
		}

		public static Task<HttpResponseMessage> PostAsJsonAsync<TValue>(this HttpClient client, Uri? requestUri, TValue value, JsonSerializerOptions? options = null, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return client.PostAsync(requestUri, JsonContent.Create(value, null, options), cancellationToken);
		}

		public static Task<HttpResponseMessage> PostAsJsonAsync<TValue>(this HttpClient client, string? requestUri, TValue value, CancellationToken cancellationToken)
		{
			return PostAsJsonAsync(client, requestUri, value, (JsonSerializerOptions?)null, cancellationToken);
		}

		// ---- PUT ----

		public static Task<HttpResponseMessage> PutAsJsonAsync<TValue>(this HttpClient client, string? requestUri, TValue value, JsonTypeInfo<TValue> jsonTypeInfo, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return client.PutAsync(requestUri, JsonContent.Create(value, jsonTypeInfo), cancellationToken);
		}

		public static Task<HttpResponseMessage> PutAsJsonAsync<TValue>(this HttpClient client, Uri? requestUri, TValue value, JsonTypeInfo<TValue> jsonTypeInfo, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return client.PutAsync(requestUri, JsonContent.Create(value, jsonTypeInfo), cancellationToken);
		}

		public static Task<HttpResponseMessage> PutAsJsonAsync<TValue>(this HttpClient client, string? requestUri, TValue value, JsonSerializerOptions? options = null, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return client.PutAsync(requestUri, JsonContent.Create(value, null, options), cancellationToken);
		}

		public static Task<HttpResponseMessage> PutAsJsonAsync<TValue>(this HttpClient client, string? requestUri, TValue value, CancellationToken cancellationToken)
		{
			return PutAsJsonAsync(client, requestUri, value, (JsonSerializerOptions?)null, cancellationToken);
		}

		// ---- PATCH ----

		public static Task<HttpResponseMessage> PatchAsJsonAsync<TValue>(this HttpClient client, string? requestUri, TValue value, JsonTypeInfo<TValue> jsonTypeInfo, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return client.PatchAsync(requestUri, JsonContent.Create(value, jsonTypeInfo), cancellationToken);
		}

		public static Task<HttpResponseMessage> PatchAsJsonAsync<TValue>(this HttpClient client, string? requestUri, TValue value, JsonSerializerOptions? options = null, CancellationToken cancellationToken = default)
		{
			if (client == null) throw new ArgumentNullException("client");
			return client.PatchAsync(requestUri, JsonContent.Create(value, null, options), cancellationToken);
		}
	}

	public static class HttpContentJsonExtensions
	{
		private static async Task<byte[]> ReadBytesAsync(HttpContent content, CancellationToken cancellationToken)
		{
			if (content == null) throw new ArgumentNullException("content");

			byte[] bytes = await content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);

			// a UTF-8 byte order mark is no JSON
			if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
			{
				var rest = new byte[bytes.Length - 3];
				Array.Copy(bytes, 3, rest, 0, rest.Length);
				return rest;
			}
			return bytes;
		}

		public static async Task<T?> ReadFromJsonAsync<T>(this HttpContent content, JsonTypeInfo<T> jsonTypeInfo, CancellationToken cancellationToken = default)
		{
			if (jsonTypeInfo == null) throw new ArgumentNullException("jsonTypeInfo");
			byte[] bytes = await ReadBytesAsync(content, cancellationToken).ConfigureAwait(false);
			return JsonSerializer.Deserialize(new ReadOnlySpan<byte>(bytes), jsonTypeInfo);
		}

		public static async Task<T?> ReadFromJsonAsync<T>(this HttpContent content, JsonSerializerOptions? options, CancellationToken cancellationToken = default)
		{
			byte[] bytes = await ReadBytesAsync(content, cancellationToken).ConfigureAwait(false);
			return JsonSerializer.Deserialize<T>(new ReadOnlySpan<byte>(bytes), options ?? JsonContent.s_defaultOptions);
		}

		public static Task<T?> ReadFromJsonAsync<T>(this HttpContent content, CancellationToken cancellationToken = default)
		{
			return ReadFromJsonAsync<T>(content, (JsonSerializerOptions?)null, cancellationToken);
		}

		public static async Task<object?> ReadFromJsonAsync(this HttpContent content, Type type, JsonSerializerOptions? options, CancellationToken cancellationToken = default)
		{
			byte[] bytes = await ReadBytesAsync(content, cancellationToken).ConfigureAwait(false);
			return JsonSerializer.Deserialize(new ReadOnlySpan<byte>(bytes), type, options ?? JsonContent.s_defaultOptions);
		}

		public static Task<object?> ReadFromJsonAsync(this HttpContent content, Type type, CancellationToken cancellationToken = default)
		{
			return ReadFromJsonAsync(content, type, null, cancellationToken);
		}
	}
}
