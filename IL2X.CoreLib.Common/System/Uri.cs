using System.Text;

namespace System
{
	public enum UriKind
	{
		RelativeOrAbsolute = 0,
		Absolute = 1,
		Relative = 2
	}

	public enum UriHostNameType
	{
		Unknown = 0,
		Basic = 1,
		Dns = 2,
		IPv4 = 3,
		IPv6 = 4
	}

	public enum UriPartial
	{
		Scheme = 0,
		Authority = 1,
		Path = 2,
		Query = 3
	}

	public class UriFormatException : FormatException
	{
		public UriFormatException() : base("Invalid URI.") { }
		public UriFormatException(string? message) : base(message) { }
		public UriFormatException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	/// <summary>
	/// A uniform resource identifier: "scheme://user@host:port/path?query#fragment", the path of a file, or
	/// a relative reference.
	///
	/// The text is taken apart and normalized like in .NET: scheme and host in lower case, "." and ".."
	/// removed from the path, characters that cannot stand in a URI escaped (%XX, as UTF-8), '\' as '/' in
	/// the schemes of the web, and an empty path as "/". ToString shows the text with the escapes that are
	/// safe to remove removed; AbsoluteUri is the escaped form.
	///
	/// Deviations from .NET:
	/// - Host names with characters outside ASCII are kept as they are: there is no IDN mapping, so IdnHost
	///   is Host.
	/// - Hosts that are IPv4 addresses in other forms than four decimal numbers ("1.2.3", "0x7f.1") are
	///   taken as names; .NET makes the four numbers of them.
	/// - More is accepted: a '\' after the host ("http://example.com\a" is "http://example.com/a"), several
	///   addresses after "mailto:", and a reference that starts with one letter and a colon ("x:y" is a URI
	///   of the scheme "x").
	/// - A reference to a base without "//" ("mailto:", "urn:") is resolved like any other; .NET appends
	///   it to the text of the base or refuses it.
	/// - ToString shows a control character of the path as its escape ("%09").
	/// - Missing: MakeRelativeUri, IsBaseOf, GetComponents, Compare, the checks of IsWellFormedOriginalString
	///   beyond what IsWellFormedUriString does, and most of what a custom parser can change (see UriParser).
	/// </summary>
	public class Uri : IEquatable<Uri>
	{
		public static readonly string UriSchemeFile = "file";
		public static readonly string UriSchemeFtp = "ftp";
		public static readonly string UriSchemeGopher = "gopher";
		public static readonly string UriSchemeHttp = "http";
		public static readonly string UriSchemeHttps = "https";
		public static readonly string UriSchemeWs = "ws";
		public static readonly string UriSchemeWss = "wss";
		public static readonly string UriSchemeMailto = "mailto";
		public static readonly string UriSchemeNews = "news";
		public static readonly string UriSchemeNntp = "nntp";
		public static readonly string UriSchemeNetTcp = "net.tcp";
		public static readonly string UriSchemeNetPipe = "net.pipe";
		public static readonly string SchemeDelimiter = "://";

		private readonly string _original;
		private bool _absolute;

		// the parts of an absolute URI, normalized and escaped
		private string _scheme = string.Empty;
		private string _userInfo = string.Empty;
		private string _host = string.Empty; // an IPv6 address in brackets
		private bool _keepHostCase; // while the text is taken apart: the scheme has a parser of its own
		private int _port = -1; // -1: none given
		private string _path = string.Empty;
		private string _query = string.Empty; // with the '?'
		private string _fragment = string.Empty; // with the '#'
		private string _scope = string.Empty; // of an IPv6 address, with its '%': shown by DnsSafeHost only
		private bool _hasAuthority;
		private bool _bareAuthority; // "mailto:user@host": user and host follow the scheme without "//"
		private bool _isUnc;
		private bool _isDosPath;

		public Uri(string uriString) : this(uriString, UriKind.Absolute)
		{
		}

		public Uri(string uriString, UriKind uriKind)
		{
			if (uriString == null) throw new ArgumentNullException("uriString");
			if (uriKind < UriKind.RelativeOrAbsolute || uriKind > UriKind.Relative) throw new ArgumentException("The value '" + ((int)uriKind).ToString() + "' passed for the UriKind parameter is invalid.");

			_original = uriString;
			string? error = Parse(uriString, uriKind, true);
			if (error != null) throw new UriFormatException(error);
		}

		public Uri(Uri baseUri, string? relativeUri)
		{
			if (baseUri == null) throw new ArgumentNullException("baseUri");
			if (!baseUri._absolute) throw new ArgumentOutOfRangeException("baseUri");

			_original = relativeUri ?? string.Empty;
			string? error = Resolve(baseUri, _original);
			if (error != null) throw new UriFormatException(error);
		}

		public Uri(Uri baseUri, Uri relativeUri)
		{
			if (baseUri == null) throw new ArgumentNullException("baseUri");
			if (relativeUri == null) throw new ArgumentNullException("relativeUri");
			if (!baseUri._absolute) throw new ArgumentOutOfRangeException("baseUri");

			_original = relativeUri._original;
			if (relativeUri._absolute)
			{
				CopyFrom(relativeUri);
				return;
			}

			string? error = Resolve(baseUri, _original);
			if (error != null) throw new UriFormatException(error);
		}

		/// <summary>For TryCreate: the caller looks at what Parse or Resolve said.</summary>
		private Uri(string original, bool unused)
		{
			_original = original;
		}

		public static bool TryCreate(string? uriString, UriKind uriKind, out Uri? result)
		{
			result = null;
			if (uriString == null || uriKind < UriKind.RelativeOrAbsolute || uriKind > UriKind.Relative) return false;

			Uri uri = new Uri(uriString, false);
			if (uri.Parse(uriString, uriKind, true) != null) return false;
			result = uri;
			return true;
		}

		public static bool TryCreate(Uri? baseUri, string? relativeUri, out Uri? result)
		{
			result = null;
			if (baseUri == null || !baseUri._absolute || relativeUri == null) return false;

			Uri uri = new Uri(relativeUri, false);
			if (uri.Resolve(baseUri, relativeUri) != null) return false;
			result = uri;
			return true;
		}

