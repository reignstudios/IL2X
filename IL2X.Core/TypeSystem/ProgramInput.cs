using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;

namespace IL2X.Core.TypeSystem;

public enum ProgramInputKind
{
	/// <summary>An assembly with an entry point: the .dll of a program, or the .exe of a .NET Framework program.</summary>
	Assembly,

	/// <summary>The native launcher of a program (App.exe on Windows, App elsewhere) that starts the assembly next to it.</summary>
	Launcher,

	/// <summary>A single-file app: a launcher with the assemblies of the program inside.</summary>
	SingleFile
}

/// <summary>
/// The program the compiler was given, which is one of three things on disk (see <see cref="ProgramInputKind"/>).
/// A program is usually known by its executable, and a single-file app has nothing else, so the compiler takes
/// that file as well as the assembly and finds the assemblies from there.
///
/// A program that is published self-contained carries the .NET runtime with it, next to it or inside its
/// single file. Those assemblies are not part of the program for IL2X: the core library takes their place, as it
/// does for a program that uses an installed runtime. Which assemblies they are is taken from the .deps.json
/// of the program, which lists them as the 'runtimepack' libraries.
/// </summary>
public sealed class ProgramInput
{
	/// <summary>Assemblies of the runtime that do not have a name starting with 'System.'.</summary>
	private static readonly string[] runtimeAssemblyNames =
	[
		"mscorlib", "netstandard", "System", "WindowsBase", "Microsoft.CSharp", "Microsoft.VisualBasic", "Microsoft.VisualBasic.Core",
		"Microsoft.Win32.Primitives", "Microsoft.Win32.Registry"
	];

	private ProgramInput(string path, ProgramInputKind kind)
	{
		Path = path;
		Kind = kind;
		Directory = System.IO.Path.GetDirectoryName(path)!;
	}

	/// <summary>The file that was given.</summary>
	public string Path { get; }

	public ProgramInputKind Kind { get; }

	/// <summary>The directory of the program: assemblies it references are looked for here.</summary>
	public string Directory { get; }

	/// <summary>The file of the assembly with the entry point; null when it is inside a single-file app.</summary>
	public string? AssemblyPath { get; private init; }

	/// <summary>The files of a single-file app, otherwise null.</summary>
	public SingleFileBundle? Bundle { get; private init; }

	/// <summary>The assembly with the entry point inside <see cref="Bundle"/>.</summary>
	public BundleFile? BundleAssembly { get; private init; }

	/// <summary>
	/// Simple names of the assemblies of the .NET runtime that the program carries with it (empty for a program
	/// that uses an installed runtime). References to them mean the core library.
	/// </summary>
	public IReadOnlySet<string> RuntimeAssemblies { get; private init; } = new HashSet<string>();

	/// <summary>The file name of the assembly with the entry point.</summary>
	public string AssemblyName => AssemblyPath != null ? System.IO.Path.GetFileName(AssemblyPath) : BundleAssembly!.RelativePath;

