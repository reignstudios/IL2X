using Mono.Cecil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// Loads assemblies with Cecil and resolves assembly references.
/// References to the .NET base class library are redirected to IL2X.CoreLib, which is what lets
/// assemblies compiled against the regular framework be consumed.
/// </summary>
public sealed class AssemblyLoader : IAssemblyResolver
{
	private static readonly string[] frameworkAssemblyNames = ["mscorlib", "netstandard", "System", "System.Private.CoreLib", "Microsoft.Win32.Primitives"];

	private readonly Dictionary<string, AssemblyDefinition> assemblies = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<string> searchDirectories = [];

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

	public AssemblyDefinition Resolve(AssemblyNameReference name)
	{
		if (assemblies.TryGetValue(name.Name, out var assembly)) return assembly;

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
	public bool IsFrameworkAssemblyName(string name) => IsFrameworkAssembly(name);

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
