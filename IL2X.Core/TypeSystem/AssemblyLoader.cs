using Mono.Cecil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// Loads assemblies with Cecil and resolves assembly references.
/// References to the .NET base class library are redirected to the core library of IL2X, which is what lets
/// assemblies compiled against the regular framework be consumed.
///
/// Every target has a core library of its own (IL2X.CoreLib.C, IL2X.CoreLib.LLVM), and a run has one: the
/// one of its target. Programs and IL2X libraries are built once, against one of them, and compiled for
/// any target, so a reference to the core library of another target means the one of the run. The core
/// libraries declare the same types and members to the outside; they differ in how they are implemented.
///
/// A reference is looked for in this order: the assemblies loaded so far, the IL2X libraries, the assemblies
/// of the .NET runtime a self-contained program carries with it (they mean the core library, see
/// <see cref="ProgramInput"/>), the files inside a single-file app, the search directories, and the names of
/// the base class library.
///
/// An IL2X library is an assembly with the name of an assembly of .NET that is compiled against a core library of IL2X
/// (System.Text.Json, ...): the parts of .NET that are not in the core library of IL2X. It takes the place of
/// the assembly of .NET whether the program was compiled against it or against the one of .NET. Libraries are
/// looked for where the core library is, in a "libraries" directory next to it, and in the directories
/// given to <see cref="AddLibraryDirectory"/>.
/// </summary>
public sealed class AssemblyLoader : IAssemblyResolver
{
	private static readonly string[] frameworkAssemblyNames = ["mscorlib", "netstandard", "System", "System.Private.CoreLib", "Microsoft.Win32.Primitives"];

	/// <summary>
	/// Assemblies that exist for programs on .NET and whose types are in the core library of IL2X: a reference
	/// to one means the core library, also when its file lies next to the program, where the build of a
	/// program against .NET puts it. System.Runtime.Intrinsics.Extensions has the intrinsics classes of IL2X
	/// that .NET does not have, with methods that throw (IL2X.Libraries/System.Runtime.Intrinsics.Extensions).
	/// </summary>
	private static readonly string[] coreLibStandIns = ["System.Runtime.Intrinsics.Extensions"];

	private readonly Dictionary<string, AssemblyDefinition> assemblies = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<string> searchDirectories = [];
	private readonly List<string> libraryDirectories = [];
	private readonly Dictionary<string, bool> libraryFiles = new(StringComparer.OrdinalIgnoreCase);
	private readonly HashSet<string> runtimeAssemblies = new(StringComparer.OrdinalIgnoreCase);
	private SingleFileBundle? bundle;
	private string? bundleSymbolDirectory;

	public AssemblyLoader(string coreLibPath)
	{
		CoreLib = Load(coreLibPath);

		string directory = Path.GetDirectoryName(Path.GetFullPath(coreLibPath))!;
		AddLibraryDirectory(directory);
		AddLibraryDirectory(Path.Combine(directory, LibraryDirectoryName));
	}

	/// <summary>Name of the directory next to the core library (and next to the compiler) that holds the IL2X libraries.</summary>
	public const string LibraryDirectoryName = "libraries";

	public AssemblyDefinition CoreLib { get; }

	/// <summary>Every assembly loaded so far, the core library included.</summary>
	public IReadOnlyCollection<AssemblyDefinition> Assemblies => assemblies.Values;

	public void AddSearchDirectory(string directory)
	{
		string fullPath = Path.GetFullPath(directory);
		if (!searchDirectories.Contains(fullPath, StringComparer.OrdinalIgnoreCase)) searchDirectories.Add(fullPath);
	}

	/// <summary>A directory IL2X libraries are looked for in (see the remarks of the class).</summary>
	public void AddLibraryDirectory(string directory)
	{
		string fullPath = Path.GetFullPath(directory);
		if (!libraryDirectories.Contains(fullPath, StringComparer.OrdinalIgnoreCase)) libraryDirectories.Add(fullPath);
	}

	/// <summary>
	/// Names of assemblies that are part of the .NET runtime although files with these names exist where the
	/// program is: references to them mean the core library.
	/// </summary>
	public void AddRuntimeAssemblyNames(IEnumerable<string> names)
	{
		foreach (string name in names) runtimeAssemblies.Add(name);
	}

	/// <summary>Makes the assemblies inside a single-file app available to references.</summary>
	/// <param name="symbolDirectory">Where the .pdb files of the app are when they are not inside it (next to the app by default).</param>
	public void SetBundle(SingleFileBundle bundle, string? symbolDirectory)
	{
		this.bundle = bundle;
		bundleSymbolDirectory = symbolDirectory;
	}

	public AssemblyDefinition Load(string path)
	{
		string fullPath = Path.GetFullPath(path);
		if (!File.Exists(fullPath)) throw new FileNotFoundException($"Assembly not found: {fullPath}", fullPath);

		var parameters = new ReaderParameters
		{
			AssemblyResolver = this,
			InMemory = true, // do not keep the file locked
			ReadSymbols = File.Exists(Path.ChangeExtension(fullPath, ".pdb"))
		};

		AssemblyDefinition assembly;
		try
		{
			assembly = AssemblyDefinition.ReadAssembly(fullPath, parameters);
		}
		catch (Exception) when (parameters.ReadSymbols)
		{
			// symbols are only used for readable local names
			parameters.ReadSymbols = false;
			assembly = AssemblyDefinition.ReadAssembly(fullPath, parameters);
		}

		if (assemblies.TryGetValue(assembly.Name.Name, out var existing)) return existing;
		assemblies.Add(assembly.Name.Name, assembly);
		return assembly;
	}

