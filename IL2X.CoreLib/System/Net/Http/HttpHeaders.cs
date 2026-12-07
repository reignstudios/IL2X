using System.Collections;
using System.Collections.Generic;
using System.Text;

// The headers of the messages of HttpClient.
//
// Deviation from .NET: headers are names with texts. Of the many typed properties of .NET (Accept,
// CacheControl, Authorization, ...) only a few are here; every header can be read and set by its name with
// Add, TryAddWithoutValidation, GetValues and TryGetValues. Values are not parsed or checked for the header
// they are for.

namespace System.Net.Http.Headers
{
	/// <summary>A media type with an optional character set, like "text/html; charset=utf-8".</summary>
	public class MediaTypeHeaderValue
	{
		private string _mediaType;
		private string? _charSet;
		private string _parameters = string.Empty;

		public MediaTypeHeaderValue(string mediaType) : this(mediaType, null)
		{
		}

		public MediaTypeHeaderValue(string mediaType, string? charSet)
		{
			if (string.IsNullOrEmpty(mediaType)) throw new ArgumentException("The value cannot be null or empty.", "mediaType");
			if (mediaType.IndexOf('/') <= 0 || mediaType.IndexOf(';') >= 0 || mediaType.IndexOf(' ') >= 0)
			{
				throw new FormatException("The format of value '" + mediaType + "' is invalid.");
			}
			_mediaType = mediaType;
			_charSet = charSet;
		}

		public string? MediaType
		{
			get => _mediaType;
			set
			{
				if (string.IsNullOrEmpty(value)) throw new ArgumentException("The value cannot be null or empty.", "value");
				_mediaType = value!;
			}
		}

		public string? CharSet
		{
			get => _charSet;
			set => _charSet = string.IsNullOrEmpty(value) ? null : value;
		}

		public static MediaTypeHeaderValue Parse(string? input)
		{
			MediaTypeHeaderValue? result;
			if (!TryParse(input, out result)) throw new FormatException("The format of value '" + input + "' is invalid.");
			return result!;
		}

		public static bool TryParse(string? input, out MediaTypeHeaderValue? parsedValue)
		{
			parsedValue = null;
			if (string.IsNullOrEmpty(input)) return false;

			int end = input!.IndexOf(';');
			string mediaType = (end < 0 ? input : input.Substring(0, end)).Trim();
			if (mediaType.IndexOf('/') <= 0 || mediaType.IndexOf(' ') >= 0) return false;

			var value = new MediaTypeHeaderValue(mediaType);
			value._charSet = HttpWire.GetParameter(input, "charset");

			// what else the header has is kept as it is
			if (end >= 0)
			{
				var other = new StringBuilder();
				string[] parts = input.Substring(end + 1).Split(';');
				for (int i = 0; i != parts.Length; ++i)
				{
					string part = parts[i].Trim();
					if (part.Length == 0 || part.StartsWith("charset=", StringComparison.OrdinalIgnoreCase)) continue;
					other.Append("; ").Append(part);
				}
				value._parameters = other.ToString();
			}

			parsedValue = value;
			return true;
		}

		public override string ToString()
		{
			return _charSet == null ? _mediaType + _parameters : _mediaType + "; charset=" + _charSet + _parameters;
		}

		public override bool Equals(object? obj)
		{
			var other = obj as MediaTypeHeaderValue;
			return other != null && string.Equals(ToString(), other.ToString(), StringComparison.OrdinalIgnoreCase);
		}

		public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(ToString());
	}

	/// <summary>Headers: names, each with one or more values. See the top of this file.</summary>
	/// <summary>The value of an Authorization header: a scheme and what it needs ("Bearer eyJ...").</summary>
	public class AuthenticationHeaderValue
	{
		public AuthenticationHeaderValue(string scheme) : this(scheme, null)
		{
		}