		public static bool TryCreate(Uri? baseUri, Uri? relativeUri, out Uri? result)
		{
			result = null;
			if (relativeUri == null) return false;
			if (relativeUri._absolute)
			{
				result = relativeUri;
				return true;
			}
			return TryCreate(baseUri, relativeUri._original, out result);
		}

		private void CopyFrom(Uri other)
		{
			_absolute = other._absolute;
			_scheme = other._scheme;
			_userInfo = other._userInfo;
			_host = other._host;
			_port = other._port;
			_path = other._path;
			_query = other._query;
			_fragment = other._fragment;
			_scope = other._scope;
			_hasAuthority = other._hasAuthority;
			_bareAuthority = other._bareAuthority;
			_isUnc = other._isUnc;
			_isDosPath = other._isDosPath;
		}

		// ---- taking the text apart ----

		private static bool IsWindows => System.IO.Path.DirectorySeparatorChar == '\\';

		private static bool IsAsciiLetter(char c) => (uint)((c | 0x20) - 'a') <= 'z' - 'a';

		private static bool IsSchemeChar(char c) => IsAsciiLetter(c) || (c >= '0' && c <= '9') || c == '+' || c == '-' || c == '.';

		/// <summary>The schemes whose URIs have a host and a path of segments, with their default ports.</summary>
		private static int DefaultPort(string scheme)
		{
			switch (scheme)
			{
				case "http": return 80;
				case "ws": return 80;
				case "https": return 443;
				case "wss": return 443;
				case "ftp": return 21;
				case "gopher": return 70;
				case "nntp": return 119;
				case "telnet": return 23;
				case "ldap": return 389;
				case "net.tcp": return 808;
				case "mailto": return 25;
				default: return -1;
			}
		}

		/// <summary>The schemes of the web and of files: '\' is a separator like '/', and the host is required (not for files).</summary>
		private static bool IsWebScheme(string scheme)
		{
			switch (scheme)
			{
				case "http":
				case "https":
				case "ws":
				case "wss":
				case "ftp":
				case "file":
				case "gopher":
				case "nntp":
				case "telnet":
				case "ldap":
				case "net.tcp":
				case "net.pipe":
					return true;
				default:
					return false;
			}
		}

		/// <summary>The length of the scheme at the start of a text (without the ':'), or 0 when it does not start with one.</summary>
		private static int SchemeLength(string text)
		{
			if (text.Length == 0 || !IsAsciiLetter(text[0])) return 0;
			int i = 1;
			while (i < text.Length && IsSchemeChar(text[i])) ++i;
			return i < text.Length && text[i] == ':' ? i : 0;
		}

		private static bool IsDosPath(string text)
		{
			return text.Length >= 3 && IsAsciiLetter(text[0]) && text[1] == ':' && (text[2] == '\\' || text[2] == '/');
		}

		/// <summary>Fills the parts from a text. Returns null, or what is wrong with the text.</summary>
		private string? Parse(string text, UriKind kind, bool allowImplicitFile)
		{
			text = TrimWhitespace(text);

			bool implicitFile = allowImplicitFile && (IsDosPath(text) || (text.Length >= 2 && text[0] == '\\' && text[1] == '\\')
				|| (!IsWindows && text.Length >= 1 && text[0] == '/'));
			int schemeLength = implicitFile ? 0 : SchemeLength(text);

			if (!implicitFile && schemeLength == 0)
			{
				// a relative reference
				if (kind == UriKind.Absolute) return text.Length == 0 ? "Invalid URI: The URI is empty." : "Invalid URI: The format of the URI could not be determined.";
				_absolute = false;
				return null;
			}
			if (kind == UriKind.Relative) return "A relative URI cannot be created because the 'uriString' parameter represents an absolute URI.";

			_absolute = true;
			if (implicitFile) return ParseFilePath(text);

			_scheme = text.Substring(0, schemeLength).ToLowerInvariant();
			string rest = text.Substring(schemeLength + 1);
			bool web = IsWebScheme(_scheme);

			// a scheme with a parser of its own (UriParser.Register) can be without fragments and queries:
			// the marks are characters of the path then
			int parserOptions = ParserOptions(_scheme);
			_keepHostCase = parserOptions >= 0;

			// what follows the fragment and the query marks
			int fragmentStart = parserOptions >= 0 && (parserOptions & ParserNoFragment) != 0 ? -1 : rest.IndexOf('#');
			string fragment = fragmentStart < 0 ? string.Empty : rest.Substring(fragmentStart);
			if (fragmentStart >= 0) rest = rest.Substring(0, fragmentStart);

			int queryStart = parserOptions >= 0 && (parserOptions & ParserNoQuery) != 0 ? -1 : rest.IndexOf('?');
			string query = queryStart < 0 ? string.Empty : rest.Substring(queryStart);
			if (queryStart >= 0) rest = rest.Substring(0, queryStart);

			if (web) rest = rest.Replace('\\', '/');

			string path;
			if (_scheme == "mailto")
			{
				// like .NET: "mailto:someone@example.com" has a user and a host, which follow the scheme
				// without "//"
				int authorityEnd = rest.IndexOf('/');
				if (authorityEnd < 0) authorityEnd = rest.Length;

				string? error = ParseAuthority(rest.Substring(0, authorityEnd));
				if (error != null) return error;
				_bareAuthority = true;
				path = rest.Substring(authorityEnd);
			}
			else if (rest.Length >= 2 && rest[0] == '/' && rest[1] == '/')
			{
				int authorityEnd = rest.IndexOf('/', 2);
				if (authorityEnd < 0) authorityEnd = rest.Length;

				string? error = ParseAuthority(rest.Substring(2, authorityEnd - 2));
				if (error != null) return error;
				path = rest.Substring(authorityEnd);

				// "file:///C:/x" is the path of a drive
				if (_scheme == "file" && _host.Length == 0 && path.Length >= 3 && path[0] == '/' && IsAsciiLetter(path[1]) && path[2] == ':') _isDosPath = true;
				if (_scheme == "file" && _host.Length != 0) _isUnc = true;
			}
			else if (web)
			{
				return "Invalid URI: The Authority/Host could not be parsed.";
			}
			else
			{
				// "urn:isbn:1": the rest is the path
				path = rest;
			}

			path = NormalizeEscapes(path);
			if (_hasAuthority)
			{
				if (path.Length == 0 && !_bareAuthority) path = "/";
				path = RemoveDots(path);
			}

			_path = EscapePart(path, false);
			if (parserOptions >= 0) _path = _path.Replace("?", "%3F").Replace("#", "%23");
			_query = EscapePart(query, true);
			_fragment = EscapePart(fragment, true);
			return null;
		}

