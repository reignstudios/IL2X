using System.Collections.Generic;

namespace System.Text.RegularExpressions
{
	// Regular expressions for IL2X: the pattern is read into a small program that a matcher with backtracking
	// runs (RegexProgram.cs), the way the interpreter of .NET does. There is no compilation to code and no
	// source generator.
	//
	// What is there: characters and escapes (\t \n \xHH \uHHHH \cX, octal), classes with ranges, negation,
	// \d \w \s, \p{category}, some \p{IsBlock} and subtraction, the anchors ^ $ \A \Z \z \G \b \B, groups with
	// and without capture, names, alternation, greedy and lazy quantifiers, references to groups, look ahead,
	// look behind, atomic groups, the options in the pattern ((?imnsx-imnsx)) and comments.
	//
	// DEVIATIONS from .NET:
	//  - RegexOptions.RightToLeft, balancing groups and conditional expressions throw NotSupportedException.
	//  - RegexOptions.Compiled, CultureInvariant and NonBacktracking are accepted and change nothing: the pattern
	//    is always interpreted with backtracking, and letters without case are compared with the invariant culture.
	//  - There is no time limit for a match; MatchTimeout is kept only.
	//  - A group has its last capture only (Group.Captures).
	//  - The pattern of a look behind is matched from left to right.

	[Flags]
	public enum RegexOptions
	{
		None = 0,
		IgnoreCase = 1,
		Multiline = 2,
		ExplicitCapture = 4,
		Compiled = 8,
		Singleline = 16,
		IgnorePatternWhitespace = 32,
		RightToLeft = 64,
		ECMAScript = 256,
		CultureInvariant = 512,
		NonBacktracking = 1024
	}

	/// <summary>Gives the text that replaces a match.</summary>
	public delegate string MatchEvaluator(Match match);

	/// <summary>The error of a match that took longer than allowed. IL2X never throws it: matches have no time limit.</summary>
	public class RegexMatchTimeoutException : TimeoutException
	{
		public RegexMatchTimeoutException() { }
		public RegexMatchTimeoutException(string message) : base(message) { }
		public RegexMatchTimeoutException(string message, Exception inner) : base(message, inner) { }

		public RegexMatchTimeoutException(string regexInput, string regexPattern, TimeSpan matchTimeout)
			: base("The Regex engine has timed out while trying to match a pattern to an input string.")
		{
			Input = regexInput;
			Pattern = regexPattern;
			MatchTimeout = matchTimeout;
		}

		public string Input { get; } = "";
		public string Pattern { get; } = "";
		public TimeSpan MatchTimeout { get; } = TimeSpan.FromTicks(-1);
	}

	/// <summary>A regular expression.</summary>
	public class Regex
	{
		public static readonly TimeSpan InfiniteMatchTimeout = System.Threading.Timeout.InfiniteTimeSpan;

		private static int s_cacheSize = 15;
		private static readonly Dictionary<string, Regex> s_cache = new Dictionary<string, Regex>();

		private readonly string _pattern;
		private readonly RegexOptions _options;
		private readonly TimeSpan _timeout;
		private readonly RegexProgram _program;

		// the matcher of the last search, for the next one (one search at a time uses it)
		private RegexRunner? _runner;

		public Regex(string pattern) : this(pattern, RegexOptions.None, InfiniteMatchTimeout)
		{
		}

		public Regex(string pattern, RegexOptions options) : this(pattern, options, InfiniteMatchTimeout)
		{
		}

		public Regex(string pattern, RegexOptions options, TimeSpan matchTimeout)
		{
			if (pattern == null) throw new ArgumentNullException(nameof(pattern));
			if (((int)options & ~0x77F) != 0) throw new ArgumentOutOfRangeException(nameof(options));
			if ((options & RegexOptions.ECMAScript) != 0 &&
				(options & ~(RegexOptions.ECMAScript | RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled | RegexOptions.CultureInvariant)) != 0)
			{
				throw new ArgumentOutOfRangeException(nameof(options));
			}
			if (matchTimeout != InfiniteMatchTimeout && (matchTimeout <= TimeSpan.Zero || matchTimeout.TotalMilliseconds > int.MaxValue))
			{
				throw new ArgumentOutOfRangeException(nameof(matchTimeout));
			}
			if ((options & RegexOptions.RightToLeft) != 0)
			{
				throw new NotSupportedException("IL2X: RegexOptions.RightToLeft is not supported.");
			}

			_pattern = pattern;
			_options = options;
			_timeout = matchTimeout;
			_program = new RegexProgram(pattern, options);
		}