		public AuthenticationHeaderValue(string scheme, string? parameter)
		{
			if (string.IsNullOrEmpty(scheme)) throw new ArgumentException("The value cannot be null or empty.", "scheme");
			if (!WebHeaderCollection.IsValidName(scheme)) throw new FormatException("The format of value '" + scheme + "' is invalid.");
			if (parameter != null && (parameter.Contains('\r') || parameter.Contains('\n'))) throw new FormatException("New-line characters are not allowed in header values.");

			Scheme = scheme;
			Parameter = parameter;
		}

		public string Scheme { get; }
		public string? Parameter { get; }

		public static AuthenticationHeaderValue Parse(string? input)
		{
			AuthenticationHeaderValue? result;
			if (!TryParse(input, out result)) throw new FormatException("The format of value '" + input + "' is invalid.");
			return result!;
		}

		public static bool TryParse(string? input, out AuthenticationHeaderValue? parsedValue)
		{
			parsedValue = null;
			if (input == null) return false;

			string text = input.Trim();
			int space = text.IndexOf(' ');
			string scheme = space < 0 ? text : text.Substring(0, space);
			if (scheme.Length == 0 || !WebHeaderCollection.IsValidName(scheme)) return false;

			string? parameter = space < 0 ? null : text.Substring(space + 1).Trim();
			parsedValue = new AuthenticationHeaderValue(scheme, string.IsNullOrEmpty(parameter) ? null : parameter);
			return true;
		}

		public override string ToString() => string.IsNullOrEmpty(Parameter) ? Scheme : Scheme + " " + Parameter;

		public override bool Equals(object? obj)
		{
			return obj is AuthenticationHeaderValue other && string.Equals(Scheme, other.Scheme, StringComparison.OrdinalIgnoreCase)
				&& string.Equals(Parameter ?? string.Empty, other.Parameter ?? string.Empty, StringComparison.Ordinal);
		}

