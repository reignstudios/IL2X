using System.Text.RegularExpressions;

namespace IL2X.Core.Interop;

/// <summary>What to say when a program with direct P/Invoke methods (<see cref="DirectImport"/>) does not link.</summary>
public static class DirectImportErrors
{
	// how the linkers say that nothing defines a function: link.exe, lld and wasm-ld, GNU ld, the JS linker of Emscripten
	// (the linker of macOS has a list, see below)
	private static readonly string[] MissingSymbolPhrases = ["unresolved external symbol", "undefined symbol", "undefined reference", "unresolved symbol"];

	/// <summary>
	/// A linker that does not find a function names the function and an object file, which says nothing to
	/// someone who wrote a P/Invoke method. For every function of a direct P/Invoke method that the output of
	/// a failed build reports as missing: which method it is, and what can be done. The same text for every
	/// target and compiler, so that it is given once when several of them miss the function.
	/// </summary>
	public static IEnumerable<string> DescribeMissing(IReadOnlyCollection<DirectImport> directImports, string buildOutput)
	{
		if (directImports.Count == 0) yield break;

		var lines = buildOutput.Split('\n')
			.Where(line => MissingSymbolPhrases.Any(phrase => line.Contains(phrase, StringComparison.OrdinalIgnoreCase)))
			.ToList();

		// The linker of macOS names the functions on lines of their own, in quotes, under one heading:
		//   Undefined symbols for architecture arm64:
		//     "_function", referenced from:
		bool listed = false;
		foreach (string line in buildOutput.Split('\n'))
		{
			if (line.StartsWith("Undefined symbols", StringComparison.OrdinalIgnoreCase)) listed = true;
			else if (listed && line.Length != 0 && !char.IsWhiteSpace(line[0])) listed = false;
			else if (listed && line.TrimStart().StartsWith('"')) lines.Add(line);
		}
		if (lines.Count == 0) yield break;

		foreach (var imports in directImports.GroupBy(import => import.Symbol, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal))
		{
			// the name as a whole, also the way a linker for 32 bits writes it ('_name', '_name@8', '__imp__name')
			var name = new Regex(@"(?<![A-Za-z0-9_$])(?:__imp_)?_?" + Regex.Escape(imports.Key) + @"(?:@\d+)?(?![A-Za-z0-9_$@])");
			if (!lines.Any(name.IsMatch)) continue;

			var methods = imports.Select(import => import.Method).Distinct().OrderBy(method => method.FullName, StringComparer.Ordinal).ToList();
			var first = imports.First(import => import.Method == methods[0]);
			string others = methods.Count == 1 ? "" : $" (and {methods.Count - 1} other{(methods.Count == 2 ? "" : "s")})";
			yield return $"The linker did not find the function '{imports.Key}' for the P/Invoke method '{first.Method.DeclaringType.FullName}.{first.Method.Name}'{others} "
				+ $"of the library '{first.Library}', which is bound when the program is linked (direct P/Invoke). "
				+ "Link what defines the function (--native-library, --lib or --source), "
				+ "or do not name the method with --direct-pinvoke, so that the function is looked up when the program runs.";
		}
	}
}
