using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

// A request and its response.
//
// Deviations from ASP.NET Core:
// - A response is kept in memory until the application is done with the request and is sent with its length
//   then (no streaming, no trailers): HttpResponse.HasStarted is false as long as the application runs, and
//   headers can be changed after the body was written.
// - There are no features (HttpContext.Features), no cookies, no forms and uploaded files, no sessions and
//   WebSockets: UseWebSockets + context.WebSockets.AcceptWebSocketAsync (see WebSockets.cs).
// - JSON is read and written with the metadata of a JsonSerializerContext (there is no reflection): the
//   options of the application (ConfigureHttpJsonOptions) need a context that knows the types of the
//   program in their TypeInfoResolverChain.

namespace Microsoft.AspNetCore.Http
{
	/// <summary>Handles a request.</summary>
	public delegate Task RequestDelegate(HttpContext context);

	/// <summary>The numbers of the status codes of HTTP.</summary>
	public static class StatusCodes
	{
		public const int Status100Continue = 100;
		public const int Status101SwitchingProtocols = 101;
		public const int Status200OK = 200;
		public const int Status201Created = 201;
		public const int Status202Accepted = 202;
		public const int Status203NonAuthoritative = 203;
		public const int Status204NoContent = 204;
		public const int Status205ResetContent = 205;
		public const int Status206PartialContent = 206;
		public const int Status300MultipleChoices = 300;
		public const int Status301MovedPermanently = 301;
		public const int Status302Found = 302;
		public const int Status303SeeOther = 303;
		public const int Status304NotModified = 304;
		public const int Status307TemporaryRedirect = 307;
		public const int Status308PermanentRedirect = 308;
		public const int Status400BadRequest = 400;
		public const int Status401Unauthorized = 401;
		public const int Status402PaymentRequired = 402;
		public const int Status403Forbidden = 403;
		public const int Status404NotFound = 404;
		public const int Status405MethodNotAllowed = 405;
		public const int Status406NotAcceptable = 406;
		public const int Status408RequestTimeout = 408;
		public const int Status409Conflict = 409;
		public const int Status410Gone = 410;
		public const int Status411LengthRequired = 411;
		public const int Status412PreconditionFailed = 412;
		public const int Status413PayloadTooLarge = 413;
		public const int Status414UriTooLong = 414;
		public const int Status415UnsupportedMediaType = 415;
		public const int Status416RangeNotSatisfiable = 416;
		public const int Status418ImATeapot = 418;
		public const int Status422UnprocessableEntity = 422;
		public const int Status426UpgradeRequired = 426;
		public const int Status428PreconditionRequired = 428;
		public const int Status429TooManyRequests = 429;
		public const int Status431RequestHeaderFieldsTooLarge = 431;
		public const int Status451UnavailableForLegalReasons = 451;
		public const int Status500InternalServerError = 500;
		public const int Status501NotImplemented = 501;
		public const int Status502BadGateway = 502;
		public const int Status503ServiceUnavailable = 503;
		public const int Status504GatewayTimeout = 504;
		public const int Status505HttpVersionNotsupported = 505;
	}

	/// <summary>The names of the methods of HTTP.</summary>
	public static class HttpMethods
	{
		public static readonly string Connect = "CONNECT";
		public static readonly string Delete = "DELETE";
		public static readonly string Get = "GET";
		public static readonly string Head = "HEAD";
		public static readonly string Options = "OPTIONS";
		public static readonly string Patch = "PATCH";
		public static readonly string Post = "POST";
		public static readonly string Put = "PUT";
		public static readonly string Trace = "TRACE";

