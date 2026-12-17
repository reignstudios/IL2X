namespace IL2X.Core.Emitters.C.Toolchains;

/// <summary>
/// The functions of an asm.js module that are too large for Firefox, read from the JavaScript fastcomp wrote.
///
/// Firefox compiles a module as asm.js or not at all: when it cannot compile one function, the whole module
/// runs as ordinary JavaScript, and Firefox does not say so. Two things stop it:
///
/// - Memory. Its compiler takes about 4 GB for a function of 1 MB and 13 GB for one of 1.8 MB, and it
///   compiles several functions of a module at the same time. See <see cref="FirefoxFunctionSize"/>.
/// - A fixed limit of 50,000 local variables (parameters included) in one function. The local variables
///   are not those of the C function: fastcomp writes one for every value the function computes, and its
///   JavaScript optimizer merges the ones that are never in use at the same time.
///
/// DOCS.md ("asm.js") has the measurements.
/// </summary>
internal static class AsmJsModule
{
	/// <summary>The fixed limit of Firefox for the local variables of one function.</summary>
	public const int FirefoxLocalsLimit = 50000;

	/// <summary>
	/// The size in characters of the output from which a function is reported: 0.9 MB. Firefox 147.0.4 on a
	/// machine with 32 GB and 20 processors did not compile the test Vectors while it had ten functions of
	/// 0.93 to 0.98 MB (past 17 GB in five seconds), and no program with one function of 1.87 MB or more
	/// (past 16 GB). A single function of 0.97 MB took it 4.4 GB.
	/// </summary>
	public const int FirefoxFunctionSize = 9 * 1024 * 1024 / 10;

	private const string FunctionsStart = "// EMSCRIPTEN_START_FUNCS";
	private const string FunctionsEnd = "// EMSCRIPTEN_END_FUNCS";

	/// <summary>
	/// The functions of the module in <paramref name="script"/> that Firefox may not compile, largest first,
	/// under their C names: those of <see cref="FirefoxFunctionSize"/> or more, and those with more local
	/// variables than <see cref="FirefoxLocalsLimit"/>.
	/// </summary>
	/// <param name="symbols">
	/// The lines of the symbol map of emcc ("short:_name"), for output whose names the optimizer shortened.
	/// </param>
	public static List<CLargeFunction> LargeFunctions(string script, IEnumerable<string> symbols)
	{
		var large = new List<CLargeFunction>();
		int start = script.IndexOf(FunctionsStart, StringComparison.Ordinal);
		int end = start < 0 ? -1 : script.IndexOf(FunctionsEnd, start, StringComparison.Ordinal);
		if (end < 0) return large;

		// asm.js has no strings and no nested functions: every "function " in there starts a function of the module
		const string keyword = "function ";
		int at = script.IndexOf(keyword, start, StringComparison.Ordinal);
		while (at >= 0 && at < end)
		{
			int next = script.IndexOf(keyword, at + keyword.Length, StringComparison.Ordinal);
			int functionEnd = next < 0 || next > end ? end : next;
			int open = script.IndexOf('(', at);
			int close = open < 0 ? -1 : script.IndexOf(')', open);
			int body = close < 0 ? -1 : script.IndexOf('{', close);
			if (body < 0 || body > functionEnd) break;

			int size = functionEnd - at;
			string name = script[(at + keyword.Length)..open].Trim();
			int parameters = script.AsSpan(open + 1, close - open - 1).IsWhiteSpace() ? 0 : Count(script, open, close, ',') + 1;
			int locals = parameters + Variables(script, body + 1, functionEnd, parameters);
			if (size >= FirefoxFunctionSize || locals > FirefoxLocalsLimit) large.Add(new CLargeFunction(name, size, locals));
			at = next;
		}
		if (large.Count == 0) return large;

		var names = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (string line in symbols)
		{
			int colon = line.IndexOf(':');
			if (colon > 0) names[line[..colon]] = line[(colon + 1)..].Trim();
		}
		return large
			.Select(function => function with { Name = CName(names.GetValueOrDefault(function.Name, function.Name)) })
			.OrderByDescending(function => function.Size)
			.ThenBy(function => function.Name, StringComparer.Ordinal)
			.ToList();
	}

	/// <summary>
	/// The variables a function declares: after one statement for each parameter, which states its type,
	/// come the var statements, each a list of names with a constant.
	/// </summary>
	private static int Variables(string script, int at, int end, int parameters)
	{
		for (int i = 0; i < parameters; i++)
		{
			int semicolon = script.IndexOf(';', at);
			if (semicolon < 0 || semicolon > end) return 0;
			at = semicolon + 1;
		}

		int variables = 0;
		for (;;)
		{
			while (at < end && char.IsWhiteSpace(script[at])) at++;
			if (string.CompareOrdinal(script, at, "var ", 0, 4) != 0) return variables;
			int semicolon = script.IndexOf(';', at);
			if (semicolon < 0 || semicolon > end) return variables;
			variables += Count(script, at, semicolon, ',') + 1;
			at = semicolon + 1;
		}
	}

	private static int Count(string text, int from, int to, char character)
	{
		int count = 0;
		foreach (char c in text.AsSpan(from, to - from))
		{
			if (c == character) count++;
		}
		return count;
	}

	/// <summary>Emscripten puts '_' in front of the name of every C function.</summary>
	private static string CName(string name) => name.StartsWith('_') ? name[1..] : name;
}
