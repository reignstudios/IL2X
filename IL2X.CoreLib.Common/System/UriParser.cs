namespace System
{
	/// <summary>
	/// The schemes <see cref="Uri"/> knows, and the ones a program registers a parser for.
	///
	/// A URI of a scheme with a registered parser keeps its host as it is written (other hosts are put in
	/// lower case), and has no query or no fragment when the options of the parser say so: '?' and '#' are
	/// characters of its path then.
	///
	/// Deviations from .NET:
	/// - The other options of <see cref="GenericUriParser"/> change nothing: a URI whose scheme is followed
	///   by "//" has a host and a path, user information and a port are accepted, and the path is
	///   normalized as for any scheme.
	/// - The methods a parser can override are missing, and so are the parsers of the single schemes
	///   (HttpStyleUriParser and the others).
	/// </summary>
	public abstract class UriParser
	{
		private static readonly object s_lock = new object();

		private bool _registered;

		/// <summary>The options of a <see cref="GenericUriParser"/>; 0 for other parsers.</summary>
		internal int Options;

		protected UriParser()
		{
		}

		public static bool IsKnownScheme(string schemeName)
		{
			if (schemeName == null) throw new ArgumentNullException("schemeName");
			if (!IsValidSchemeName(schemeName)) throw new ArgumentOutOfRangeException("schemeName");

			string scheme = schemeName.ToLowerInvariant();
			return IsBuiltIn(scheme) || IsRegistered(scheme);
		}

		public static void Register(UriParser uriParser, string schemeName, int defaultPort)
		{
			if (uriParser == null) throw new ArgumentNullException("uriParser");
			if (schemeName == null) throw new ArgumentNullException("schemeName");
			if (schemeName.Length == 1) throw new ArgumentOutOfRangeException("schemeName");
			if (!IsValidSchemeName(schemeName)) throw new ArgumentOutOfRangeException("schemeName");
			if ((defaultPort >= 0xFFFF || defaultPort < 0) && defaultPort != -1) throw new ArgumentOutOfRangeException("defaultPort");

			string scheme = schemeName.ToLowerInvariant();
			lock (s_lock)
			{
				if (uriParser._registered) throw new InvalidOperationException("The URI parser instance passed in has already been registered.");
				if (IsBuiltIn(scheme) || IsRegistered(scheme))
				{
					throw new InvalidOperationException("A URI scheme name '" + scheme + "' already has a registered custom parser.");
				}
				uriParser._registered = true;

				// Uri reads the array without the lock: it is replaced as a whole
				Uri.ParserEntry[]? old = Uri.s_parsers;
				int count = old == null ? 0 : old.Length;
				var parsers = new Uri.ParserEntry[count + 1];
				for (int i = 0; i != count; ++i) parsers[i] = old![i];
				parsers[count] = new Uri.ParserEntry(scheme, uriParser.Options);
				Uri.s_parsers = parsers;
			}
		}

		private static bool IsRegistered(string scheme)
		{
			Uri.ParserEntry[]? parsers = Uri.s_parsers;
			if (parsers == null) return false;
			for (int i = 0; i != parsers.Length; ++i)
			{
				if (parsers[i].Scheme == scheme) return true;
			}
			return false;
		}

		private static bool IsValidSchemeName(string name)
		{
			if (name.Length == 0 || !IsLetter(name[0])) return false;
			for (int i = 1; i != name.Length; ++i)
			{
				char c = name[i];
				if (!IsLetter(c) && !(c >= '0' && c <= '9') && c != '+' && c != '-' && c != '.') return false;
			}
			return true;
		}

		private static bool IsLetter(char c) => (uint)((c | 0x20) - 'a') <= 'z' - 'a';

		private static bool IsBuiltIn(string scheme)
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
				case "news":
				case "mailto":
				case "uuid":
				case "telnet":
				case "ldap":
				case "net.tcp":
				case "net.pipe":
				case "vsmacros":
					return true;
				default:
					return false;
			}
		}
	}

	[Flags]
	public enum GenericUriParserOptions
	{
		Default = 0x0,
		GenericAuthority = 0x1,
		AllowEmptyAuthority = 0x2,
		NoUserInfo = 0x4,
		NoPort = 0x8,
		NoQuery = 0x10,
		NoFragment = 0x20,
		DontConvertPathBackslashes = 0x40,
		DontCompressPath = 0x80,
		DontUnescapePathDotsAndSlashes = 0x100,
		Idn = 0x200,
		IriParsing = 0x400
	}

	/// <summary>A parser for a scheme with a host and a path; see <see cref="UriParser"/> for what it does here.</summary>
	public class GenericUriParser : UriParser
	{
		public GenericUriParser(GenericUriParserOptions options)
		{
			Options = (int)options;
		}
	}
}
