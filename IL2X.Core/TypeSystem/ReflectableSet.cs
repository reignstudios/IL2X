using Mono.Cecil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// The assemblies and types a program is published with as reflectable (<see cref="CompilerDescription.Reflectable"/>).
///
/// A compiled program contains what it can reach from its entry point. Code that finds types and members at
/// run time (plug-ins found through an attribute, serializers, ...) reaches things nothing names, so the
/// program has to be told what to keep for it. Nothing is guessed; the one thing that is read from the code is
/// the name of an assembly that is given to Assembly.Load (<see cref="LoadedAssemblyNames"/>), which counts as
/// naming the assembly. What is kept:
///  - a named assembly is part of the program even when nothing references it, and every type it defines has
///    a runtime description and is listed by Assembly.GetTypes;
///  - a named type has a runtime description.
/// Everything else is compiled as without the option.
///
/// In a program that creates objects of types it only knows at run time (Activator.CreateInstance), every
/// reflectable type keeps all its constructors (<see cref="ActivationStubGenerator.GetFactoryOfAllConstructors"/>).
/// In a program that asks assemblies for their attributes, every reflectable assembly keeps its own
/// (<see cref="MethodDescriptionGenerator.GetAssemblyAttributes"/>).
/// </summary>
internal sealed class ReflectableSet
{
	public static readonly ReflectableSet Empty = new([], []);

	private readonly HashSet<AssemblyDefinition> assemblySet;
	private readonly HashSet<TypeDefinition> typeSet;

	private ReflectableSet(List<AssemblyDefinition> assemblies, List<TypeDefinition> types)
	{
		Assemblies = assemblies;
		Types = types;
		assemblySet = [.. assemblies];
		typeSet = [.. types];
	}

	/// <summary>The assemblies that were named, in the order of their names.</summary>
	public IReadOnlyList<AssemblyDefinition> Assemblies { get; }

	/// <summary>The types that were named one by one; the types of <see cref="Assemblies"/> are not among them.</summary>
	public IReadOnlyList<TypeDefinition> Types { get; }

	public bool IsEmpty => Assemblies.Count == 0 && Types.Count == 0;

	public bool Contains(AssemblyDefinition assembly) => assemblySet.Contains(assembly);

	/// <summary>Whether a type is reflectable. Instantiations of generic types, arrays and pointers never are.</summary>
	public bool Contains(ResolvedType type)
	{
		var definition = type.Definition;
		if (definition == null || type.GenericArguments.Count != 0 || definition.HasGenericParameters || type.IsArray || type.IsPointerLike) return false;
		return typeSet.Contains(definition) || (definition.Module?.Assembly is { } assembly && assemblySet.Contains(assembly));
	}

	/// <summary>
	/// Finds what the names mean: the simple name of an assembly (one of the program, or a file of that name
	/// where its assemblies are looked for), or the full name of a type of the program ("Namespace.Name",
	/// nested types as "Outer+Inner"). A name that is neither is an error; null is returned after reporting it.
	/// </summary>
	/// <param name="loadedByName">Assemblies that are reflectable without being named: see <see cref="LoadedAssemblyNames"/>.</param>
	/// <param name="loadReferences">Loads what an assembly references; called for assemblies that were not part of the program before.</param>
	public static ReflectableSet? Resolve(AssemblyLoader loader, IReadOnlyList<string> names, IReadOnlyList<AssemblyDefinition> loadedByName, DiagnosticBag diagnostics, Action<AssemblyDefinition> loadReferences)
	{
		if (names.Count == 0 && loadedByName.Count == 0) return Empty;

		var assemblies = new List<AssemblyDefinition>();
		var typeNames = new List<string>();
		foreach (string name in names.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
		{
			int known = loader.Assemblies.Count;
			var assembly = loader.Find(name);
			if (assembly == null)
			{
				typeNames.Add(name);
				continue;
			}

			if (assembly == loader.CoreLib)
			{
				diagnostics.Error($"The core library cannot be named as reflectable ('{name}'); name the types of it that are needed");
				return null;
			}
			if (!assemblies.Contains(assembly)) assemblies.Add(assembly);
			if (loader.Assemblies.Count != known) loadReferences(assembly);
		}

		if (loadedByName.Count != 0)
		{
			foreach (var assembly in loadedByName)
			{
				if (!assemblies.Contains(assembly)) assemblies.Add(assembly);
			}
			assemblies.Sort((left, right) => string.CompareOrdinal(left.Name.Name, right.Name.Name));
		}

		// types are looked for when every assembly is there
		var types = new List<TypeDefinition>();
		foreach (string name in typeNames)
		{
			string metadataName = name.Replace('+', '/');
			var found = loader.Assemblies
				.OrderBy(assembly => assembly.Name.Name, StringComparer.Ordinal)
				.SelectMany(assembly => assembly.Modules)
				.SelectMany(module => module.GetTypes())
				.Where(type => type.FullName == metadataName)
				.ToList();
			if (found.Count == 0)
			{
				diagnostics.Error($"'{name}' is named as reflectable, but is neither an assembly nor a type of the program. Assemblies are named like their "
					+ "files without the extension, types with their namespace (nested types as Outer+Inner)");
				return null;
			}

			foreach (var type in found)
			{
				if (type.HasGenericParameters)
				{
					diagnostics.Error($"'{name}' is a generic type; only types without type parameters can be named as reflectable");
					return null;
				}
				if (!assemblies.Contains(type.Module.Assembly) && !types.Contains(type)) types.Add(type);
			}
		}

		return new ReflectableSet(assemblies, types);
	}
}