		/// <summary>The expression of a pattern for the static methods; the last ones are kept.</summary>
		private static Regex Cached(string pattern, RegexOptions options)
		{
			if (pattern == null) throw new ArgumentNullException(nameof(pattern));
			string key = ((int)options).ToString() + ":" + pattern;
			lock (s_cache)
			{
				Regex? regex;
				if (s_cache.TryGetValue(key, out regex)) return regex!;
			}

			var created = new Regex(pattern, options);
			lock (s_cache)
			{
				if (s_cache.Count >= s_cacheSize) s_cache.Clear();
				if (s_cacheSize > 0) s_cache[key] = created;
			}
			return created;
		}

		public RegexOptions Options => _options;

		public bool RightToLeft => false;

		public TimeSpan MatchTimeout => _timeout;

		/// <summary>How many expressions the static methods keep.</summary>
		public static int CacheSize
		{
			get => s_cacheSize;
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
				lock (s_cache)
				{
					s_cacheSize = value;
					if (s_cache.Count > value) s_cache.Clear();
				}
			}
		}

		public override string ToString() => _pattern;

		// ---- groups ----

		internal int GroupCount => _program.GroupNames.Length;

		public string[] GetGroupNames() => (string[])_program.GroupNames.Clone();

		public int[] GetGroupNumbers()
		{
			int[] numbers = new int[_program.GroupNames.Length];
			for (int i = 0; i != numbers.Length; ++i) numbers[i] = i;
			return numbers;
		}

		public string GroupNameFromNumber(int i)
		{
			string[] names = _program.GroupNames;
			return i >= 0 && i < names.Length ? names[i] : "";
		}

		public int GroupNumberFromName(string name)
		{
			if (name == null) throw new ArgumentNullException(nameof(name));
			string[] names = _program.GroupNames;
			for (int i = 0; i != names.Length; ++i)
			{
				if (names[i] == name) return i;
			}
			return -1;
		}

		// ---- the search ----

		/// <summary>Searches the text from begin to end for the first match that starts at a position or later.</summary>
		internal Match Run(string text, int begin, int end, int startat, RegexRunner? runner)
		{
			bool own = runner == null;
			if (own) runner = System.Threading.Interlocked.Exchange(ref _runner, null) ?? new RegexRunner(_program);

			Match match;
			if (!runner!.Scan(text, begin, end, startat)) match = System.Text.RegularExpressions.Match.Empty;
			else
			{
				int[] captures = (int[])runner.Captures.Clone();
				match = new Match(this, text, captures[0], captures[1] - captures[0], captures, begin, end);
			}

			if (own) _runner = runner;
			return match;
		}

		private static void Check(string input, int startat)
		{
			if (input == null) throw new ArgumentNullException(nameof(input));
			if (startat < 0 || startat > input.Length) throw new ArgumentOutOfRangeException(nameof(startat));
		}

		// ---- IsMatch ----

		public bool IsMatch(string input) => IsMatch(input, 0);

		public bool IsMatch(string input, int startat)
		{
			Check(input, startat);
			RegexRunner runner = System.Threading.Interlocked.Exchange(ref _runner, null) ?? new RegexRunner(_program);
			bool found = runner.Scan(input, 0, input.Length, startat);
			_runner = runner;
			return found;
		}

		public bool IsMatch(ReadOnlySpan<char> input) => IsMatch(input.ToString(), 0);

		public bool IsMatch(ReadOnlySpan<char> input, int startat) => IsMatch(input.ToString(), startat);

		public static bool IsMatch(string input, string pattern) => Cached(pattern, RegexOptions.None).IsMatch(input);

		public static bool IsMatch(string input, string pattern, RegexOptions options) => Cached(pattern, options).IsMatch(input);

		public static bool IsMatch(string input, string pattern, RegexOptions options, TimeSpan matchTimeout) => Cached(pattern, options).IsMatch(input);

		public static bool IsMatch(ReadOnlySpan<char> input, string pattern) => Cached(pattern, RegexOptions.None).IsMatch(input);