		/// <summary>"C:\dir\file", "\\server\share\file" and, outside Windows, "/dir/file" are URIs of the file scheme.</summary>
		private string? ParseFilePath(string text)
		{
			_scheme = "file";
			_hasAuthority = true;
			string path = text.Replace('\\', '/');

			if (path.Length >= 2 && path[0] == '/' && path[1] == '/')
			{
				// the server of a share is the host
				int hostEnd = path.IndexOf('/', 2);
				if (hostEnd < 0) hostEnd = path.Length;
				string? error = ParseHost(path.Substring(2, hostEnd - 2));
				if (error != null) return error;
				if (_host.Length == 0) return "Invalid URI: The hostname could not be parsed.";

				_isUnc = true;
				path = path.Substring(hostEnd);
				if (path.Length == 0) path = "/";
			}
			else if (IsDosPath(text))
			{
				_isDosPath = true;
				path = "/" + path;
			}

			// '?' and '#' are characters of file names
			_path = Escape(RemoveDots(path), 2).Replace("?", "%3F").Replace("#", "%23");
			return null;
		}

		/// <summary>The path without "." and ".." segments; the path of a drive keeps its drive ("/C:/..").</summary>
		private string RemoveDots(string path)
		{
			if (_isDosPath && path.Length >= 3) return path.Substring(0, 3) + RemoveDotSegments(path.Length == 3 ? "/" : path.Substring(3));
			return RemoveDotSegments(path);
		}

		private string? ParseAuthority(string authority)
		{
			_hasAuthority = true;

			int at = authority.LastIndexOf('@');
			if (at >= 0)
			{
				_userInfo = EscapePart(authority.Substring(0, at), false);
				authority = authority.Substring(at + 1);
			}

			// the port follows the last ':' that is not inside the brackets of an IPv6 address
			int portStart = authority.LastIndexOf(':');
			if (portStart >= 0 && authority.IndexOf(']', portStart) < 0)
			{
				string portText = authority.Substring(portStart + 1);
				authority = authority.Substring(0, portStart);
				if (portText.Length != 0)
				{
					int port = 0;
					for (int i = 0; i != portText.Length; ++i)
					{
						char c = portText[i];
						if (c < '0' || c > '9') return "Invalid URI: Invalid port specified.";
						port = port * 10 + (c - '0');
						if (port > 65535) return "Invalid URI: Invalid port specified.";
					}
					_port = port;
				}
			}

			string? error = ParseHost(authority);
			if (error != null) return error;
			if (_host.Length == 0 && _scheme != "file" && IsWebScheme(_scheme)) return "Invalid URI: The hostname could not be parsed.";

			if (_port == DefaultPort(_scheme)) _port = -1;
			return null;
		}

		private string? ParseHost(string host)
		{
			if (host.Length != 0 && host[0] == '[')
			{
				if (host[host.Length - 1] != ']' || host.Length < 4) return "Invalid URI: The hostname could not be parsed.";
				for (int i = 1; i != host.Length - 1; ++i)
				{
					char c = host[i];
					bool hex = (c >= '0' && c <= '9') || (uint)((c | 0x20) - 'a') <= 'f' - 'a';
					if (!hex && c != ':' && c != '.' && c != '%') return "Invalid URI: The hostname could not be parsed.";

					// a scope ("%eth0") can be any name
					if (c == '%') break;
				}

				// like .NET: the address in its short form; the scope is not part of the host
				string address = host.Substring(1, host.Length - 2).ToLowerInvariant();
				int scopeStart = address.IndexOf('%');
				if (scopeStart >= 0)
				{
					_scope = address.Substring(scopeStart);
					address = address.Substring(0, scopeStart);
				}
				System.Net.IPAddress? parsed;
				if (!System.Net.IPAddress.TryParse(address, out parsed) || parsed!.AddressFamily != System.Net.Sockets.AddressFamily.InterNetworkV6)
				{
					return "Invalid URI: The hostname could not be parsed.";
				}
				_host = "[" + parsed.ToString() + "]";
				return null;
			}

			for (int i = 0; i != host.Length; ++i)
			{
				char c = host[i];
				if (c <= ' ' || c == 0x7F || "<>\"{}|\\^`[]@/?#:%".IndexOf(c) >= 0) return "Invalid URI: The hostname could not be parsed.";
			}
			_host = _keepHostCase ? host : host.ToLowerInvariant();
			return null;
		}

		// ---- schemes with a parser of their own ----

		private const int ParserNoQuery = 0x10;
		private const int ParserNoFragment = 0x20;

		/// <summary>A scheme UriParser.Register gave a parser, with the options of a GenericUriParser.</summary>
		internal sealed class ParserEntry
		{
			internal readonly string Scheme;
			internal readonly int Options;

			internal ParserEntry(string scheme, int options)
			{
				Scheme = scheme;
				Options = options;
			}
		}

		/// <summary>Replaced as a whole when a parser is registered; null until then.</summary>
		internal static ParserEntry[]? s_parsers;

		/// <summary>The options of the parser of a scheme, or -1 for a scheme without one.</summary>
		private static int ParserOptions(string scheme)
		{
			ParserEntry[]? parsers = s_parsers;
			if (parsers == null) return -1;
			for (int i = 0; i != parsers.Length; ++i)
			{
				if (parsers[i].Scheme == scheme) return parsers[i].Options;
			}
			return -1;
		}

		/// <summary>The text without the white space around it, which .NET ignores.</summary>
		private static string TrimWhitespace(string text)
		{
			int start = 0;
			int end = text.Length;
			while (start < end && IsWhitespace(text[start])) ++start;
			while (end > start && IsWhitespace(text[end - 1])) --end;
			return start == 0 && end == text.Length ? text : text.Substring(start, end - start);
		}

		private static bool IsWhitespace(char c) => c == ' ' || c == '\t' || c == '\n' || c == '\r';