	/// <summary>Loads an assembly that is inside the single-file app given to <see cref="SetBundle"/>.</summary>
	public AssemblyDefinition Load(BundleFile file)
	{
		if (bundle == null) throw new InvalidOperationException("No single-file app was set");
		byte[] image = bundle.Read(file);

		// symbols are inside the app (IncludeAllContentForSelfExtract, or symbols marked for it) or next to it
		string symbolName = Path.ChangeExtension(file.RelativePath, ".pdb");
		byte[]? symbols = null;
		if (bundle.Find(symbolName) is { } symbolFile) symbols = bundle.Read(symbolFile);
		else if (bundleSymbolDirectory != null && File.Exists(Path.Combine(bundleSymbolDirectory, symbolName))) symbols = File.ReadAllBytes(Path.Combine(bundleSymbolDirectory, symbolName));

		AssemblyDefinition assembly;
		try
		{
			var parameters = new ReaderParameters { AssemblyResolver = this, ReadSymbols = symbols != null, SymbolStream = symbols != null ? new MemoryStream(symbols) : null };
			assembly = AssemblyDefinition.ReadAssembly(new MemoryStream(image), parameters);
		}
		catch (Exception) when (symbols != null)
		{
			// symbols are only used for readable local names
			assembly = AssemblyDefinition.ReadAssembly(new MemoryStream(image), new ReaderParameters { AssemblyResolver = this });
		}

		if (assemblies.TryGetValue(assembly.Name.Name, out var existing)) return existing;
		assemblies.Add(assembly.Name.Name, assembly);
		return assembly;
	}

	public AssemblyDefinition Resolve(AssemblyNameReference name)
	{
		if (assemblies.TryGetValue(name.Name, out var assembly)) return assembly;
		if (IsCoreLibName(name.Name) || IsCoreLibStandIn(name.Name)) return CoreLib;
		if (FindLibrary(name.Name) is { } library) return Load(library);
		if (runtimeAssemblies.Contains(name.Name)) return CoreLib;
		if (bundle?.FindAssembly(name.Name) is { } file) return Load(file);

		foreach (string directory in searchDirectories)
		{
			string candidate = Path.Combine(directory, name.Name + ".dll");
			if (File.Exists(candidate)) return Load(candidate);
		}

		if (IsFrameworkAssembly(name.Name)) return CoreLib;

		throw new AssemblyResolutionException(name);
	}

	public AssemblyDefinition Resolve(AssemblyNameReference name, ReaderParameters parameters) => Resolve(name);

	/// <summary>
	/// The assembly with a simple name: one that is loaded, or a file of that name where references are looked
	/// for, which is loaded. Null when there is none. Unlike <see cref="Resolve(AssemblyNameReference)"/> a name
	/// of the .NET base class library does not mean the core library.
	/// </summary>
	public AssemblyDefinition? Find(string name)
	{
		if (assemblies.TryGetValue(name, out var assembly)) return assembly;
		if (IsCoreLibName(name)) return CoreLib;
		if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null;
		if (FindLibrary(name) is { } library) return Load(library);
		if (runtimeAssemblies.Contains(name) || IsCoreLibStandIn(name)) return null;
		if (bundle?.FindAssembly(name) is { } file) return Load(file);

		foreach (string directory in searchDirectories)
		{
			string candidate = Path.Combine(directory, name + ".dll");
			if (File.Exists(candidate)) return Load(candidate);
		}
		return null;
	}

	/// <summary>The file of the IL2X library with a name, or null when there is none.</summary>
	private string? FindLibrary(string name)
	{
		foreach (string directory in libraryDirectories)
		{
			string candidate = Path.Combine(directory, name + ".dll");
			if (!libraryFiles.TryGetValue(candidate, out bool isLibrary))
			{
				isLibrary = File.Exists(candidate) && ReferencesCoreLib(candidate);
				libraryFiles.Add(candidate, isLibrary);
			}
			if (isLibrary) return candidate;
		}
		return null;
	}

	/// <summary>
	/// Whether an assembly is compiled against the core library of IL2X. Next to the core library there can be
	/// assemblies of .NET with the same names as IL2X libraries (a program published with its runtime).
	/// </summary>
	private bool ReferencesCoreLib(string path)
	{
		try
		{
			using var module = ModuleDefinition.ReadModule(path, new ReaderParameters { InMemory = true });
			return module.AssemblyReferences.Any(reference => IsCoreLibName(reference.Name));
		}
		catch (Exception exception) when (exception is BadImageFormatException or IOException or UnauthorizedAccessException)
		{
			// not an assembly
			return false;
		}
	}

	/// <summary>
	/// Whether a name is that of a core library of IL2X: the one of this run or the one of another target
	/// (IL2X.CoreLib.C, IL2X.CoreLib.LLVM, ...), which means the one of this run.
	/// </summary>
	public static bool IsCoreLibName(string name) => name.StartsWith(CoreLibNamePrefix, StringComparison.OrdinalIgnoreCase);

	private const string CoreLibNamePrefix = "IL2X.CoreLib.";

	private static bool IsCoreLibStandIn(string name) => coreLibStandIns.Contains(name, StringComparer.OrdinalIgnoreCase);

	/// <summary>Whether a name is one of the assemblies of the .NET base class library, which all resolve to the core library.</summary>
	public bool IsFrameworkAssemblyName(string name) => IsFrameworkAssembly(name) || runtimeAssemblies.Contains(name);

	private static bool IsFrameworkAssembly(string name)
	{
		return frameworkAssemblyNames.Contains(name, StringComparer.OrdinalIgnoreCase) || name.StartsWith("System.", StringComparison.OrdinalIgnoreCase);
	}

	public void Dispose()
	{
		foreach (var assembly in assemblies.Values) assembly.Dispose();
		assemblies.Clear();
	}
}