		public static bool IsMatch(ReadOnlySpan<char> input, string pattern, RegexOptions options) => Cached(pattern, options).IsMatch(input);

		// ---- Match ----

		public Match Match(string input) => Match(input, 0);

		public Match Match(string input, int startat)
		{
			Check(input, startat);
			return Run(input, 0, input.Length, startat, null);
		}

		/// <summary>Searches a part of the text; the part is the whole text for the anchors of the pattern.</summary>
		public Match Match(string input, int beginning, int length)
		{
			if (input == null) throw new ArgumentNullException(nameof(input));
			if (beginning < 0 || beginning > input.Length) throw new ArgumentOutOfRangeException(nameof(beginning));
			if (length < 0 || length > input.Length - beginning) throw new ArgumentOutOfRangeException(nameof(length));
			return Run(input, beginning, beginning + length, beginning, null);
		}

		public static Match Match(string input, string pattern) => Cached(pattern, RegexOptions.None).Match(input);

		public static Match Match(string input, string pattern, RegexOptions options) => Cached(pattern, options).Match(input);

		public static Match Match(string input, string pattern, RegexOptions options, TimeSpan matchTimeout) => Cached(pattern, options).Match(input);

		// ---- Matches ----

		public MatchCollection Matches(string input) => Matches(input, 0);

		public MatchCollection Matches(string input, int startat)
		{
			Check(input, startat);
			var matches = new List<Match>();
			var runner = new RegexRunner(_program);
			Match match = Run(input, 0, input.Length, startat, runner);
			while (match.Success)
			{
				matches.Add(match);
				int next = match.Length == 0 ? match.Index + 1 : match.Index + match.Length;
				if (next > input.Length) break;
				match = Run(input, 0, input.Length, next, runner);
			}
			return new MatchCollection(matches);
		}

		public static MatchCollection Matches(string input, string pattern) => Cached(pattern, RegexOptions.None).Matches(input);

		public static MatchCollection Matches(string input, string pattern, RegexOptions options) => Cached(pattern, options).Matches(input);

		public static MatchCollection Matches(string input, string pattern, RegexOptions options, TimeSpan matchTimeout) => Cached(pattern, options).Matches(input);

		// ---- Count ----

		public int Count(string input)
		{
			Check(input, 0);
			var runner = new RegexRunner(_program);
			int count = 0;
			int at = 0;
			while (at <= input.Length && runner.Scan(input, 0, input.Length, at))
			{
				++count;
				int from = runner.Captures[0];
				int to = runner.Captures[1];
				at = to == from ? to + 1 : to;
			}
			return count;
		}

		public int Count(ReadOnlySpan<char> input) => Count(input.ToString());

		public static int Count(string input, string pattern) => Cached(pattern, RegexOptions.None).Count(input);

		public static int Count(string input, string pattern, RegexOptions options) => Cached(pattern, options).Count(input);

		public static int Count(string input, string pattern, RegexOptions options, TimeSpan matchTimeout) => Cached(pattern, options).Count(input);

		// ---- Replace ----

		public string Replace(string input, string replacement) => Replace(input, replacement, -1, 0);

		public string Replace(string input, string replacement, int count) => Replace(input, replacement, count, 0);

		public string Replace(string input, string replacement, int count, int startat)
		{
			if (replacement == null) throw new ArgumentNullException(nameof(replacement));
			return Replace(input, new RegexReplacement(replacement, this), null, count, startat);
		}

		public string Replace(string input, MatchEvaluator evaluator) => Replace(input, evaluator, -1, 0);

		public string Replace(string input, MatchEvaluator evaluator, int count) => Replace(input, evaluator, count, 0);

		public string Replace(string input, MatchEvaluator evaluator, int count, int startat)
		{
			if (evaluator == null) throw new ArgumentNullException(nameof(evaluator));
			return Replace(input, null, evaluator, count, startat);
		}

