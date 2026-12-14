using System.Text;
using Mono.Cecil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// A type as it is written for the option: its definition, its type arguments when it is generic and the
/// array suffixes that follow it, each as its number of dimensions (1 for "[]", 2 for "[,]"), the one next to
/// the name first.
/// </summary>
internal sealed record ReflectableTypeName(TypeDefinition Definition, IReadOnlyList<ReflectableTypeName> Arguments, IReadOnlyList<int> ArrayRanks);

/// <summary>
/// An instantiation of a generic method as it is written for the option: the type that declares the method,
/// the name of the method and its type arguments. It stands for every generic method of that name with that
/// many type parameters.
/// </summary>
internal sealed record ReflectableMethodName(ReflectableTypeName DeclaringType, string Name, IReadOnlyList<ReflectableTypeName> Arguments);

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
///  - a named type has a runtime description;
///  - a named instantiation of a generic type (List&lt;int&gt;) is part of the program like one the program uses
///    itself, with a runtime description, so Type.MakeGenericType finds it;
///  - a named array type (Item[]) has a runtime description, so Array.CreateInstance and Type.MakeArrayType
///    find it;
///  - a named instantiation of a generic method (Util::Convert&lt;int&gt;) names its type as well. In a program
///    that makes instantiations of generic methods at run time (MethodInfo.MakeGenericMethod) it is part of
///    the program like one the program calls itself, so it is found; any other program is compiled as if
///    only the type had been named.
/// Everything else is compiled as without the option.
///
/// In a program that creates objects of types it only knows at run time (Activator.CreateInstance), every
/// reflectable type keeps all its constructors (<see cref="ActivationStubGenerator.GetFactoryOfAllConstructors"/>).
/// In a program that asks assemblies for their attributes, every reflectable assembly keeps its own
/// (<see cref="MethodDescriptionGenerator.GetAssemblyAttributes"/>).
/// </summary>
internal sealed class ReflectableSet
{
	public static readonly ReflectableSet Empty = new([], [], [], []);

	private readonly HashSet<AssemblyDefinition> assemblySet;

	private ReflectableSet(List<AssemblyDefinition> assemblies, List<TypeDefinition> types, List<ReflectableTypeName> instantiations, List<ReflectableMethodName> methods)
	{
		Assemblies = assemblies;
		Types = types;
		Instantiations = instantiations;
		Methods = methods;
		assemblySet = [.. assemblies];
	}

	/// <summary>The assemblies that were named, in the order of their names.</summary>
	public IReadOnlyList<AssemblyDefinition> Assemblies { get; }

	/// <summary>The types that were named one by one; the types of <see cref="Assemblies"/> are not among them.</summary>
	public IReadOnlyList<TypeDefinition> Types { get; }

	/// <summary>The instantiations of generic types and the array types that were named, in the order of their names.</summary>
	public IReadOnlyList<ReflectableTypeName> Instantiations { get; }

	/// <summary>The instantiations of generic methods that were named, in the order of their names.</summary>
	public IReadOnlyList<ReflectableMethodName> Methods { get; }

	public bool IsEmpty => Assemblies.Count == 0 && Types.Count == 0 && Instantiations.Count == 0 && Methods.Count == 0;

	public bool Contains(AssemblyDefinition assembly) => assemblySet.Contains(assembly);