		/// <summary>A path without its "." and ".." segments (RFC 3986, 5.2.4).</summary>
		private static string RemoveDotSegments(string path)
		{
			if (path.IndexOf("/.") < 0) return path;

			StringBuilder output = new StringBuilder(path.Length);
			int i = 0;
			while (i < path.Length)
			{
				// one segment with the '/' in front of it
				int start = i;
				if (path[i] == '/') ++i;
				while (i < path.Length && path[i] != '/') ++i;
				int length = i - start;
				bool rooted = path[start] == '/';
				int nameLength = rooted ? length - 1 : length;
				int nameStart = rooted ? start + 1 : start;

				if (nameLength == 1 && path[nameStart] == '.')
				{
					// "/." at the end stands for "/"
					if (i == path.Length && rooted) output.Append('/');
					continue;
				}
				if (nameLength == 2 && path[nameStart] == '.' && path[nameStart + 1] == '.')
				{
					// drop the last segment of the output
					int last = output.Length - 1;
					while (last >= 0 && output[last] != '/') --last;
					if (last >= 0) output.Length = last;
					else output.Length = 0;
					if (i == path.Length && rooted) output.Append('/');
					continue;
				}
				output.Append(path, start, length);
			}

			if (output.Length == 0 && path.Length != 0 && path[0] == '/') output.Append('/');
			return output.ToString();
		}

		// ---- escaping ----

		private const string HexDigits = "0123456789ABCDEF";

		private static bool IsUnreserved(char c)
		{
			return IsAsciiLetter(c) || (c >= '0' && c <= '9') || c == '-' || c == '.' || c == '_' || c == '~';
		}

		/// <summary>Characters with a meaning of their own in a URI; ToString leaves their escapes alone.</summary>
		private static bool IsReserved(char c) => ";/?:@&=+$,#[]!'()*%\\".IndexOf(c) >= 0;

		public static bool IsHexDigit(char character)
		{
			return (character >= '0' && character <= '9') || (uint)((character | 0x20) - 'a') <= 'f' - 'a';
		}

		public static int FromHex(char digit)
		{
			if (digit >= '0' && digit <= '9') return digit - '0';
			if ((uint)((digit | 0x20) - 'a') <= 'f' - 'a') return (digit | 0x20) - 'a' + 10;
			throw new ArgumentException("The character is not a hexadecimal digit.", "digit");
		}

		public static bool CheckSchemeName(string? schemeName)
		{
			if (string.IsNullOrEmpty(schemeName) || !IsAsciiLetter(schemeName![0])) return false;
			for (int i = 1; i != schemeName.Length; ++i)
			{
				if (!IsSchemeChar(schemeName[i])) return false;
			}
			return true;
		}

		private static void AppendEscaped(StringBuilder output, char c)
		{
			// as UTF-8; half a surrogate pair becomes U+FFFD
			if (c < 0x80)
			{
				AppendEscapedByte(output, c);
			}
			else if (c < 0x800)
			{
				AppendEscapedByte(output, 0xC0 | (c >> 6));
				AppendEscapedByte(output, 0x80 | (c & 0x3F));
			}
			else
			{
				AppendEscapedByte(output, 0xE0 | (c >> 12));
				AppendEscapedByte(output, 0x80 | ((c >> 6) & 0x3F));
				AppendEscapedByte(output, 0x80 | (c & 0x3F));
			}
		}

		private static void AppendEscapedCodePoint(StringBuilder output, int codePoint)
		{
			AppendEscapedByte(output, 0xF0 | (codePoint >> 18));
			AppendEscapedByte(output, 0x80 | ((codePoint >> 12) & 0x3F));
			AppendEscapedByte(output, 0x80 | ((codePoint >> 6) & 0x3F));
			AppendEscapedByte(output, 0x80 | (codePoint & 0x3F));
		}

		private static void AppendEscapedByte(StringBuilder output, int value)
		{
			output.Append('%').Append(HexDigits[(value >> 4) & 0xF]).Append(HexDigits[value & 0xF]);
		}

		/// <summary>
		/// Escapes text with a set of characters that stay: 0 keeps the unreserved ones (EscapeDataString),
		/// 1 also the reserved ones (EscapeUriString), 2 what can stand in a part of a URI, where escapes
		/// that are there already stay as well.
		/// </summary>
		private static string Escape(string text, int mode)
		{
			StringBuilder? output = null;
			for (int i = 0; i != text.Length; ++i)
			{
				char c = text[i];
				bool keep;
				if (c >= 0x80) keep = false;
				else if (IsUnreserved(c)) keep = true;
				else if (mode == 0) keep = false;
				else if (mode == 1) keep = ";/?:@&=+$,#[]!'()*".IndexOf(c) >= 0;
				else if (c == '%') keep = i + 2 < text.Length && IsHexDigit(text[i + 1]) && IsHexDigit(text[i + 2]);
				else keep = c > ' ' && c != 0x7F && "\"<>\\^`{|}".IndexOf(c) < 0;

				if (keep)
				{
					output?.Append(c);
					continue;
				}

				if (output == null)
				{
					output = new StringBuilder(text.Length + 16);
					output.Append(text, 0, i);
				}

				if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
				{
					AppendEscapedCodePoint(output, 0x10000 + ((c - 0xD800) << 10) + (text[i + 1] - 0xDC00));
					++i;
				}
				else if (char.IsSurrogate(c))
				{
					AppendEscaped(output, (char)0xFFFD);
				}
				else
				{
					AppendEscaped(output, c);
				}
			}
			return output == null ? text : output.ToString();
		}

		private static string EscapePart(string text, bool unused) => Escape(NormalizeEscapes(text), 2);