	/// <summary>Finds out what a file is. Throws <see cref="CompilationException"/> when it is no program IL2X can compile.</summary>
	public static ProgramInput Open(string path)
	{
		string fullPath = System.IO.Path.GetFullPath(path);
		if (!File.Exists(fullPath)) throw new FileNotFoundException($"File not found: {fullPath}", fullPath);
		string directory = System.IO.Path.GetDirectoryName(fullPath)!;
		string fileName = System.IO.Path.GetFileName(fullPath);

		if (IsAssembly(fullPath, out _))
		{
			return new ProgramInput(fullPath, ProgramInputKind.Assembly)
			{
				AssemblyPath = fullPath,
				RuntimeAssemblies = RuntimeAssembliesNextTo(fullPath)
			};
		}

		// ---- a single-file app ----
		var bundle = SingleFileBundle.TryOpen(fullPath);
		if (bundle != null)
		{
			var deps = bundle.Files.FirstOrDefault(file => file.Kind == BundleFileKind.DepsJson);
			var runtime = RuntimeAssembliesOf(deps != null ? bundle.Read(deps) : null);
			if (runtime.Count == 0 && bundle.FindAssembly("System.Private.CoreLib") != null)
			{
				runtime = RuntimeAssembliesAmong(bundle.Assemblies.Where(file => !file.RelativePath.Contains('/'))
					.Select(file => System.IO.Path.GetFileNameWithoutExtension(file.RelativePath)));
			}

			// The launcher names the assembly it starts; it is the name of the launcher unless that was renamed.
			// The launcher of a self-contained app is the runtime as well and names assemblies of that too.
			BundleFile? assembly = null;
			foreach (string candidate in EmbeddedAssemblyPaths(bundle.ReadHost()).Concat(AssemblyNamesOf(fileName)))
			{
				var file = bundle.Find(candidate);
				if (file == null || file.Kind != BundleFileKind.Assembly || runtime.Contains(System.IO.Path.GetFileNameWithoutExtension(file.RelativePath))) continue;
				if (!IsAssembly(new MemoryStream(bundle.Read(file)), out bool hasEntryPoint) || !hasEntryPoint) continue;
				assembly = file;
				break;
			}
			if (assembly == null)
			{
				throw new CompilationException($"'{fullPath}' is a single-file app, but the assembly it starts was not found among the {bundle.Files.Count} files in it "
					+ $"(looked for {string.Join(", ", AssemblyNamesOf(fileName).Select(name => "'" + name + "'"))})");
			}
			return new ProgramInput(fullPath, ProgramInputKind.SingleFile) { Bundle = bundle, BundleAssembly = assembly, RuntimeAssemblies = runtime };
		}

		// ---- a launcher: the assembly is next to it ----
		byte[] launcher = ReadStart(fullPath, MaxLauncherSize);
		foreach (string candidate in EmbeddedAssemblyPaths(launcher).Concat(AssemblyNamesOf(fileName)))
		{
			string assemblyPath;
			try
			{
				assemblyPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(directory, candidate));
			}
			catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
			{
				continue; // bytes of the launcher that only looked like a path
			}

			if (File.Exists(assemblyPath) && IsAssembly(assemblyPath, out bool hasEntryPoint) && hasEntryPoint)
			{
				return new ProgramInput(fullPath, ProgramInputKind.Launcher)
				{
					AssemblyPath = assemblyPath,
					RuntimeAssemblies = RuntimeAssembliesNextTo(assemblyPath)
				};
			}
		}