		public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Scheme) ^ (Parameter ?? string.Empty).GetHashCode();
	}

	public abstract class HttpHeaders : IEnumerable<KeyValuePair<string, IEnumerable<string>>>
	{
		internal readonly WebHeaderCollection Store = new WebHeaderCollection();

		protected HttpHeaders()
		{
		}

		/// <summary>Adds a value to the ones a header has.</summary>
		public void Add(string name, string? value)
		{
			if (!WebHeaderCollection.IsValidName(name)) throw new FormatException("The header name '" + name + "' has an invalid format.");
			try
			{
				Store.Add(name, value);
			}
			catch (ArgumentException)
			{
				throw new FormatException("New-line characters are not allowed in header values.");
			}
		}

		public void Add(string name, IEnumerable<string?> values)
		{
			if (values == null) throw new ArgumentNullException("values");
			foreach (string? value in values) Add(name, value);
		}

		/// <summary>Adds a value without a look at what it is. Returns false for a name that cannot be the name of a header.</summary>
		public bool TryAddWithoutValidation(string name, string? value)
		{
			if (!WebHeaderCollection.IsValidName(name)) return false;
			Store.AddInternal(name, value ?? string.Empty);
			return true;
		}

		public bool TryAddWithoutValidation(string name, IEnumerable<string?> values)
		{
			if (values == null) throw new ArgumentNullException("values");
			if (!WebHeaderCollection.IsValidName(name)) return false;
			foreach (string? value in values) Store.AddInternal(name, value ?? string.Empty);
			return true;
		}

		public bool Remove(string name)
		{
			if (string.IsNullOrEmpty(name) || Store.GetValues(name) == null) return false;
			Store.Remove(name);
			return true;
		}

		public void Clear() => Store.Clear();

		public bool Contains(string name)
		{
			if (!WebHeaderCollection.IsValidName(name)) throw new FormatException("The header name '" + name + "' has an invalid format.");
			return Store.GetValues(name) != null;
		}

		/// <summary>The values of a header; throws InvalidOperationException when there is none.</summary>
		public IEnumerable<string> GetValues(string name)
		{
			if (!WebHeaderCollection.IsValidName(name)) throw new FormatException("The header name '" + name + "' has an invalid format.");
			string[]? values = Store.GetValues(name);
			if (values == null) throw new InvalidOperationException("The given header was not found.");
			return values;
		}

		public bool TryGetValues(string name, out IEnumerable<string>? values)
		{
			string[]? found = WebHeaderCollection.IsValidName(name) ? Store.GetValues(name) : null;
			values = found;
			return found != null;
		}

		internal string? GetText(string name) => Store.Get(name);

		internal void SetText(string name, string? value)
		{
			Store.SetInternal(name, value);
		}

		public IEnumerator<KeyValuePair<string, IEnumerable<string>>> GetEnumerator()
		{
			var list = new List<KeyValuePair<string, IEnumerable<string>>>();
			for (int i = 0; i != Store.Count; ++i)
			{
				string[]? values = Store.GetValues(i);
				if (values == null) continue;
				list.Add(new KeyValuePair<string, IEnumerable<string>>(Store.GetKey(i)!, values));
			}
			return list.GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		/// <summary>The headers, a line for each.</summary>
		public override string ToString()
		{
			var text = new StringBuilder();
			for (int i = 0; i != Store.Count; ++i)
			{
				string[]? values = Store.GetValues(i);
				if (values == null) continue;
				text.Append(Store.GetKey(i)).Append(": ").Append(string.Join(", ", values)).Append("\r\n");
			}
			return text.ToString();
		}
	}

	/// <summary>The headers of a request.</summary>
	public sealed class HttpRequestHeaders : HttpHeaders
	{
		internal HttpRequestHeaders()
		{
		}

		/// <summary>The Authorization header: who sends the request ("Bearer" and a token, "Basic" and a name with a password).</summary>
		public AuthenticationHeaderValue? Authorization
		{
			get
			{
				AuthenticationHeaderValue? result;
				return AuthenticationHeaderValue.TryParse(GetText("Authorization"), out result) ? result : null;
			}
			set => SetText("Authorization", value == null ? null : value.ToString());
		}

		public string? Host
		{
			get => GetText("Host");
			set => SetText("Host", value);
		}

		public Uri? Referrer
		{
			get
			{
				string? text = GetText("Referer");
				Uri? result;
				return text != null && Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out result) ? result : null;
			}
			set => SetText("Referer", value == null ? null : value.OriginalString);
		}
	}

	/// <summary>The headers of a response.</summary>
	public sealed class HttpResponseHeaders : HttpHeaders
	{
		internal HttpResponseHeaders()
		{
		}

		public Uri? Location
		{
			get
			{
				string? text = GetText("Location");
				Uri? result;
				return text != null && Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out result) ? result : null;
			}
			set => SetText("Location", value == null ? null : value.OriginalString);
		}
	}

	/// <summary>The headers that describe the body of a message.</summary>
	public sealed class HttpContentHeaders : HttpHeaders
	{
		private readonly HttpContent _content;

		internal HttpContentHeaders(HttpContent content)
		{
			_content = content;
		}

		/// <summary>Whether a header is one of a body rather than of the message.</summary>
		internal static bool IsContentHeader(string name)
		{
			return string.Equals(name, "Content-Type", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "Content-Length", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "Content-Encoding", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "Content-Disposition", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "Content-Language", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "Content-Location", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "Content-Range", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "Content-MD5", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "Allow", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "Expires", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "Last-Modified", StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>The length of the body: the header, or what the content knows of itself; null when neither says.</summary>
		public long? ContentLength
		{
			get
			{
				string? text = GetText("Content-Length");
				long length;
				if (text != null && long.TryParse(text.Trim(), out length)) return length;
				if (_content.TryComputeLength(out length)) return length;

				// content that was loaded into memory has a known length
				byte[]? buffered = _content.Buffered;
				if (buffered != null) return buffered.Length;
				return null;
			}
			set => SetText("Content-Length", value == null ? null : value.GetValueOrDefault().ToString());
		}

		public MediaTypeHeaderValue? ContentType
		{
			get
			{
				MediaTypeHeaderValue? result;
				return MediaTypeHeaderValue.TryParse(GetText("Content-Type"), out result) ? result : null;
			}
			set => SetText("Content-Type", value == null ? null : value.ToString());
		}
	}
}