		/// <summary>
		/// The escapes of a part the way .NET keeps them: the escape of a letter, a digit or one of "-._~"
		/// becomes the character, the escapes of a character outside ASCII (UTF-8) get upper case digits,
		/// and every other escape stays as it is.
		/// </summary>
		private static string NormalizeEscapes(string text)
		{
			if (text.IndexOf('%') < 0) return text;

			var output = new StringBuilder(text.Length);
			int i = 0;
			while (i < text.Length)
			{
				char c = text[i];
				if (c != '%' || i + 2 >= text.Length || !IsHexDigit(text[i + 1]) || !IsHexDigit(text[i + 2]))
				{
					output.Append(c);
					++i;

					// like .NET: what follows a '%' that starts no escape is not looked at ("%%41" stays)
					if (c == '%' && i < text.Length && text[i] == '%')
					{
						output.Append('%');
						++i;
					}
					continue;
				}

				int value = FromHex(text[i + 1]) * 16 + FromHex(text[i + 2]);
				if (value < 0x80)
				{
					if (IsUnreserved((char)value)) output.Append((char)value);
					else output.Append(text, i, 3);
					i += 3;
					continue;
				}

				// the bytes of one character
				int count = value >= 0xF0 ? (value <= 0xF4 ? 4 : 0) : value >= 0xE0 ? 3 : value >= 0xC2 ? 2 : 0;
				int codePoint = count == 4 ? value & 0x07 : count == 3 ? value & 0x0F : value & 0x1F;
				bool valid = count != 0 && i + count * 3 <= text.Length;
				for (int n = 1; valid && n < count; ++n)
				{
					int at = i + n * 3;
					if (text[at] != '%' || !IsHexDigit(text[at + 1]) || !IsHexDigit(text[at + 2]))
					{
						valid = false;
						break;
					}
					int next = FromHex(text[at + 1]) * 16 + FromHex(text[at + 2]);
					if ((next & 0xC0) != 0x80) valid = false;
					else codePoint = (codePoint << 6) | (next & 0x3F);
				}
				if (valid)
				{
					int minimum = count == 2 ? 0x80 : count == 3 ? 0x800 : 0x10000;
					if (codePoint < minimum || codePoint > 0x10FFFF || (codePoint >= 0xD800 && codePoint <= 0xDFFF)) valid = false;
				}
				if (!valid)
				{
					output.Append(text, i, 3);
					i += 3;
					continue;
				}

				for (int n = 0; n != count; ++n)
				{
					int at = i + n * 3;
					output.Append('%').Append(char.ToUpperInvariant(text[at + 1])).Append(char.ToUpperInvariant(text[at + 2]));
				}
				i += count * 3;
			}
			return output.ToString();
		}

		/// <summary>Escapes everything but letters, digits and "-._~", so the text can be the value of a query.</summary>
		public static string EscapeDataString(string stringToEscape)
		{
			if (stringToEscape == null) throw new ArgumentNullException("stringToEscape");
			return Escape(stringToEscape, 0);
		}

		/// <summary>Escapes what cannot stand in a URI and keeps the characters that separate its parts.</summary>
		public static string EscapeUriString(string stringToEscape)
		{
			if (stringToEscape == null) throw new ArgumentNullException("stringToEscape");
			return Escape(stringToEscape, 1);
		}

		/// <summary>The text with its escapes (%XX, UTF-8) replaced by the characters they stand for.</summary>
		public static string UnescapeDataString(string stringToUnescape)
		{
			if (stringToUnescape == null) throw new ArgumentNullException("stringToUnescape");
			return Unescape(stringToUnescape, false, false);
		}

		/// <summary>
		/// Replaces escapes by their characters. With safeOnly the escapes of reserved characters and of
		/// control characters stay, so the parts of a URI keep their meaning; with plusAsSpace a '+' is a
		/// space, as in the data of forms and queries.
		/// </summary>
		internal static string Unescape(string text, bool safeOnly, bool plusAsSpace)
		{
			if (text.IndexOf('%') < 0 && (!plusAsSpace || text.IndexOf('+') < 0)) return text;

			StringBuilder output = new StringBuilder(text.Length);
			int i = 0;
			while (i < text.Length)
			{
				char c = text[i];
				if (c == '+' && plusAsSpace)
				{
					output.Append(' ');
					++i;
					continue;
				}
				if (c != '%' || i + 2 >= text.Length || !IsHexDigit(text[i + 1]) || !IsHexDigit(text[i + 2]))
				{
					output.Append(c);
					++i;
					continue;
				}

				int first = FromHex(text[i + 1]) * 16 + FromHex(text[i + 2]);
				if (first < 0x80)
				{
					char decoded = (char)first;
					if (safeOnly && (IsReserved(decoded) || decoded < ' ' || decoded == 0x7F)) output.Append(text, i, 3);
					else output.Append(decoded);
					i += 3;
					continue;
				}

				// a UTF-8 sequence of escapes
				int more = first >= 0xF0 && first <= 0xF4 ? 3 : (first >= 0xE0 ? 2 : (first >= 0xC2 && first < 0xE0 ? 1 : -1));
				int codePoint = more == 3 ? first & 0x07 : (more == 2 ? first & 0x0F : first & 0x1F);
				int position = i + 3;
				bool valid = more > 0;
				for (int n = 0; valid && n != more; ++n)
				{
					if (position + 2 >= text.Length || text[position] != '%' || !IsHexDigit(text[position + 1]) || !IsHexDigit(text[position + 2]))
					{
						valid = false;
						break;
					}
					int next = FromHex(text[position + 1]) * 16 + FromHex(text[position + 2]);
					if ((next & 0xC0) != 0x80)
					{
						valid = false;
						break;
					}
					codePoint = (codePoint << 6) | (next & 0x3F);
					position += 3;
				}
				if (valid && (codePoint < (more == 3 ? 0x10000 : (more == 2 ? 0x800 : 0x80)) || codePoint > 0x10FFFF || (codePoint >= 0xD800 && codePoint <= 0xDFFF))) valid = false;

				if (!valid)
				{
					// not text: the escape stays
					output.Append(text, i, 3);
					i += 3;
					continue;
				}

				if (codePoint >= 0x10000)
				{
					codePoint -= 0x10000;
					output.Append((char)(0xD800 + (codePoint >> 10))).Append((char)(0xDC00 + (codePoint & 0x3FF)));
				}
				else
				{
					output.Append((char)codePoint);
				}
				i = position;
			}
			return output.ToString();
		}

		// ---- a reference relative to a base ----