		public static bool IsConnect(string method) => string.Equals(method, Connect, StringComparison.OrdinalIgnoreCase);
		public static bool IsDelete(string method) => string.Equals(method, Delete, StringComparison.OrdinalIgnoreCase);
		public static bool IsGet(string method) => string.Equals(method, Get, StringComparison.OrdinalIgnoreCase);
		public static bool IsHead(string method) => string.Equals(method, Head, StringComparison.OrdinalIgnoreCase);
		public static bool IsOptions(string method) => string.Equals(method, Options, StringComparison.OrdinalIgnoreCase);
		public static bool IsPatch(string method) => string.Equals(method, Patch, StringComparison.OrdinalIgnoreCase);
		public static bool IsPost(string method) => string.Equals(method, Post, StringComparison.OrdinalIgnoreCase);
		public static bool IsPut(string method) => string.Equals(method, Put, StringComparison.OrdinalIgnoreCase);
		public static bool IsTrace(string method) => string.Equals(method, Trace, StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>Texts as the simple types handlers and settings are made of: numbers, bools, enums, Guids, times.</summary>
	internal static class SimpleValues
	{
		internal static bool IsSimple(Type type)
		{
			return type == typeof(string) || type == typeof(bool) || type == typeof(char)
				|| type == typeof(byte) || type == typeof(sbyte) || type == typeof(short) || type == typeof(ushort)
				|| type == typeof(int) || type == typeof(uint) || type == typeof(long) || type == typeof(ulong)
				|| type == typeof(float) || type == typeof(double)
				|| type == typeof(Guid) || type == typeof(DateTime) || type == typeof(DateTimeOffset) || type.IsEnum;
		}

		/// <summary>Whether a text of a time says where on earth it is meant: 'Z' or a distance to UTC at its end.</summary>
		private static bool HasOffset(string text)
		{
			text = text.Trim();
			if (text.Length == 0) return false;
			if (text[text.Length - 1] == 'Z' || text[text.Length - 1] == 'z') return true;

			int time = text.IndexOf(':');
			if (time < 0) return false;
			return text.IndexOf('+', time) >= 0 || text.IndexOf('-', time) >= 0;
		}

		internal static bool TryParse(Type type, string text, out object? value)
		{
			value = null;
			CultureInfo culture = CultureInfo.InvariantCulture;

			if (type == typeof(string))
			{
				value = text;
				return true;
			}
			if (type == typeof(int))
			{
				if (!int.TryParse(text, NumberStyles.Integer, culture, out int parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(long))
			{
				if (!long.TryParse(text, NumberStyles.Integer, culture, out long parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(bool))
			{
				if (!bool.TryParse(text, out bool parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(double))
			{
				if (!double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, culture, out double parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(float))
			{
				if (!float.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, culture, out float parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(Guid))
			{
				if (!Guid.TryParse(text, out Guid parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(uint))
			{
				if (!uint.TryParse(text, NumberStyles.Integer, culture, out uint parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(ulong))
			{
				if (!ulong.TryParse(text, NumberStyles.Integer, culture, out ulong parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(short))
			{
				if (!short.TryParse(text, NumberStyles.Integer, culture, out short parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(ushort))
			{
				if (!ushort.TryParse(text, NumberStyles.Integer, culture, out ushort parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(byte))
			{
				if (!byte.TryParse(text, NumberStyles.Integer, culture, out byte parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(sbyte))
			{
				if (!sbyte.TryParse(text, NumberStyles.Integer, culture, out sbyte parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(char))
			{
				if (text.Length != 1) return false;
				value = text[0];
				return true;
			}
			if (type == typeof(DateTimeOffset))
			{
				if (!DateTimeOffset.TryParse(text, out DateTimeOffset parsed)) return false;
				value = parsed;
				return true;
			}
			if (type == typeof(DateTime))
			{
				// like ASP.NET Core: a time that says where it is meant becomes UTC, another one stays as it is written
				if (!DateTimeOffset.TryParse(text, out DateTimeOffset parsed)) return false;
				value = HasOffset(text) ? parsed.UtcDateTime : DateTime.SpecifyKind(parsed.DateTime, DateTimeKind.Unspecified);
				return true;
			}
			if (type.IsEnum)
			{
				return Enum.TryParse(type, text, true, out value) && value != null;
			}
			return false;
		}
	}

	/// <summary>The path of a request: empty or starting with '/', with the escapes of the address resolved.</summary>
	public readonly struct PathString : IEquatable<PathString>
	{
		public static readonly PathString Empty = new PathString(string.Empty);

		public PathString(string? value)
		{
			if (!string.IsNullOrEmpty(value) && value[0] != '/') throw new ArgumentException("The path in 'value' must start with '/'.", "value");
			Value = value;
		}

		public string? Value { get; }
		public bool HasValue => !string.IsNullOrEmpty(Value);

		private static bool IsPathChar(char c)
		{
			if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) return true;
			return "-._~!$&'()*+,;=:@/".IndexOf(c) >= 0;
		}

		private static bool IsHex(char c) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

		/// <summary>The path as it is written in an address: what cannot be in one is escaped.</summary>
		public string ToUriComponent()
		{
			string? value = Value;
			if (string.IsNullOrEmpty(value)) return string.Empty;

			StringBuilder? text = null;
			int i = 0;
			while (i < value.Length)
			{
				char c = value[i];
				bool escape = !IsPathChar(c) && !(c == '%' && i + 2 < value.Length && IsHex(value[i + 1]) && IsHex(value[i + 2]));
				if (!escape)
				{
					if (text != null) text.Append(c);
					++i;
					continue;
				}

				if (text == null) text = new StringBuilder(value.Length + 8).Append(value, 0, i);

				// the characters to escape that follow each other: two of them can be one character
				int start = i;
				while (i < value.Length && !IsPathChar(value[i]) && !(value[i] == '%' && i + 2 < value.Length && IsHex(value[i + 1]) && IsHex(value[i + 2]))) ++i;
				text.Append(Uri.EscapeDataString(value.Substring(start, i - start)));
			}
			return text == null ? value : text.ToString();
		}

		public override string ToString() => ToUriComponent();

		public static PathString FromUriComponent(string uriComponent) => new PathString(UrlText.DecodePath(uriComponent));

		public bool StartsWithSegments(PathString other) => StartsWithSegments(other, StringComparison.OrdinalIgnoreCase, out _);

		public bool StartsWithSegments(PathString other, out PathString remaining) => StartsWithSegments(other, StringComparison.OrdinalIgnoreCase, out remaining);

		public bool StartsWithSegments(PathString other, StringComparison comparisonType) => StartsWithSegments(other, comparisonType, out _);

		public bool StartsWithSegments(PathString other, StringComparison comparisonType, out PathString remaining)
		{
			string value1 = Value ?? string.Empty;
			string value2 = other.Value ?? string.Empty;
			if (value1.StartsWith(value2, comparisonType) && (value1.Length == value2.Length || value1[value2.Length] == '/'))
			{
				remaining = new PathString(value1.Substring(value2.Length));
				return true;
			}
			remaining = Empty;
			return false;
		}

		public PathString Add(PathString other)
		{
			if (HasValue && other.HasValue && Value![Value.Length - 1] == '/') return new PathString(Value + other.Value!.Substring(1));
			return new PathString(Value + other.Value);
		}

		public string Add(QueryString other) => ToUriComponent() + other.ToUriComponent();

		public bool Equals(PathString other) => Equals(other, StringComparison.OrdinalIgnoreCase);

		public bool Equals(PathString other, StringComparison comparisonType)
		{
			if (!HasValue && !other.HasValue) return true;
			return string.Equals(Value, other.Value, comparisonType);
		}

		public override bool Equals(object? obj)
		{
			if (obj == null) return !HasValue;
			return obj is PathString other && Equals(other);
		}

		public override int GetHashCode() => HasValue ? StringComparer.OrdinalIgnoreCase.GetHashCode(Value!) : 0;

		public static bool operator ==(PathString left, PathString right) => left.Equals(right);
		public static bool operator !=(PathString left, PathString right) => !left.Equals(right);
		public static PathString operator +(PathString left, PathString right) => left.Add(right);
		public static string operator +(string left, PathString right) => left + right.ToString();
		public static string operator +(PathString left, string? right) => left.ToString() + right;
		public static string operator +(PathString left, QueryString right) => left.Add(right);

		public static implicit operator PathString(string? s) => new PathString(s);
		public static implicit operator string(PathString path) => path.ToString();
	}

	/// <summary>The part of an address after the path: empty or starting with '?', as it was sent.</summary>
	public readonly struct QueryString : IEquatable<QueryString>
	{
		public static readonly QueryString Empty = new QueryString(string.Empty);

		public QueryString(string? value)
		{
			if (!string.IsNullOrEmpty(value) && value[0] != '?') throw new ArgumentException("The leading '?' must be included for a non-empty query.", "value");
			Value = value;
		}

		public string? Value { get; }
		public bool HasValue => !string.IsNullOrEmpty(Value);

		public string ToUriComponent() => Value ?? string.Empty;
		public override string ToString() => ToUriComponent();

		public static QueryString FromUriComponent(string uriComponent) => string.IsNullOrEmpty(uriComponent) ? Empty : new QueryString(uriComponent);

		public static QueryString Create(string name, string value)
		{
			if (name == null) throw new ArgumentNullException("name");
			return new QueryString("?" + Uri.EscapeDataString(name) + "=" + Uri.EscapeDataString(value ?? string.Empty));
		}

		public QueryString Add(string name, string value)
		{
			if (name == null) throw new ArgumentNullException("name");
			string pair = Uri.EscapeDataString(name) + "=" + Uri.EscapeDataString(value ?? string.Empty);
			if (!HasValue || Value == "?") return new QueryString("?" + pair);
			return new QueryString(Value + "&" + pair);
		}

		public bool Equals(QueryString other) => (!HasValue && !other.HasValue) || string.Equals(Value, other.Value, StringComparison.Ordinal);
		public override bool Equals(object? obj) => obj == null ? !HasValue : obj is QueryString other && Equals(other);
		public override int GetHashCode() => HasValue ? Value!.GetHashCode() : 0;

		public static bool operator ==(QueryString left, QueryString right) => left.Equals(right);
		public static bool operator !=(QueryString left, QueryString right) => !left.Equals(right);
	}

	/// <summary>The host of a request, with its port when the request names one.</summary>
	public readonly struct HostString : IEquatable<HostString>
	{
		public HostString(string value)
		{
			Value = value;
		}

		public HostString(string host, int port)
		{
			if (host == null) throw new ArgumentNullException("host");
			if (port <= 0) throw new ArgumentOutOfRangeException("port");
			if (host.IndexOf(':') >= 0 && host[0] != '[') host = "[" + host + "]";
			Value = host + ":" + port.ToString(CultureInfo.InvariantCulture);
		}

		public string Value { get; }
		public bool HasValue => !string.IsNullOrEmpty(Value);

		private int PortSeparator()
		{
			string value = Value;
			if (string.IsNullOrEmpty(value)) return -1;

			int colon = value.LastIndexOf(':');
			if (colon < 0) return -1;
			if (value[0] == '[') return value.IndexOf(']') == colon - 1 ? colon : -1;
			return value.IndexOf(':') == colon ? colon : -1;
		}

		public string Host
		{
			get
			{
				int colon = PortSeparator();
				return colon < 0 ? Value ?? string.Empty : Value.Substring(0, colon);
			}
		}

		public int? Port
		{
			get
			{
				int colon = PortSeparator();
				if (colon >= 0 && int.TryParse(Value.Substring(colon + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int port)) return port;
				return null;
			}
		}

		public string ToUriComponent() => Value ?? string.Empty;
		public override string ToString() => ToUriComponent();

		public bool Equals(HostString other) => (!HasValue && !other.HasValue) || string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);
		public override bool Equals(object? obj) => obj == null ? !HasValue : obj is HostString other && Equals(other);
		public override int GetHashCode() => HasValue ? StringComparer.OrdinalIgnoreCase.GetHashCode(Value) : 0;

		public static bool operator ==(HostString left, HostString right) => left.Equals(right);
		public static bool operator !=(HostString left, HostString right) => !left.Equals(right);
	}

	/// <summary>The escapes of addresses.</summary>
	internal static class UrlText
	{
		private static int Hex(char c)
		{
			if (c >= '0' && c <= '9') return c - '0';
			if (c >= 'a' && c <= 'f') return c - 'a' + 10;
			if (c >= 'A' && c <= 'F') return c - 'A' + 10;
			return -1;
		}

		/// <summary>
		/// Resolves the escapes of a path ("%20" is a space; the bytes are UTF-8). Like ASP.NET Core, an
		/// escaped '/' stays as it is: it is no end of a part of the path.
		/// </summary>
		internal static string DecodePath(string path) => Decode(path, false, true);

		/// <summary>Resolves the escapes of a name or a value of a query, where '+' is a space.</summary>
		internal static string DecodeQuery(string text) => Decode(text, true, false);

		private static string Decode(string text, bool plusIsSpace, bool keepSlash)
		{
			if (text.IndexOf('%') < 0 && (!plusIsSpace || text.IndexOf('+') < 0)) return text;

			var bytes = new byte[text.Length * 3];
			int count = 0;
			int i = 0;
			while (i < text.Length)
			{
				char c = text[i];
				if (c == '%' && i + 2 < text.Length && Hex(text[i + 1]) >= 0 && Hex(text[i + 2]) >= 0)
				{
					int value = Hex(text[i + 1]) * 16 + Hex(text[i + 2]);
					if (keepSlash && value == '/')
					{
						bytes[count++] = (byte)'%';
						bytes[count++] = (byte)text[i + 1];
						bytes[count++] = (byte)text[i + 2];
					}
					else
					{
						bytes[count++] = (byte)value;
					}
					i += 3;
				}
				else if (c == '+' && plusIsSpace)
				{
					bytes[count++] = (byte)' ';
					++i;
				}
				else if (c < 0x80)
				{
					bytes[count++] = (byte)c;
					++i;
				}
				else
				{
					int length = char.IsHighSurrogate(c) && i + 1 < text.Length ? 2 : 1;
					count += Encoding.UTF8.GetBytes(text, i, length, bytes, count);
					i += length;
				}
			}
			return Encoding.UTF8.GetString(bytes, 0, count);
		}
	}

	/// <summary>The headers of a request or a response. A header that is not there is no values, not an error.</summary>
	public interface IHeaderDictionary : IDictionary<string, StringValues>
	{
		new StringValues this[string key] { get; set; }

		/// <summary>The Content-Length header as a number.</summary>
		long? ContentLength { get; set; }

		StringValues Accept { get; set; }
		StringValues Allow { get; set; }
		StringValues Authorization { get; set; }
		StringValues CacheControl { get; set; }
		StringValues ContentType { get; set; }
		StringValues Host { get; set; }
		StringValues Location { get; set; }
		StringValues Origin { get; set; }
		StringValues UserAgent { get; set; }
		StringValues WWWAuthenticate { get; set; }
	}

	public class HeaderDictionary : IHeaderDictionary
	{
		private readonly Dictionary<string, StringValues> _headers = new Dictionary<string, StringValues>(StringComparer.OrdinalIgnoreCase);

		public StringValues this[string key]
		{
			get
			{
				if (key == null) throw new ArgumentNullException("key");
				return _headers.TryGetValue(key, out StringValues values) ? values : StringValues.Empty;
			}
			set
			{
				if (key == null) throw new ArgumentNullException("key");
				if (value.Count == 0) _headers.Remove(key);
				else _headers[key] = value;
			}
		}

		StringValues IDictionary<string, StringValues>.this[string key]
		{
			get
			{
				if (!_headers.TryGetValue(key, out StringValues values)) throw new KeyNotFoundException("The given key '" + key + "' was not present in the dictionary.");
				return values;
			}
			set => this[key] = value;
		}

		public long? ContentLength
		{
			get
			{
				StringValues values = this["Content-Length"];
				if (values.Count == 1 && long.TryParse(values[0], NumberStyles.None, CultureInfo.InvariantCulture, out long length)) return length;
				return null;
			}
			set
			{
				if (value.HasValue) _headers["Content-Length"] = value.Value.ToString(CultureInfo.InvariantCulture);
				else _headers.Remove("Content-Length");
			}
		}

		public StringValues Accept { get => this["Accept"]; set => this["Accept"] = value; }
		public StringValues Allow { get => this["Allow"]; set => this["Allow"] = value; }
		public StringValues Authorization { get => this["Authorization"]; set => this["Authorization"] = value; }
		public StringValues CacheControl { get => this["Cache-Control"]; set => this["Cache-Control"] = value; }
		public StringValues ContentType { get => this["Content-Type"]; set => this["Content-Type"] = value; }
		public StringValues Host { get => this["Host"]; set => this["Host"] = value; }
		public StringValues Location { get => this["Location"]; set => this["Location"] = value; }
		public StringValues Origin { get => this["Origin"]; set => this["Origin"] = value; }
		public StringValues UserAgent { get => this["User-Agent"]; set => this["User-Agent"] = value; }
		public StringValues WWWAuthenticate { get => this["WWW-Authenticate"]; set => this["WWW-Authenticate"] = value; }

		public int Count => _headers.Count;
		public bool IsReadOnly => false;
		public ICollection<string> Keys => _headers.Keys;
		public ICollection<StringValues> Values => _headers.Values;

		public void Add(string key, StringValues value)
		{
			if (key == null) throw new ArgumentNullException("key");
			_headers.Add(key, value);
		}

		public void Add(KeyValuePair<string, StringValues> item) => Add(item.Key, item.Value);
		public void Clear() => _headers.Clear();
		public bool ContainsKey(string key) => _headers.ContainsKey(key);
		public bool Contains(KeyValuePair<string, StringValues> item) => _headers.TryGetValue(item.Key, out StringValues values) && values.Equals(item.Value);
		public bool Remove(string key) => _headers.Remove(key);
		public bool Remove(KeyValuePair<string, StringValues> item) => Contains(item) && _headers.Remove(item.Key);
		public bool TryGetValue(string key, out StringValues value) => _headers.TryGetValue(key, out value);

		public void CopyTo(KeyValuePair<string, StringValues>[] array, int arrayIndex)
		{
			foreach (KeyValuePair<string, StringValues> pair in _headers) array[arrayIndex++] = pair;
		}

		public IEnumerator<KeyValuePair<string, StringValues>> GetEnumerator() => _headers.GetEnumerator();
		IEnumerator IEnumerable.GetEnumerator() => _headers.GetEnumerator();
	}

	public static class HeaderDictionaryExtensions
	{
		/// <summary>Adds a value to the ones a header has.</summary>
		public static void Append(this IHeaderDictionary headers, string key, StringValues value)
		{
			if (headers == null) throw new ArgumentNullException("headers");
			if (key == null) throw new ArgumentNullException("key");
			if (value.Count == 0) return;
			headers[key] = StringValues.Concat(headers[key], value);
		}
	}

	/// <summary>The names and values of the query of a request. A name that is not there is no values.</summary>
	public interface IQueryCollection : IEnumerable<KeyValuePair<string, StringValues>>
	{
		int Count { get; }
		ICollection<string> Keys { get; }
		StringValues this[string key] { get; }
		bool ContainsKey(string key);
		bool TryGetValue(string key, out StringValues value);
	}

	public class QueryCollection : IQueryCollection
	{
		public static readonly QueryCollection Empty = new QueryCollection();

		private readonly Dictionary<string, StringValues> _values;

		public QueryCollection()
		{
			_values = new Dictionary<string, StringValues>(StringComparer.OrdinalIgnoreCase);
		}

		public QueryCollection(Dictionary<string, StringValues> store)
		{
			_values = store ?? throw new ArgumentNullException("store");
		}

		/// <summary>The names and values of a query ("?a=1&amp;b=2"), with their escapes resolved.</summary>
		internal static QueryCollection Parse(string? query)
		{
			var values = new Dictionary<string, StringValues>(StringComparer.OrdinalIgnoreCase);
			if (string.IsNullOrEmpty(query) || query == "?") return new QueryCollection(values);

			int start = query[0] == '?' ? 1 : 0;
			while (start < query.Length)
			{
				int end = query.IndexOf('&', start);
				if (end < 0) end = query.Length;

				if (end > start)
				{
					int equals = query.IndexOf('=', start, end - start);
					string name = UrlText.DecodeQuery(equals < 0 ? query.Substring(start, end - start) : query.Substring(start, equals - start));
					string value = equals < 0 ? string.Empty : UrlText.DecodeQuery(query.Substring(equals + 1, end - equals - 1));
					values[name] = values.TryGetValue(name, out StringValues known) ? StringValues.Concat(known, value) : new StringValues(value);
				}
				start = end + 1;
			}
			return new QueryCollection(values);
		}

		public int Count => _values.Count;
		public ICollection<string> Keys => _values.Keys;
		public StringValues this[string key] => _values.TryGetValue(key, out StringValues values) ? values : StringValues.Empty;
		public bool ContainsKey(string key) => _values.ContainsKey(key);
		public bool TryGetValue(string key, out StringValues value) => _values.TryGetValue(key, out value);
		public IEnumerator<KeyValuePair<string, StringValues>> GetEnumerator() => _values.GetEnumerator();
		IEnumerator IEnumerable.GetEnumerator() => _values.GetEnumerator();
	}

	/// <summary>The two ends of the connection a request came over.</summary>
	public abstract class ConnectionInfo
	{
		public abstract string Id { get; set; }
		public abstract IPAddress? RemoteIpAddress { get; set; }
		public abstract int RemotePort { get; set; }
		public abstract IPAddress? LocalIpAddress { get; set; }
		public abstract int LocalPort { get; set; }
	}

	internal sealed class DefaultConnectionInfo : ConnectionInfo
	{
		public override string Id { get; set; } = string.Empty;
		public override IPAddress? RemoteIpAddress { get; set; }
		public override int RemotePort { get; set; }
		public override IPAddress? LocalIpAddress { get; set; }
		public override int LocalPort { get; set; }
	}

	/// <summary>A request, its response and what belongs to both.</summary>
	public abstract class HttpContext
	{
		public abstract HttpRequest Request { get; }
		public abstract HttpResponse Response { get; }
		public abstract ConnectionInfo Connection { get; }

		/// <summary>Who sent the request; nobody until the authentication of the application has looked at it.</summary>
		public abstract ClaimsPrincipal User { get; set; }

		/// <summary>Whatever the parts of the application want to tell each other about the request.</summary>
		public abstract IDictionary<object, object?> Items { get; set; }

		/// <summary>The services of the request: the ones of the application and the scoped ones of this request.</summary>
		public abstract IServiceProvider RequestServices { get; set; }

		/// <summary>Cancelled when the application stops.</summary>
		public abstract CancellationToken RequestAborted { get; set; }

		public abstract string TraceIdentifier { get; set; }

		/// <summary>WebSocket upgrades of the request.</summary>
		public abstract WebSocketManager WebSockets { get; }

		public abstract void Abort();
	}

	public abstract class HttpRequest
	{
		public abstract HttpContext HttpContext { get; }
		public abstract string Method { get; set; }
		public abstract string Scheme { get; set; }
		public abstract bool IsHttps { get; set; }
		public abstract HostString Host { get; set; }
		public abstract PathString PathBase { get; set; }
		public abstract PathString Path { get; set; }
		public abstract QueryString QueryString { get; set; }
		public abstract IQueryCollection Query { get; set; }
		public abstract string Protocol { get; set; }
		public abstract IHeaderDictionary Headers { get; }
		public abstract long? ContentLength { get; set; }
		public abstract string? ContentType { get; set; }
		public abstract Stream Body { get; set; }

		/// <summary>The values of the parts of the route the request matched.</summary>
		public abstract RouteValueDictionary RouteValues { get; set; }

		/// <summary>Deviation from ASP.NET Core: always false; forms are not read.</summary>
		public virtual bool HasFormContentType => false;
	}

	public abstract class HttpResponse
	{
		public abstract HttpContext HttpContext { get; }
		public abstract int StatusCode { get; set; }
		public abstract IHeaderDictionary Headers { get; }
		public abstract Stream Body { get; set; }
		public abstract long? ContentLength { get; set; }
		public abstract string? ContentType { get; set; }

		/// <summary>Whether the head of the response has been sent (see the top of this file).</summary>
		public abstract bool HasStarted { get; }

		/// <summary>A function to call just before the response is sent.</summary>
		public abstract void OnStarting(Func<Task> callback);

		/// <summary>A function to call after the response was sent.</summary>
		public abstract void OnCompleted(Func<Task> callback);

		public virtual void Redirect(string location) => Redirect(location, false);

		public abstract void Redirect(string location, bool permanent);
	}

	internal sealed class DefaultHttpRequest : HttpRequest
	{
		private readonly DefaultHttpContext _context;
		private readonly HeaderDictionary _headers = new HeaderDictionary();
		private IQueryCollection? _query;
		private QueryString _queryString;

		internal DefaultHttpRequest(DefaultHttpContext context)
		{
			_context = context;
		}

		public override HttpContext HttpContext => _context;
		public override string Method { get; set; } = "GET";
		public override string Scheme { get; set; } = "http";
		public override bool IsHttps { get; set; }
		public override HostString Host { get; set; }
		public override PathString PathBase { get; set; }
		public override PathString Path { get; set; }
		public override string Protocol { get; set; } = "HTTP/1.1";
		public override IHeaderDictionary Headers => _headers;
		public override Stream Body { get; set; } = Stream.Null;
		public override RouteValueDictionary RouteValues { get; set; } = new RouteValueDictionary();

		public override QueryString QueryString
		{
			get => _queryString;
			set
			{
				_queryString = value;
				_query = null;
			}
		}

		public override IQueryCollection Query
		{
			get
			{
				if (_query == null) _query = QueryCollection.Parse(_queryString.Value);
				return _query;
			}
			set => _query = value;
		}

		public override long? ContentLength
		{
			get => _headers.ContentLength;
			set => _headers.ContentLength = value;
		}

		public override string? ContentType
		{
			get => _headers["Content-Type"];
			set => _headers["Content-Type"] = value;
		}

		/// <summary>Whether the request has a body to read: it says how long it is, or that it comes in chunks.</summary>
		internal bool CanHaveBody { get; set; }
	}

	internal sealed class DefaultHttpResponse : HttpResponse
	{
		private readonly DefaultHttpContext _context;
		private HeaderDictionary _headers = new HeaderDictionary();
		private List<Func<Task>>? _onStarting;
		private List<Func<Task>>? _onCompleted;
		private bool _started;

		internal DefaultHttpResponse(DefaultHttpContext context)
		{
			_context = context;
			Buffer = new MemoryStream();
			Body = Buffer;
		}

		/// <summary>What the application wrote, when it did not put another stream in the place of the body.</summary>
		internal MemoryStream Buffer { get; private set; }

		public override HttpContext HttpContext => _context;
		public override int StatusCode { get; set; } = 200;
		public override IHeaderDictionary Headers => _headers;
		public override Stream Body { get; set; }
		public override bool HasStarted => _started;

		public override long? ContentLength
		{
			get => _headers.ContentLength;
			set => _headers.ContentLength = value;
		}

		public override string? ContentType
		{
			get => _headers["Content-Type"];
			set => _headers["Content-Type"] = value;
		}

		public override void OnStarting(Func<Task> callback)
		{
			if (callback == null) throw new ArgumentNullException("callback");
			if (_started) throw new InvalidOperationException("OnStarting cannot be set because the response has already started.");
			if (_onStarting == null) _onStarting = new List<Func<Task>>();
			_onStarting.Add(callback);
		}

		public override void OnCompleted(Func<Task> callback)
		{
			if (callback == null) throw new ArgumentNullException("callback");
			if (_onCompleted == null) _onCompleted = new List<Func<Task>>();
			_onCompleted.Add(callback);
		}

		public override void Redirect(string location, bool permanent)
		{
			if (location == null) throw new ArgumentNullException("location");
			StatusCode = permanent ? 301 : 302;
			_headers["Location"] = location;
		}

		/// <summary>The response as if the application had done nothing: for the answer to an error.</summary>
		internal void Reset()
		{
			StatusCode = 200;
			_headers = new HeaderDictionary();
			_onStarting = null;
			Buffer = new MemoryStream();
			Body = Buffer;
		}

		/// <summary>The response is about to be sent: the last chance to change it, the last added function first.</summary>
		internal async Task StartAsync()
		{
			List<Func<Task>>? callbacks = _onStarting;
			_onStarting = null;
			if (callbacks != null)
			{
				for (int i = callbacks.Count - 1; i >= 0; --i) await callbacks[i]().ConfigureAwait(false);
			}
			_started = true;
		}

		internal async Task CompletedAsync()
		{
			List<Func<Task>>? callbacks = _onCompleted;
			_onCompleted = null;
			if (callbacks != null)
			{
				for (int i = callbacks.Count - 1; i >= 0; --i) await callbacks[i]().ConfigureAwait(false);
			}
		}
	}

	/// <summary>A request and its response in memory: what the server makes for a request it received.</summary>
	public sealed class DefaultHttpContext : HttpContext
	{
		private readonly DefaultHttpRequest _request;
		private readonly DefaultHttpResponse _response;
		private readonly DefaultConnectionInfo _connection = new DefaultConnectionInfo();
		private ClaimsPrincipal? _user;
		private IDictionary<object, object?>? _items;
		private IServiceProvider? _services;

		public DefaultHttpContext()
		{
			_request = new DefaultHttpRequest(this);
			_response = new DefaultHttpResponse(this);
		}

		internal DefaultHttpRequest DefaultRequest => _request;
		internal DefaultHttpResponse DefaultResponse => _response;

		/// <summary>The endpoint the routing of the application found for the request.</summary>
		internal Endpoint? Endpoint;

		/// <summary>What the authentication of the application found out about the request (an AuthenticateResult).</summary>
		internal object? Authentication;

		/// <summary>The HttpListenerContext of the request; set by the host so WebSockets can upgrade.</summary>
		internal System.Net.HttpListenerContext? ListenerContext;

		internal WebSocketManager? _webSocketManager;
		internal bool WebSocketsEnabled;
		internal bool WebSocketAccepted;

		public override HttpRequest Request => _request;
		public override HttpResponse Response => _response;
		public override ConnectionInfo Connection => _connection;
		public override CancellationToken RequestAborted { get; set; }
		public override string TraceIdentifier { get; set; } = string.Empty;

		public override ClaimsPrincipal User
		{
			get
			{
				if (_user == null) _user = new ClaimsPrincipal(new ClaimsIdentity());
				return _user;
			}
			set => _user = value;
		}

		public override IDictionary<object, object?> Items
		{
			get
			{
				if (_items == null) _items = new Dictionary<object, object?>();
				return _items;
			}
			set => _items = value;
		}

		public override IServiceProvider RequestServices
		{
			get => _services ?? EmptyServices.Instance;
			set => _services = value;
		}

		public override WebSocketManager WebSockets
		{
			get
			{
				if (_webSocketManager == null) _webSocketManager = new WebSocketManager(this);
				return _webSocketManager;
			}
		}

		public override void Abort()
		{
			Aborted = true;
		}

		internal bool Aborted { get; private set; }
	}

	internal sealed class EmptyServices : IServiceProvider
	{
		internal static readonly EmptyServices Instance = new EmptyServices();

		public object? GetService(Type serviceType) => null;
	}

	public static class EndpointHttpContextExtensions
	{
		/// <summary>The endpoint the request is for; null when the address is none of the application.</summary>
		public static Endpoint? GetEndpoint(this HttpContext context)
		{
			if (context == null) throw new ArgumentNullException("context");
			return (context as DefaultHttpContext)?.Endpoint;
		}

		public static void SetEndpoint(this HttpContext context, Endpoint? endpoint)
		{
			if (context == null) throw new ArgumentNullException("context");
			if (context is DefaultHttpContext known) known.Endpoint = endpoint;
		}
	}

	public static class HttpResponseWritingExtensions
	{
		/// <summary>Writes a text to the body of a response, as UTF-8.</summary>
		public static Task WriteAsync(this HttpResponse response, string text, CancellationToken cancellationToken = default)
		{
			return WriteAsync(response, text, Encoding.UTF8, cancellationToken);
		}

		public static Task WriteAsync(this HttpResponse response, string text, Encoding encoding, CancellationToken cancellationToken = default)
		{
			if (response == null) throw new ArgumentNullException("response");
			if (text == null) throw new ArgumentNullException("text");
			if (encoding == null) throw new ArgumentNullException("encoding");

			byte[] bytes = encoding.GetBytes(text);
			return response.Body.WriteAsync(bytes, 0, bytes.Length, cancellationToken);
		}
	}

	/// <summary>JSON in requests and responses.</summary>
	internal static class HttpJson
	{
		internal const string ContentType = "application/json; charset=utf-8";

		private static readonly JsonOptions s_default = new JsonOptions();

		/// <summary>The JSON options of the application a request belongs to.</summary>
		internal static JsonSerializerOptions Options(HttpContext context)
		{
			var options = context.RequestServices.GetService(typeof(IOptions<JsonOptions>)) as IOptions<JsonOptions>;
			return (options != null ? options.Value : s_default).SerializerOptions;
		}

		/// <summary>The type of the content without what follows it ("application/json; charset=utf-8" is "application/json").</summary>
		internal static string MediaType(string? contentType)
		{
			if (contentType == null) return string.Empty;
			int end = contentType.IndexOf(';');
			return (end < 0 ? contentType : contentType.Substring(0, end)).Trim();
		}

		internal static bool IsJson(string? contentType)
		{
			string type = MediaType(contentType);
			if (type.Length == 0) return false;
			if (string.Equals(type, "application/json", StringComparison.OrdinalIgnoreCase)) return true;
			return type.StartsWith("application/", StringComparison.OrdinalIgnoreCase) && type.EndsWith("+json", StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>The encoding a content type names ("charset=..."); null when it names none that is known.</summary>
		internal static Encoding? Charset(string? contentType)
		{
			if (contentType == null) return null;

			int at = contentType.IndexOf("charset=", StringComparison.OrdinalIgnoreCase);
			if (at < 0) return null;

			string name = contentType.Substring(at + 8);
			int end = name.IndexOf(';');
			if (end >= 0) name = name.Substring(0, end);
			name = name.Trim().Trim('"');

			if (string.Equals(name, "utf-8", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "utf8", StringComparison.OrdinalIgnoreCase)) return Encoding.UTF8;
			if (string.Equals(name, "utf-16", StringComparison.OrdinalIgnoreCase)) return Encoding.Unicode;
			if (string.Equals(name, "us-ascii", StringComparison.OrdinalIgnoreCase)) return Encoding.ASCII;
			if (string.Equals(name, "iso-8859-1", StringComparison.OrdinalIgnoreCase)) return Encoding.Latin1;
			return null;
		}

		/// <summary>The whole body of a request.</summary>
		internal static async Task<byte[]> ReadBodyAsync(HttpRequest request, CancellationToken cancellationToken)
		{
			var body = new MemoryStream();
			var buffer = new byte[8192];
			for (;;)
			{
				int read = await request.Body.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false);
				if (read <= 0) break;
				body.Write(buffer, 0, read);
			}

			byte[] bytes = body.ToArray();
			Encoding? encoding = Charset(request.ContentType);
			if (encoding != null && encoding != Encoding.UTF8) bytes = Encoding.UTF8.GetBytes(encoding.GetString(bytes));
			return bytes;
		}

		/// <summary>Writes a value as JSON, as what the value is (not as what the program declares it to be).</summary>
		internal static Task WriteAsync(HttpContext context, object? value, string? contentType)
		{
			JsonSerializerOptions options = Options(context);
			byte[] json = value == null ? Encoding.UTF8.GetBytes("null") : JsonSerializer.SerializeToUtf8Bytes(value, options.GetTypeInfo(value.GetType()));
			context.Response.ContentType = contentType ?? ContentType;
			return context.Response.Body.WriteAsync(json, 0, json.Length);
		}
	}

	public static class HttpResponseJsonExtensions
	{
		/// <summary>Writes a value as JSON with the options of the application, and says so in the Content-Type.</summary>
		public static Task WriteAsJsonAsync<TValue>(this HttpResponse response, TValue value, CancellationToken cancellationToken = default)
		{
			return WriteAsJsonAsync(response, value, (JsonSerializerOptions?)null, null, cancellationToken);
		}

		public static Task WriteAsJsonAsync<TValue>(this HttpResponse response, TValue value, JsonSerializerOptions? options, CancellationToken cancellationToken = default)
		{
			return WriteAsJsonAsync(response, value, options, null, cancellationToken);
		}

		public static Task WriteAsJsonAsync<TValue>(this HttpResponse response, TValue value, JsonSerializerOptions? options, string? contentType, CancellationToken cancellationToken = default)
		{
			if (response == null) throw new ArgumentNullException("response");

			options = options ?? HttpJson.Options(response.HttpContext);
			Type type = typeof(TValue) == typeof(object) && value != null ? value.GetType() : typeof(TValue);
			byte[] json = JsonSerializer.SerializeToUtf8Bytes(value, options.GetTypeInfo(type));
			response.ContentType = contentType ?? HttpJson.ContentType;
			return response.Body.WriteAsync(json, 0, json.Length, cancellationToken);
		}

		public static Task WriteAsJsonAsync<TValue>(this HttpResponse response, TValue value, JsonTypeInfo<TValue> jsonTypeInfo, string? contentType = null, CancellationToken cancellationToken = default)
		{
			if (response == null) throw new ArgumentNullException("response");
			if (jsonTypeInfo == null) throw new ArgumentNullException("jsonTypeInfo");

			byte[] json = JsonSerializer.SerializeToUtf8Bytes(value, jsonTypeInfo);
			response.ContentType = contentType ?? HttpJson.ContentType;
			return response.Body.WriteAsync(json, 0, json.Length, cancellationToken);
		}

		public static Task WriteAsJsonAsync(this HttpResponse response, object? value, Type type, CancellationToken cancellationToken = default)
		{
			return WriteAsJsonAsync(response, value, type, null, null, cancellationToken);
		}

		public static Task WriteAsJsonAsync(this HttpResponse response, object? value, Type type, JsonSerializerOptions? options, string? contentType, CancellationToken cancellationToken = default)
		{
			if (response == null) throw new ArgumentNullException("response");
			if (type == null) throw new ArgumentNullException("type");

			options = options ?? HttpJson.Options(response.HttpContext);
			byte[] json = JsonSerializer.SerializeToUtf8Bytes(value, options.GetTypeInfo(type));
			response.ContentType = contentType ?? HttpJson.ContentType;
			return response.Body.WriteAsync(json, 0, json.Length, cancellationToken);
		}
	}

	public static class HttpRequestJsonExtensions
	{
		/// <summary>Whether the request says that its body is JSON.</summary>
		public static bool HasJsonContentType(this HttpRequest request)
		{
			if (request == null) throw new ArgumentNullException("request");
			return HttpJson.IsJson(request.ContentType);
		}

		private static void CheckJson(HttpRequest request)
		{
			if (request == null) throw new ArgumentNullException("request");
			if (!HttpJson.IsJson(request.ContentType))
			{
				throw new InvalidOperationException("Unable to read the request as JSON because the request content type '" + request.ContentType + "' is not a known JSON content type.");
			}
		}

		/// <summary>The body of a request as an object, with the options of the application. JsonException for a body that is not the JSON of one.</summary>
		public static ValueTask<TValue?> ReadFromJsonAsync<TValue>(this HttpRequest request, CancellationToken cancellationToken = default)
		{
			return ReadFromJsonAsync<TValue>(request, (JsonSerializerOptions?)null, cancellationToken);
		}

		public static async ValueTask<TValue?> ReadFromJsonAsync<TValue>(this HttpRequest request, JsonSerializerOptions? options, CancellationToken cancellationToken = default)
		{
			CheckJson(request);
			options = options ?? HttpJson.Options(request.HttpContext);
			byte[] body = await HttpJson.ReadBodyAsync(request, cancellationToken).ConfigureAwait(false);
			return (TValue?)JsonSerializer.Deserialize(new ReadOnlySpan<byte>(body), options.GetTypeInfo(typeof(TValue)));
		}

		public static async ValueTask<TValue?> ReadFromJsonAsync<TValue>(this HttpRequest request, JsonTypeInfo<TValue> jsonTypeInfo, CancellationToken cancellationToken = default)
		{
			CheckJson(request);
			if (jsonTypeInfo == null) throw new ArgumentNullException("jsonTypeInfo");
			byte[] body = await HttpJson.ReadBodyAsync(request, cancellationToken).ConfigureAwait(false);
			return JsonSerializer.Deserialize(new ReadOnlySpan<byte>(body), jsonTypeInfo);
		}

		public static async ValueTask<object?> ReadFromJsonAsync(this HttpRequest request, Type type, CancellationToken cancellationToken = default)
		{
			CheckJson(request);
			if (type == null) throw new ArgumentNullException("type");
			byte[] body = await HttpJson.ReadBodyAsync(request, cancellationToken).ConfigureAwait(false);
			return JsonSerializer.Deserialize(new ReadOnlySpan<byte>(body), HttpJson.Options(request.HttpContext).GetTypeInfo(type));
		}
	}
}

namespace Microsoft.AspNetCore.Http.Json
{
	/// <summary>How the application reads and writes JSON (see ConfigureHttpJsonOptions).</summary>
	public class JsonOptions
	{
		/// <summary>The options of the web: camel case names, names compared without case, numbers also read from texts.</summary>
		public JsonSerializerOptions SerializerOptions { get; } = new JsonSerializerOptions(JsonSerializerDefaults.Web);
	}
}