		private string Replace(string input, RegexReplacement? replacement, MatchEvaluator? evaluator, int count, int startat)
		{
			Check(input, startat);
			if (count < -1) throw new ArgumentOutOfRangeException(nameof(count));
			if (count == 0) return input;

			var runner = new RegexRunner(_program);
			Match match = Run(input, 0, input.Length, startat, runner);
			if (!match.Success) return input;

			var result = new StringBuilder(input.Length);
			int done = 0;
			while (true)
			{
				result.Append(input, done, match.Index - done);
				done = match.Index + match.Length;
				if (replacement != null) replacement.Append(result, match);
				else result.Append(evaluator!(match));

				if (--count == 0) break;
				int next = match.Length == 0 ? match.Index + 1 : done;
				if (next > input.Length) break;
				match = Run(input, 0, input.Length, next, runner);
				if (!match.Success) break;
			}
			result.Append(input, done, input.Length - done);
			return result.ToString();
		}

		public static string Replace(string input, string pattern, string replacement) => Cached(pattern, RegexOptions.None).Replace(input, replacement);

		public static string Replace(string input, string pattern, string replacement, RegexOptions options) => Cached(pattern, options).Replace(input, replacement);

		public static string Replace(string input, string pattern, string replacement, RegexOptions options, TimeSpan matchTimeout) => Cached(pattern, options).Replace(input, replacement);

		public static string Replace(string input, string pattern, MatchEvaluator evaluator) => Cached(pattern, RegexOptions.None).Replace(input, evaluator);

		public static string Replace(string input, string pattern, MatchEvaluator evaluator, RegexOptions options) => Cached(pattern, options).Replace(input, evaluator);

		public static string Replace(string input, string pattern, MatchEvaluator evaluator, RegexOptions options, TimeSpan matchTimeout) => Cached(pattern, options).Replace(input, evaluator);

		// ---- Split ----

		public string[] Split(string input) => Split(input, 0, 0);

		public string[] Split(string input, int count) => Split(input, count, 0);

		/// <summary>The parts of the text between the matches; the groups of each match are parts too.</summary>
		public string[] Split(string input, int count, int startat)
		{
			Check(input, startat);
			if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
			if (count == 1) return new string[] { input };

			var runner = new RegexRunner(_program);
			Match match = Run(input, 0, input.Length, startat, runner);
			if (!match.Success) return new string[] { input };

			var parts = new List<string>();
			int done = 0;
			int left = count - 1;
			while (true)
			{
				parts.Add(input.Substring(done, match.Index - done));
				done = match.Index + match.Length;

				int groups = match.GroupCount;
				for (int i = 1; i < groups; ++i)
				{
					Group group = match.GroupAt(i);
					if (group.Success) parts.Add(group.Value);
				}

				if (--left == 0) break;
				int next = match.Length == 0 ? match.Index + 1 : done;
				if (next > input.Length) break;
				match = Run(input, 0, input.Length, next, runner);
				if (!match.Success) break;
			}
			parts.Add(input.Substring(done));
			return parts.ToArray();
		}

		public static string[] Split(string input, string pattern) => Cached(pattern, RegexOptions.None).Split(input);

		public static string[] Split(string input, string pattern, RegexOptions options) => Cached(pattern, options).Split(input);

		public static string[] Split(string input, string pattern, RegexOptions options, TimeSpan matchTimeout) => Cached(pattern, options).Split(input);

		// ---- Escape ----

		/// <summary>A text as a pattern that matches the text itself.</summary>
		public static string Escape(string str)
		{
			if (str == null) throw new ArgumentNullException(nameof(str));
			StringBuilder? result = null;
			for (int i = 0; i != str.Length; ++i)
			{
				char c = str[i];
				string? escaped = null;
				switch (c)
				{
					case '\\': case '*': case '+': case '?': case '|': case '{': case '[': case '(': case ')':
					case '^': case '$': case '.': case '#': case ' ':
						escaped = "\\" + c.ToString();
						break;
					case '\t': escaped = "\\t"; break;
					case '\n': escaped = "\\n"; break;
					case '\r': escaped = "\\r"; break;
					case '\f': escaped = "\\f"; break;
				}

				if (escaped == null)
				{
					if (result != null) result.Append(c);
					continue;
				}
				if (result == null)
				{
					result = new StringBuilder(str.Length + 8);
					result.Append(str, 0, i);
				}
				result.Append(escaped);
			}
			return result == null ? str : result.ToString();
		}

		/// <summary>A text without the escapes of patterns.</summary>
		public static string Unescape(string str)
		{
			if (str == null) throw new ArgumentNullException(nameof(str));
			return RegexParser.Unescape(str);
		}
	}
}