	/// <summary>
	/// Finds what the names mean: the simple name of an assembly (one of the program, or a file of that name
	/// where its assemblies are looked for), the full name of a type of the program ("Namespace.Name",
	/// nested types as "Outer+Inner"), an instantiation of a generic type with the full names of its type
	/// arguments ("System.Collections.Generic.List&lt;System.Int32&gt;", see <see cref="TypeNameReader"/>), an
	/// array type ("App.Item[]"), or an instantiation of a generic method: its type, "::", its name and its
	/// type arguments ("App.Util::Convert&lt;System.Int32&gt;").
	/// A name that is none of these is an error; null is returned after reporting it.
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
		var instantiations = new List<ReflectableTypeName>();
		var methods = new List<ReflectableMethodName>();
		var definitions = typeNames.Count == 0 ? null : loader.Assemblies
			.OrderBy(assembly => assembly.Name.Name, StringComparer.Ordinal)
			.SelectMany(assembly => assembly.Modules)
			.SelectMany(module => module.GetTypes())
			.ToLookup(type => type.FullName, StringComparer.Ordinal);
		foreach (string name in typeNames)
		{
			if (name.Contains("::", StringComparison.Ordinal))
			{
				var method = ReadMethod(name, definitions!, loader.CoreLib, out string problem);
				if (method == null)
				{
					diagnostics.Error($"'{name}' is named as reflectable, but {problem}. An instantiation of a generic method is named with its type, '::', "
						+ "its name and the full names of its type arguments, like 'App.Util::Convert<System.Int32>'");
					return null;
				}
				methods.Add(method);
				continue;
			}

			if (TypeNameReader.IsInstantiation(name))
			{
				var reader = new TypeNameReader(name, definitions!, loader.CoreLib);
				var instantiation = reader.Read();
				if (instantiation == null)
				{
					diagnostics.Error($"'{name}' is named as reflectable, but {reader.Problem}. An instantiation of a generic type is named with the full names of its "
						+ "type arguments, like 'System.Collections.Generic.List<System.Int32>' or 'System.Collections.Generic.List`1[System.Int32]', "
						+ "and an array type with '[]' behind the full name of its element type, like 'System.Int32[]'");
					return null;
				}
				instantiations.Add(instantiation);
				continue;
			}

			string metadataName = name.Replace('+', '/');
			var found = definitions![metadataName].ToList();
			if (found.Count == 0)
			{
				var generic = definitions.FirstOrDefault(group => group.Key.StartsWith(metadataName + '`', StringComparison.Ordinal))?.First();
				if (generic != null)
				{
					diagnostics.Error($"'{name}' is a generic type; name the instantiations of it that are needed, like '{TypeNameReader.Example(generic)}'");
					return null;
				}
				diagnostics.Error($"'{name}' is named as reflectable, but is neither an assembly nor a type of the program. Assemblies are named like their "
					+ "files without the extension, types with their namespace (nested types as Outer+Inner)");
				return null;
			}

			foreach (var type in found)
			{
				if (type.HasGenericParameters)
				{
					diagnostics.Error($"'{name}' is a generic type; name the instantiations of it that are needed, like '{TypeNameReader.Example(type)}'");
					return null;
				}
				if (!assemblies.Contains(type.Module.Assembly) && !types.Contains(type)) types.Add(type);
			}
		}

		return new ReflectableSet(assemblies, types, instantiations, methods);
	}

	/// <summary>Reads "Type::Method&lt;type arguments&gt;"; null with what is wrong with it, which follows "... but ".</summary>
	private static ReflectableMethodName? ReadMethod(string text, ILookup<string, TypeDefinition> definitions, AssemblyDefinition coreLib, out string problem)
	{
		problem = "";
		int separator = text.IndexOf("::", StringComparison.Ordinal);
		string rest = text[(separator + 2)..].Trim();
		int open = rest.IndexOfAny(['<', '[']);
		if (open <= 0 || rest[^1] != (rest[open] == '<' ? '>' : ']'))
		{
			problem = "the type arguments of the method are expected behind its name";
			return null;
		}

		var typeReader = new TypeNameReader(text[..separator].Trim(), definitions, coreLib);
		var declaringType = typeReader.Read();
		if (declaringType == null)
		{
			problem = typeReader.Problem;
			return null;
		}
		if (declaringType.ArrayRanks.Count != 0)
		{
			problem = "an array type declares no methods";
			return null;
		}

		var argumentReader = new TypeNameReader(rest[(open + 1)..^1], definitions, coreLib);
		var arguments = argumentReader.ReadList();
		if (arguments == null)
		{
			problem = argumentReader.Problem;
			return null;
		}

		string methodName = rest[..open].Trim();
		if (!declaringType.Definition.Methods.Any(method => method.Name == methodName && method.GenericParameters.Count == arguments.Count))
		{
			problem = $"'{declaringType.Definition.FullName.Replace('/', '+')}' declares no generic method '{methodName}' with {arguments.Count} type parameter(s)";
			return null;
		}
		return new ReflectableMethodName(declaringType, methodName, arguments);
	}
}

/// <summary>
/// Reads the name of an instantiation of a generic type or of an array type as it is written for the option.
/// Two spellings of an instantiation mean the same: the one of C# with full names
/// ("System.Collections.Generic.Dictionary&lt;System.String,App.Item&gt;") and the one Type.ToString prints
/// ("System.Collections.Generic.Dictionary`2[System.String,App.Item]").
/// A type argument is the full name of a type, an instantiation again, or an array type.
/// An array type is one of these followed by "[]", or by "[,]", "[,,]", ... for more dimensions. Several
/// suffixes are read like Type.ToString prints them: the one next to the name belongs to the innermost arrays.
/// Nested types are written "Outer+Inner"; the type arguments of the outer type come first.
/// </summary>
internal sealed class TypeNameReader(string text, ILookup<string, TypeDefinition> definitions, AssemblyDefinition coreLib)
{
	private int position;

	/// <summary>What is wrong with the name, after <see cref="Read"/> returned null; it follows "... but ".</summary>
	public string Problem { get; private set; } = "";

	public static bool IsInstantiation(string name) => name.IndexOfAny(['<', '[', '`']) >= 0;