		throw new CompilationException($"'{fullPath}' is not a .NET program IL2X can compile: it is no .NET assembly and no single-file app, and there is no assembly "
			+ $"next to it that it starts (looked for {string.Join(", ", AssemblyNamesOf(fileName).Select(name => "'" + name + "'"))}). "
			+ "A program compiled to native code (Native AOT) has no IL left to compile.");
	}

	/// <summary>Whether a file is a .NET assembly, as opposed to a native executable or something else.</summary>
	private static bool IsAssembly(string path, out bool hasEntryPoint)
	{
		using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
		return IsAssembly(stream, out hasEntryPoint);
	}

	private static bool IsAssembly(Stream stream, out bool hasEntryPoint)
	{
		hasEntryPoint = false;
		try
		{
			using var reader = new PEReader(stream);
			if (!reader.HasMetadata) return false;
			hasEntryPoint = reader.PEHeaders.CorHeader is { EntryPointTokenOrRelativeVirtualAddress: not 0 };
			return true;
		}
		catch (Exception exception) when (exception is BadImageFormatException or EndOfStreamException or InvalidOperationException)
		{
			return false;
		}
	}

	/// <summary>A launcher is a few hundred kilobytes; a file that is something else entirely is not read as a whole.</summary>
	private const int MaxLauncherSize = 64 << 20;

	private static byte[] ReadStart(string path, int maxLength)
	{
		using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
		var data = new byte[(int)Math.Min(stream.Length, maxLength)];
		stream.ReadExactly(data);
		return data;
	}

	/// <summary>The names the assembly of a launcher has by default: App.dll for App.exe (Windows) and for App (elsewhere).</summary>
	private static IEnumerable<string> AssemblyNamesOf(string launcherName)
	{
		string withoutExtension = System.IO.Path.GetFileNameWithoutExtension(launcherName);
		if (launcherName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return [withoutExtension + ".dll"];

		// without .exe a dot belongs to the name: My.App starts My.App.dll
		return withoutExtension == launcherName ? [launcherName + ".dll"] : [launcherName + ".dll", withoutExtension + ".dll"];
	}

	/// <summary>
	/// A launcher holds the path of the assembly it starts, relative to itself, as zero-terminated UTF-8 text.
	/// Where is not part of any format, so these are all texts in it that end in '.dll': the caller looks which
	/// one is an assembly of the program (the others are names of native libraries the launcher uses).
	/// </summary>
	private static List<string> EmbeddedAssemblyPaths(ReadOnlySpan<byte> launcher)
	{
		const int MaxLength = 1024; // the size of the buffer in the launcher
		var paths = new List<string>();
		ReadOnlySpan<byte> ending = ".dll\0"u8;

		int start = 0;
		while (start < launcher.Length)
		{
			int index = launcher[start..].IndexOf(ending);
			if (index < 0) break;
			int end = start + index + ending.Length - 1;
			int begin = end;
			while (begin > 0 && end - begin < MaxLength && launcher[begin - 1] >= 0x20) --begin;

			if (end - begin > ".dll".Length && end - begin < MaxLength)
			{
				string path = Encoding.UTF8.GetString(launcher[begin..end]);
				if (!path.Contains('\uFFFD') && !paths.Contains(path)) paths.Add(path);
			}
			start = end + 1;
		}
		return paths;
	}

	// ---- the assemblies of the runtime in a self-contained program ----

	private static IReadOnlySet<string> RuntimeAssembliesNextTo(string assemblyPath)
	{
		string directory = System.IO.Path.GetDirectoryName(assemblyPath)!;
		string depsPath = System.IO.Path.Combine(directory, System.IO.Path.GetFileNameWithoutExtension(assemblyPath) + ".deps.json");
		var runtime = RuntimeAssembliesOf(File.Exists(depsPath) ? File.ReadAllBytes(depsPath) : null);

		// without that file (it is optional), the core library of .NET next to the program says the same
		if (runtime.Count == 0 && File.Exists(System.IO.Path.Combine(directory, "System.Private.CoreLib.dll")))
		{
			runtime = RuntimeAssembliesAmong(System.IO.Directory.EnumerateFiles(directory, "*.dll").Select(System.IO.Path.GetFileNameWithoutExtension)!);
		}
		return runtime;
	}

	/// <summary>The assemblies a .deps.json lists as part of a runtime pack: the runtime a self-contained program was published with.</summary>
	private static IReadOnlySet<string> RuntimeAssembliesOf(byte[]? depsJson)
	{
		var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (depsJson == null) return names;

		try
		{
			// "targets": { "<framework>/<runtime>": { "runtimepack.<name>/<version>": { "runtime": { "<file>.dll": { ... } } } } }
			using var document = JsonDocument.Parse(depsJson, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
			if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("targets", out var targets) || targets.ValueKind != JsonValueKind.Object) return names;

			foreach (var target in targets.EnumerateObject())
			{
				if (target.Value.ValueKind != JsonValueKind.Object) continue;
				foreach (var library in target.Value.EnumerateObject())
				{
					if (!library.Name.StartsWith("runtimepack.", StringComparison.OrdinalIgnoreCase) || library.Value.ValueKind != JsonValueKind.Object) continue;
					if (!library.Value.TryGetProperty("runtime", out var files) || files.ValueKind != JsonValueKind.Object) continue;
					foreach (var file in files.EnumerateObject()) names.Add(System.IO.Path.GetFileNameWithoutExtension(file.Name));
				}
			}
		}
		catch (JsonException)
		{
			// not what decides whether the program can be compiled
		}
		return names;
	}

	/// <summary>Without a list: the assemblies that have a name of the .NET base class library.</summary>
	private static IReadOnlySet<string> RuntimeAssembliesAmong(IEnumerable<string> names)
	{
		var runtime = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string name in names)
		{
			if (name.StartsWith("System.", StringComparison.OrdinalIgnoreCase) || runtimeAssemblyNames.Contains(name, StringComparer.OrdinalIgnoreCase)) runtime.Add(name);
		}
		return runtime;
	}
}
