using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;

namespace IL2X.Core.Toolchains;

/// <summary>
/// The version a value of <c>--compiler</c> names behind the name of the compiler (<c>msvc-14.29</c>,
/// <c>clang-22</c>, <c>gcc-16.2.1</c>): one to three numbers. A compiler of the machine is of that version
/// when its own version begins with these numbers, so <c>msvc-14</c> is every Visual C++ 14 and
/// <c>msvc-14.29</c> every 14.29. Among the compilers that are, the newest one builds. A name without a
/// version (<c>msvc</c>) is the newest compiler of the machine that builds for the platform.
///
/// The versions are those the compilers of the machine report, never a list of IL2X: an update of a compiler
/// is a new version without a change here.
/// </summary>
public sealed class CompilerVersion : IEquatable<CompilerVersion>
{
	private readonly int[] parts;

	private CompilerVersion(int[] parts) => this.parts = parts;

	/// <summary>The numbers of the version, one to three.</summary>
	public IReadOnlyList<int> Parts => parts;

	/// <summary>Reads "14", "14.29" or "14.29.30133"; null for any other text.</summary>
	public static CompilerVersion? Parse(string text)
	{
		string[] texts = text.Split('.');
		if (texts.Length is < 1 or > 3) return null;
		var numbers = new int[texts.Length];
		for (int i = 0; i < texts.Length; ++i)
		{
			if (texts[i].Length is 0 or > 9 || !texts[i].All(char.IsAsciiDigit)) return null;
			numbers[i] = int.Parse(texts[i], CultureInfo.InvariantCulture);
		}
		return new CompilerVersion(numbers);
	}

	/// <summary>Whether a compiler of the version <paramref name="installed"/> is one of this version.</summary>
	public bool Matches(Version installed)
	{
		if (parts[0] != installed.Major) return false;
		if (parts.Length > 1 && parts[1] != installed.Minor) return false;
		return parts.Length <= 2 || parts[2] == installed.Build;
	}

	public bool Equals(CompilerVersion? other) => other != null && parts.AsSpan().SequenceEqual(other.parts);
	public override bool Equals(object? obj) => Equals(obj as CompilerVersion);
	public override int GetHashCode() => ToString().GetHashCode(StringComparison.Ordinal);
	public override string ToString() => string.Join(".", parts.Select(part => part.ToString(CultureInfo.InvariantCulture)));
}

/// <summary>A compiler of this machine with the version it reports.</summary>
public sealed record InstalledCompiler(string Path, Version Version);

/// <summary>
/// The compilers of this machine a version of <c>--compiler</c> is matched against: every Clang and every GCC
/// that is found where such a compiler is looked for, each asked for its version once.
/// </summary>
public static class InstalledCompilers
{
	private static readonly ConcurrentDictionary<string, Version?> versions = new(StringComparer.Ordinal);

	/// <summary>
	/// The version a Clang reports ("clang version 22.1.3", whatever stands in front of it: the Clang of Apple
	/// counts its own versions, and those are the ones a name of <c>--compiler</c> means there). Null when it
	/// does not say.
	/// </summary>
	public static Version? VersionOfClang(string path, IReadOnlyDictionary<string, string>? environment = null) => versions.GetOrAdd("clang|" + path, _ =>
	{
		var (exitCode, output) = ToolRunner.Run(path, "--version", System.IO.Path.GetDirectoryName(path) is { Length: > 0 } directory ? directory : ".", environment);
		Match match = Regex.Match(output, @"clang version (\d+)\.(\d+)\.(\d+)");
		return exitCode == 0 && match.Success ? Read(match) : null;
	});