	/// <summary>How an instantiation of a generic type is named, with its type parameters where the type arguments go.</summary>
	public static string Example(TypeDefinition type)
	{
		string name = type.FullName.Replace('/', '+');
		var result = new StringBuilder();
		for (int i = 0; i != name.Length; ++i)
		{
			if (name[i] != '`') result.Append(name[i]);
			else while (i + 1 != name.Length && char.IsDigit(name[i + 1])) ++i;
		}
		return result.Append('<').Append(string.Join(",", type.GenericParameters.Select(parameter => parameter.Name))).Append('>').ToString();
	}

	public ReflectableTypeName? Read()
	{
		var type = ReadType();
		if (type == null) return null;
		if (position != text.Length) return Fail($"'{text[position]}' is not expected at position {position + 1}");
		return type;
	}

	/// <summary>Reads types that are separated by commas up to the end of the text: the type arguments of a generic method.</summary>
	public List<ReflectableTypeName>? ReadList()
	{
		var list = new List<ReflectableTypeName>();
		while (true)
		{
			var type = ReadType();
			if (type == null) return null;
			list.Add(type);

			SkipSpaces();
			if (position == text.Length) return list;
			if (text[position] != ',')
			{
				Fail($"'{text[position]}' is not expected at position {position + 1}");
				return null;
			}
			++position;
		}
	}

	private ReflectableTypeName? Fail(string problem)
	{
		Problem = problem;
		return null;
	}

	private void SkipSpaces()
	{
		while (position != text.Length && text[position] == ' ') ++position;
	}

	/// <summary>Steps over "[]", "[,]", ... when it comes next and returns its number of dimensions; 0 when something else comes next.</summary>
	private int ReadArraySuffix()
	{
		int next = position;
		if (next == text.Length || text[next] != '[') return 0;
		++next;
		int rank = 1;
		while (next != text.Length && (text[next] == ' ' || text[next] == ','))
		{
			if (text[next] == ',') ++rank;
			++next;
		}
		if (next == text.Length || text[next] != ']') return 0;
		position = next + 1;
		return rank;
	}

	private ReflectableTypeName? ReadType()
	{
		// the parts of a nested type, each with the type arguments that are written behind it
		var metadataName = new StringBuilder();
		var arguments = new List<ReflectableTypeName>();
		while (true)
		{
			SkipSpaces();
			int start = position;
			while (position != text.Length && (char.IsLetterOrDigit(text[position]) || text[position] is '_' or '.' or '`')) ++position;
			string part = text[start..position];
			if (part.Length == 0) return Fail($"a type name is expected at position {start + 1}");

			int before = arguments.Count;
			SkipSpaces();
			if (position != text.Length && (text[position] == '<' || text[position] == '[') && !IsArraySuffixNext())
			{
				char close = text[position] == '<' ? '>' : ']';
				++position;
				while (true)
				{
					var argument = ReadType();
					if (argument == null) return null;
					arguments.Add(argument);
					SkipSpaces();
					if (position != text.Length && text[position] == ',')
					{
						++position;
						continue;
					}
					if (position == text.Length || text[position] != close) return Fail($"'{close}' is expected at position {position + 1}");
					++position;
					break;
				}
			}
			if (!part.Contains('`') && arguments.Count != before) part += "`" + (arguments.Count - before).ToString();
			metadataName.Append(part);

			if (position == text.Length || text[position] != '+') break;
			++position;
			metadataName.Append('/');
		}

		var arrayRanks = new List<int>();
		while (true)
		{
			SkipSpaces();
			int rank = ReadArraySuffix();
			if (rank == 0) break;
			if (rank > TypeSystemContext.MaxArrayRank) return Fail($"arrays cannot have more than {TypeSystemContext.MaxArrayRank} dimensions");
			arrayRanks.Add(rank);
		}

		string name = metadataName.ToString();
		var found = definitions[name].ToList();
		if (found.Count > 1) found = [.. found.Where(type => type.Module.Assembly == coreLib)];
		if (found.Count != 1)
		{
			return Fail(found.Count == 0 && definitions[name].Any() ? $"more than one assembly of the program defines '{name.Replace('/', '+')}'"
				: $"'{name.Replace('/', '+')}' is not a type of the program");
		}

		var definition = found[0];
		if (definition.GenericParameters.Count != arguments.Count)
		{
			return Fail(definition.HasGenericParameters ? $"'{name.Replace('/', '+')}' has {definition.GenericParameters.Count} type parameter(s), not {arguments.Count}"
				: $"'{name.Replace('/', '+')}' is not a generic type");
		}
		return new ReflectableTypeName(definition, arguments, arrayRanks);
	}

	private bool IsArraySuffixNext()
	{
		int saved = position;
		bool result = ReadArraySuffix() != 0;
		position = saved;
		return result;
	}
}