		/// <summary>Fills the parts from a reference that continues a base URI (RFC 3986, 5.2).</summary>
		private string? Resolve(Uri baseUri, string reference)
		{
			reference = TrimWhitespace(reference);

			// like .NET: nothing stands for the base as it is, with its fragment
			if (reference.Length == 0)
			{
				CopyFrom(baseUri);
				return null;
			}

			// like .NET: the scheme of the base without "//" after it starts a relative reference ("http:x")
			int ownScheme = baseUri._scheme.Length;
			if (IsWebScheme(baseUri._scheme) && reference.Length > ownScheme && reference[ownScheme] == ':'
				&& string.Compare(reference, 0, baseUri._scheme, 0, ownScheme, StringComparison.OrdinalIgnoreCase) == 0
				&& !(reference.Length >= ownScheme + 3 && reference[ownScheme + 1] == '/' && reference[ownScheme + 2] == '/'))
			{
				reference = reference.Substring(ownScheme + 1);
			}

			// a reference with a scheme, or the path of a drive or a share, stands for itself
			if (SchemeLength(reference) != 0 || IsDosPath(reference) || (reference.Length >= 2 && reference[0] == '\\' && reference[1] == '\\'))
			{
				return Parse(reference, UriKind.Absolute, true);
			}

			_absolute = true;
			_scheme = baseUri._scheme;
			bool web = IsWebScheme(_scheme);

			int fragmentStart = reference.IndexOf('#');
			string fragment = fragmentStart < 0 ? string.Empty : reference.Substring(fragmentStart);
			if (fragmentStart >= 0) reference = reference.Substring(0, fragmentStart);

			int queryStart = reference.IndexOf('?');
			string? query = queryStart < 0 ? null : reference.Substring(queryStart);
			if (queryStart >= 0) reference = reference.Substring(0, queryStart);

			if (web) reference = reference.Replace('\\', '/');
			reference = NormalizeEscapes(reference);

			if (reference.Length >= 2 && reference[0] == '/' && reference[1] == '/')
			{
				// another authority
				int authorityEnd = reference.IndexOf('/', 2);
				if (authorityEnd < 0) authorityEnd = reference.Length;
				string? error = ParseAuthority(reference.Substring(2, authorityEnd - 2));
				if (error != null) return error;

				string path = reference.Substring(authorityEnd);
				_path = EscapePart(RemoveDotSegments(path.Length == 0 ? "/" : path), false);
				_query = EscapePart(query ?? string.Empty, true);
			}
			else
			{
				_hasAuthority = baseUri._hasAuthority;
				_bareAuthority = baseUri._bareAuthority;
				_userInfo = baseUri._userInfo;
				_host = baseUri._host;
				_scope = baseUri._scope;
				_port = baseUri._port;
				_isUnc = baseUri._isUnc;
				_isDosPath = baseUri._isDosPath;

				if (reference.Length == 0)
				{
					_path = baseUri._path;
					_query = query != null ? EscapePart(query, true) : baseUri._query;
				}
				else
				{
					string path;
					if (reference[0] == '/')
					{
						// the path of a drive keeps its drive
						path = _isDosPath && baseUri._path.Length >= 3 ? baseUri._path.Substring(0, 3) + reference : reference;
					}
					else
					{
						// in place of what follows the last '/' of the base
						int lastSlash = baseUri._path.LastIndexOf('/');
						path = (lastSlash >= 0 ? baseUri._path.Substring(0, lastSlash + 1) : (_hasAuthority ? "/" : string.Empty)) + reference;
					}
					_path = EscapePart(RemoveDots(path), false);
					_query = EscapePart(query ?? string.Empty, true);
				}
			}

			_fragment = EscapePart(fragment, true);
			return null;
		}

		// ---- the parts ----

		private void RequireAbsolute()
		{
			if (!_absolute) throw new InvalidOperationException("This operation is not supported for a relative URI.");
		}

		public bool IsAbsoluteUri => _absolute;

		/// <summary>The text the URI was created from.</summary>
		public string OriginalString => _original;

		public string Scheme
		{
			get
			{
				RequireAbsolute();
				return _scheme;
			}
		}

		/// <summary>The host in lower case; an IPv6 address in brackets.</summary>
		public string Host
		{
			get
			{
				RequireAbsolute();
				return _host;
			}
		}

		/// <summary>The host without the brackets of an IPv6 address, with its scope.</summary>
		public string DnsSafeHost
		{
			get
			{
				RequireAbsolute();
				return _host.Length != 0 && _host[0] == '[' ? _host.Substring(1, _host.Length - 2) + _scope : _host;
			}
		}

		/// <summary>Deviation from .NET: the same as <see cref="DnsSafeHost"/>, see the class.</summary>
		public string IdnHost => DnsSafeHost;

		public UriHostNameType HostNameType
		{
			get
			{
				RequireAbsolute();
				if (!_hasAuthority) return UriHostNameType.Unknown;
				if (_host.Length == 0) return UriHostNameType.Basic;
				if (_host[0] == '[') return UriHostNameType.IPv6;
				return IsIPv4(_host) ? UriHostNameType.IPv4 : UriHostNameType.Dns;
			}
		}

		private static bool IsIPv4(string host)
		{
			int parts = 0;
			int value = -1;
			for (int i = 0; i <= host.Length; ++i)
			{
				char c = i == host.Length ? '.' : host[i];
				if (c == '.')
				{
					if (value < 0) return false;
					++parts;
					value = -1;
				}
				else if (c >= '0' && c <= '9')
				{
					value = (value < 0 ? 0 : value * 10) + (c - '0');
					if (value > 255) return false;
				}
				else
				{
					return false;
				}
			}
			return parts == 4;
		}

		/// <summary>The port, or the one the scheme uses when none was given; -1 for a scheme without one.</summary>
		public int Port
		{
			get
			{
				RequireAbsolute();
				return _port >= 0 ? _port : DefaultPort(_scheme);
			}
		}

		public bool IsDefaultPort
		{
			get
			{
				RequireAbsolute();
				return _port < 0;
			}
		}

		public string UserInfo
		{
			get
			{
				RequireAbsolute();
				return _userInfo;
			}
		}

		/// <summary>The host, with the port when it is not the one of the scheme.</summary>
		public string Authority
		{
			get
			{
				RequireAbsolute();
				return _port >= 0 ? _host + ":" + _port.ToString() : _host;
			}
		}

		/// <summary>The escaped path; "C:/dir/file" for the path of a drive.</summary>
		public string AbsolutePath
		{
			get
			{
				RequireAbsolute();
				return _isDosPath && _path.Length != 0 && _path[0] == '/' ? _path.Substring(1) : _path;
			}
		}

