namespace IL2X.Core.Interop;

/// <summary>
/// The P/Invoke methods that are bound by the linker instead of being looked up when they are called for the
/// first time (DirectPInvoke of .NET Native AOT). An entry names a whole library, or one function of it as
/// <c>library!function</c>. The library <c>*</c> is always direct.
///
/// The rules are those of .NET (ILCompiler's DirectPInvokeSet) with one difference: .NET compares the names
/// of libraries the way the target platform does. Here there is one rule for all of them, so that the same
/// options bind the same functions whatever the program is built for: the case of a library name is ignored, and so is the
/// extension of a shared library (".dll", ".so", ".dylib") on both sides; the name a method imports from also
/// matches without its "lib" prefix.
/// </summary>
public sealed class DirectPInvokeSet
{
	/// <summary>The library name of imports that are always bound by the linker.</summary>
	public const string AlwaysDirect = "*";

	private static readonly string[] sharedLibraryExtensions = [".dll", ".so", ".dylib"];
	private const string LibraryPrefix = "lib";

	// no set of functions: every function of the library is direct
	private readonly Dictionary<string, HashSet<string>?> entries = new(StringComparer.OrdinalIgnoreCase) { { AlwaysDirect, null } };

	/// <summary>
	/// Adds a library or a <c>library!function</c>. Returns false for text that is neither; empty text and
	/// text that starts with '#' (a comment of a list file) are skipped.
	/// </summary>
	public bool Add(string entry)
	{
		entry = entry.Trim();
		if (entry.Length == 0 || entry[0] == '#') return true;

		int separator = entry.IndexOf('!');
		if (separator < 0)
		{
			entries[WithoutExtension(entry)] = null;
			return true;
		}

		string library = entry[..separator].Trim();
		string function = entry[(separator + 1)..].Trim();
		if (library.Length == 0 || function.Length == 0) return false;

		library = WithoutExtension(library);
		if (!entries.TryGetValue(library, out var functions)) entries.Add(library, functions = new HashSet<string>(StringComparer.Ordinal));
		functions?.Add(function);
		return true;
	}

	/// <summary>
	/// Whether the linker binds a P/Invoke method, and to which symbol. For a library that is direct as a whole
	/// that is the entry point as it is declared. A single function is also found by the name Windows gives
	/// the variant for its kind of text ('W' first for UTF-16, 'A' last for ANSI) unless the method asks for
	/// the exact spelling, and the name that was found is the symbol.
	/// </summary>
	public bool TryGetSymbol(string library, string entryPoint, bool exactSpelling, bool unicode, out string symbol)
	{
		foreach (string name in LibraryNames(library))
		{
			if (!entries.TryGetValue(name, out var functions)) continue;
			if (functions == null)
			{
				symbol = entryPoint;
				return true;
			}

			foreach (string candidate in EntryPointNames(entryPoint, exactSpelling, unicode))
			{
				if (!functions.Contains(candidate)) continue;
				symbol = candidate;
				return true;
			}
		}

		symbol = "";
		return false;
	}

	private static IEnumerable<string> LibraryNames(string library)
	{
		string name = WithoutExtension(library);
		yield return name;
		if (name.Length > LibraryPrefix.Length && name.StartsWith(LibraryPrefix, StringComparison.Ordinal)) yield return name[LibraryPrefix.Length..];
	}

	private static IEnumerable<string> EntryPointNames(string entryPoint, bool exactSpelling, bool unicode)
	{
		if (!exactSpelling && unicode) yield return entryPoint + "W";
		yield return entryPoint;
		if (!exactSpelling && !unicode) yield return entryPoint + "A";
	}

	private static string WithoutExtension(string library)
	{
		foreach (string extension in sharedLibraryExtensions)
		{
			if (library.Length > extension.Length && library.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) return library[..^extension.Length];
		}
		return library;
	}
}