	/// <summary>The version a GCC reports (16.2.1), or null when it does not say.</summary>
	public static Version? VersionOfGcc(string path) => versions.GetOrAdd("gcc|" + path, _ =>
	{
		string directory = System.IO.Path.GetDirectoryName(path) is { Length: > 0 } found ? found : ".";
		// a GCC before 7 does not know the first option and prints its whole version for the second
		foreach (string option in new[] { "-dumpfullversion", "-dumpversion" })
		{
			var (exitCode, output) = ToolRunner.Run(path, option, directory);
			Match match = Regex.Match(output.Trim(), @"^(\d+)\.(\d+)\.(\d+)");
			if (exitCode == 0 && match.Success) return Read(match);
		}
		return null;
	});

	private static Version Read(Match match) => new(
		int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
		int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture),
		int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture));

	/// <summary>
	/// Every file in the directories of the PATH that is named <paramref name="name"/> or
	/// <paramref name="name"/> with a version behind it (<c>gcc-14</c>, <c>clang-19</c>, the names
	/// distributions give a compiler that is installed beside another), in the order of the PATH, each file once.
	/// </summary>
	public static IReadOnlyList<string> OnPath(string name)
	{
		var found = new List<string>();
		var seen = new HashSet<string>(StringComparer.Ordinal);
		string extension = OperatingSystem.IsWindows() ? ".exe" : "";
		var withVersion = new Regex("^" + Regex.Escape(name) + @"-\d+(\.\d+)*" + Regex.Escape(extension) + "$", RegexOptions.CultureInvariant);
		foreach (string entry in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(System.IO.Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
		{
			string directory = entry.Trim().Trim('"');
			string[] files;
			try
			{
				if (!Directory.Exists(directory)) continue;
				files = Directory.GetFiles(directory, name + "*");
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
			{
				continue; // an entry of the PATH that cannot be read has no compiler
			}
			Array.Sort(files, StringComparer.Ordinal);
			foreach (string file in files)
			{
				string fileName = System.IO.Path.GetFileName(file);
				if (fileName != name + extension && !withVersion.IsMatch(fileName)) continue;
				if (seen.Add(RealPath(file))) found.Add(file);
			}
		}
		return found;
	}

	/// <summary>The file a path leads to behind its links (/usr/bin/gcc and /usr/bin/gcc-12 are one compiler).</summary>
	public static string RealPath(string path)
	{
		try
		{
			return File.ResolveLinkTarget(path, returnFinalTarget: true)?.FullName ?? System.IO.Path.GetFullPath(path);
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return System.IO.Path.GetFullPath(path);
		}
	}

	/// <summary>
	/// The compiler a name without a version means on Linux and macOS: the newest of what the PATH has under
	/// the name (<see cref="OnPath"/>), among those of one version the first. A PATH with one such compiler
	/// has that one, and it is not asked for its version. Null when the PATH has none.
	/// </summary>
	public static string? NewestOnPath(string name, Func<string, Version?> versionOf)
	{
		var files = OnPath(name);
		if (files.Count <= 1) return files.Count == 0 ? null : files[0];
		string best = files[0];
		Version? newest = versionOf(best);
		foreach (string file in files.Skip(1))
		{
			if (versionOf(file) is { } version && (newest == null || version > newest)) (best, newest) = (file, version);
		}
		return best;
	}

	/// <summary>The newest of <paramref name="compilers"/> that is of a version; among those of one version the first.</summary>
	public static InstalledCompiler? Newest(IEnumerable<InstalledCompiler> compilers, CompilerVersion version)
	{
		InstalledCompiler? best = null;
		foreach (var compiler in compilers)
		{
			if (version.Matches(compiler.Version) && (best == null || compiler.Version > best.Version)) best = compiler;
		}
		return best;
	}

	/// <summary>The versions of compilers for a message, the newest first, each once: "22.1.3, 15.0.6", or "none".</summary>
	public static string Versions(IEnumerable<InstalledCompiler> compilers)
	{
		var all = compilers.Select(compiler => compiler.Version).Distinct().OrderByDescending(version => version).Select(version => version.ToString()).ToList();
		return all.Count == 0 ? "none" : string.Join(", ", all);
	}
}