		/// <summary>The escaped query with its '?', or an empty string.</summary>
		public string Query
		{
			get
			{
				RequireAbsolute();
				return _query;
			}
		}

		/// <summary>The escaped fragment with its '#', or an empty string.</summary>
		public string Fragment
		{
			get
			{
				RequireAbsolute();
				return _fragment;
			}
		}

		public string PathAndQuery
		{
			get
			{
				RequireAbsolute();
				return AbsolutePath + _query;
			}
		}

		/// <summary>The whole URI in its escaped form.</summary>
		public string AbsoluteUri
		{
			get
			{
				RequireAbsolute();
				return Compose(true, true, true, true);
			}
		}

		private string Compose(bool authority, bool path, bool query, bool fragment)
		{
			StringBuilder result = new StringBuilder();
			result.Append(_scheme).Append(_hasAuthority && !_bareAuthority ? "://" : ":");
			if (!authority) return result.ToString();

			if (_userInfo.Length != 0) result.Append(_userInfo).Append('@');
			result.Append(_host);
			if (_port >= 0) result.Append(':').Append(_port);

			if (path) result.Append(_path);
			if (query) result.Append(_query);
			if (fragment) result.Append(_fragment);
			return result.ToString();
		}

		/// <summary>The start of the URI up to the end of a part.</summary>
		public string GetLeftPart(UriPartial part)
		{
			RequireAbsolute();
			switch (part)
			{
				case UriPartial.Scheme: return Compose(false, false, false, false);
				// like .NET: nothing for the path of a drive
				case UriPartial.Authority: return _hasAuthority && !_bareAuthority && !_isDosPath ? Compose(true, false, false, false) : string.Empty;
				case UriPartial.Path: return Compose(true, true, false, false);
				case UriPartial.Query: return Compose(true, true, true, false);
				default: throw new ArgumentException("The value passed for the UriPartial parameter is invalid.", "part");
			}
		}

		public bool IsFile
		{
			get
			{
				RequireAbsolute();
				return _scheme == "file";
			}
		}

		public bool IsUnc
		{
			get
			{
				RequireAbsolute();
				return _isUnc;
			}
		}

		public bool IsLoopback
		{
			get
			{
				RequireAbsolute();
				if (_host.Length == 0) return _hasAuthority;
				return _host == "localhost" || _host == "loopback" || _host == "[::1]" || (_host.StartsWith("127.") && IsIPv4(_host));
			}
		}

		/// <summary>The path the way the system writes it for a file ("C:\dir\file", "\\server\share\file"); the unescaped path otherwise.</summary>
		public string LocalPath
		{
			get
			{
				RequireAbsolute();
				string path = Unescape(_path, false, false);
				if (_isUnc) return "\\\\" + _host + path.Replace('/', '\\');
				if (_isDosPath) return path.Substring(1).Replace('/', '\\');
				return path;
			}
		}

		/// <summary>The parts of the path, each with the '/' behind it: "/", "dir/", "file".</summary>
		public string[] Segments
		{
			get
			{
				RequireAbsolute();
				string path = _path;
				if (path.Length == 0) return new string[0];

				int count = 0;
				for (int i = 0; i != path.Length; ++i)
				{
					if (path[i] == '/' || i == path.Length - 1) ++count;
				}

				string[] segments = new string[count];
				int index = 0;
				int start = 0;
				for (int i = 0; i != path.Length; ++i)
				{
					if (path[i] == '/' || i == path.Length - 1)
					{
						segments[index++] = path.Substring(start, i - start + 1);
						start = i + 1;
					}
				}
				return segments;
			}
		}

		/// <summary>Whether the text is a URI of the kind that needs no escaping.</summary>
		public static bool IsWellFormedUriString(string? uriString, UriKind uriKind)
		{
			if (uriString == null) return false;
			if (!TryCreate(uriString, uriKind, out Uri? uri)) return false;

			// the path of a file is not the text of a URI
			if (uri!._absolute && SchemeLength(TrimWhitespace(uriString)) == 0) return false;
			if (uriKind == UriKind.Absolute && !uri._absolute) return false;

			for (int i = 0; i != uriString.Length; ++i)
			{
				char c = uriString[i];
				if (c <= ' ' || c >= 0x7F || "\"<>\\^`{|}".IndexOf(c) >= 0) return false;
				if (c == '%' && !(i + 2 < uriString.Length && IsHexDigit(uriString[i + 1]) && IsHexDigit(uriString[i + 2]))) return false;
			}
			return true;
		}

		public bool IsWellFormedOriginalString() => IsWellFormedUriString(_original, _absolute ? UriKind.Absolute : UriKind.Relative);

		// ---- comparing and showing ----

		/// <summary>Two URIs are the same when they name the same resource: the fragment and the user are not looked at (the user is for "mailto:").</summary>
		public bool Equals(Uri? other)
		{
			if ((object?)other == null) return false;
			if ((object)other == this) return true;
			if (_absolute != other._absolute) return false;
			if (!_absolute) return _original == other._original;

			// like .NET: the case of the path of a drive or a share does not count
			bool samePath = _isDosPath || _isUnc ? string.Equals(_path, other._path, StringComparison.OrdinalIgnoreCase) : _path == other._path;
			if (_bareAuthority && _userInfo != other._userInfo) return false; // the user of a mail address counts
			return _scheme == other._scheme && _host == other._host && Port == other.Port && samePath && _query == other._query;
		}

		public override bool Equals(object? comparand)
		{
			if (comparand is Uri other) return Equals(other);
			if (comparand is string text && TryCreate(text, UriKind.RelativeOrAbsolute, out Uri? parsed)) return Equals(parsed);
			return false;
		}

		public override int GetHashCode()
		{
			if (!_absolute) return _original.GetHashCode();
			string path = _isDosPath || _isUnc ? _path.ToLowerInvariant() : _path;
			return _scheme.GetHashCode() ^ (_host.GetHashCode() * 31) ^ (path.GetHashCode() * 961) ^ _query.GetHashCode() ^ Port;
		}

		public static bool operator ==(Uri? uri1, Uri? uri2)
		{
			if ((object?)uri1 == (object?)uri2) return true;
			if ((object?)uri1 == null || (object?)uri2 == null) return false;
			return uri1.Equals(uri2);
		}

		public static bool operator !=(Uri? uri1, Uri? uri2) => !(uri1 == uri2);

