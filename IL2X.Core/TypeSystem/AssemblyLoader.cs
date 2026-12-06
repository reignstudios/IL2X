using Mono.Cecil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// Loads assemblies with Cecil and resolves assembly references.
/// References to the .NET base class library are redirected to IL2X.CoreLib, which is what lets
/// assemblies compiled against the regular framework be consumed.
///
/// A reference is looked for in this order: the assemblies loaded so far, the assemblies of the .NET runtime
/// a self-contained program carries with it (they mean IL2X.CoreLib, see <see cref="ProgramInput"/>), the
/// files inside a single-file app, the search directories, and the names of the base class library.
/// </summary>
public sealed class AssemblyLoader : IAssemblyResolver
{
	private static readonly string[] frameworkAssemblyNames = ["mscorlib", "netstandard", "System", "System.Private.CoreLib", "Microsoft.Win32.Primitives"];

	private readonly Dictionary<string, AssemblyDefinition> assemblies = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<string> searchDirectories = [];
	private readonly HashSet<string> runtimeAssemblies = new(StringComparer.OrdinalIgnoreCase);
	private SingleFileBundle? bundle;
	private string? bundleSymbolDirectory;

	public AssemblyLoader(string coreLibPath)
	{
		CoreLib = Load(coreLibPath);
	}

	public AssemblyDefinition CoreLib { get; }

	/// <summary>Every assembly loaded so far, the core library included.</summary>
	public IReadOnlyCollection<AssemblyDefinition> Assemblies => assemblies.Values;

	public void AddSearchDirectory(string directory)
	{
		string fullPath = Path.GetFullPath(directory);
		if (!searchDirectories.Contains(fullPath, StringComparer.OrdinalIgnoreCase)) searchDirectories.Add(fullPath);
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