		/// <summary>The URI with the escapes that are safe to remove removed; the text as given for a relative reference.</summary>
		public override string ToString()
		{
			if (!_absolute) return _original;

			StringBuilder result = new StringBuilder();
			result.Append(_scheme).Append(_hasAuthority && !_bareAuthority ? "://" : ":");
			if (_userInfo.Length != 0) result.Append(_userInfo).Append('@');
			result.Append(_host);
			if (_port >= 0) result.Append(':').Append(_port);
			result.Append(Unescape(_path, true, false)).Append(Unescape(_query, true, false)).Append(Unescape(_fragment, true, false));
			return result.ToString();
		}
	}

	/// <summary>
	/// Puts a URI together from its parts.
	/// Deviation from .NET: the parts are not checked until <see cref="Uri"/> is asked for.
	/// </summary>
	public class UriBuilder
	{
		private string _scheme = "http";
		private string _host = "localhost";
		private int _port = -1;
		private string _path = "/";
		private string _query = string.Empty;
		private string _fragment = string.Empty;
		private string _userName = string.Empty;
		private string _password = string.Empty;

		public UriBuilder()
		{
		}

		public UriBuilder(string uri)
		{
			if (uri == null) throw new ArgumentNullException("uri");

			// a text without a scheme is taken as "http://"
			Uri? parsed;
			if (!Uri.TryCreate(uri, UriKind.Absolute, out parsed)) parsed = new Uri("http://" + uri);
			SetFrom(parsed!);
		}

		public UriBuilder(Uri uri)
		{
			if (uri == null) throw new ArgumentNullException("uri");
			SetFrom(uri);
		}

		public UriBuilder(string? schemeName, string? hostName)
		{
			Scheme = schemeName ?? string.Empty;
			Host = hostName ?? string.Empty;
		}

		public UriBuilder(string? scheme, string? host, int portNumber) : this(scheme, host)
		{
			Port = portNumber;
		}

		public UriBuilder(string? scheme, string? host, int port, string? pathValue) : this(scheme, host, port)
		{
			Path = pathValue ?? string.Empty;
		}

		public UriBuilder(string? scheme, string? host, int port, string? path, string? extraValue) : this(scheme, host, port, path)
		{
			if (string.IsNullOrEmpty(extraValue)) return;
			if (extraValue![0] == '#')
			{
				Fragment = extraValue;
			}
			else if (extraValue[0] == '?')
			{
				int fragment = extraValue.IndexOf('#');
				Query = fragment < 0 ? extraValue : extraValue.Substring(0, fragment);
				if (fragment >= 0) Fragment = extraValue.Substring(fragment);
			}
			else
			{
				throw new ArgumentException("The extra value has to start with '?' or '#'.", "extraValue");
			}
		}

		private void SetFrom(Uri uri)
		{
			_scheme = uri.Scheme;
			_host = uri.Host;
			_port = uri.Port; // like .NET: also the port of the scheme, which ToString then shows
			_path = uri.AbsolutePath;
			_query = uri.Query;
			_fragment = uri.Fragment;

			string userInfo = uri.UserInfo;
			int colon = userInfo.IndexOf(':');
			_userName = colon < 0 ? userInfo : userInfo.Substring(0, colon);
			_password = colon < 0 ? string.Empty : userInfo.Substring(colon + 1);
		}

		public string Scheme
		{
			get => _scheme;
			set
			{
				value ??= string.Empty;
				int colon = value.IndexOf(':');
				if (colon >= 0) value = value.Substring(0, colon);
				if (value.Length != 0 && !Uri.CheckSchemeName(value)) throw new ArgumentException("Invalid URI: The URI scheme is not valid.", "value");
				_scheme = value.ToLowerInvariant();
			}
		}

		public string Host
		{
			get => _host;
			set
			{
				value ??= string.Empty;

				// an IPv6 address gets its brackets
				if (value.IndexOf(':') >= 0 && value.Length != 0 && value[0] != '[') value = "[" + value + "]";
				_host = value;
			}
		}

		/// <summary>The port; -1 for the one of the scheme.</summary>
		public int Port
		{
			get => _port;
			set
			{
				if (value < -1 || value > 65535) throw new ArgumentOutOfRangeException("value");
				_port = value;
			}
		}

		public string Path
		{
			get => _path;
			set
			{
				if (string.IsNullOrEmpty(value)) value = "/";
				_path = Uri.EscapeUriString(value.Replace('\\', '/'));
			}
		}

		/// <summary>The query with its '?', or an empty string.</summary>
		public string Query
		{
			get => _query;
			set
			{
				value ??= string.Empty;
				if (value.Length != 0 && value[0] != '?') value = "?" + value;
				_query = value;
			}
		}

		/// <summary>The fragment with its '#', or an empty string.</summary>
		public string Fragment
		{
			get => _fragment;
			set
			{
				value ??= string.Empty;
				if (value.Length != 0 && value[0] != '#') value = "#" + value;
				_fragment = value;
			}
		}

		public string UserName
		{
			get => _userName;
			set => _userName = value ?? string.Empty;
		}

		public string Password
		{
			get => _password;
			set => _password = value ?? string.Empty;
		}

		public Uri Uri => new Uri(ToString());

		public override string ToString()
		{
			if (_userName.Length == 0 && _password.Length != 0) throw new UriFormatException("Invalid URI: The username:password construct is badly formed.");

			StringBuilder result = new StringBuilder();
			result.Append(_scheme);
			if (_scheme.Length != 0) result.Append(_host.Length != 0 || _scheme == "file" || _scheme == "http" || _scheme == "https" ? "://" : ":");

			if (_userName.Length != 0)
			{
				result.Append(_userName);
				if (_password.Length != 0) result.Append(':').Append(_password);
				result.Append('@');
			}
			result.Append(_host);
			if (_port >= 0 && _host.Length != 0) result.Append(':').Append(_port);

			if (_host.Length != 0 && _path.Length != 0 && _path[0] != '/') result.Append('/');
			result.Append(_path).Append(_query).Append(_fragment);
			return result.ToString();
		}

		public override bool Equals(object? rparam) => rparam != null && Uri.Equals(rparam.ToString());
		public override int GetHashCode() => Uri.GetHashCode();
	}
}
