using Mono.Cecil;

namespace IL2X.Core.TypeSystem;

/// <summary>
/// Knows which attribute types are applied somewhere in the program.
///
/// Custom attributes are not part of a compiled program. A question about attributes of a type A can still be
/// answered when no attribute of type A (or of a type derived from A) is applied to anything in any assembly
/// the program can consist of: the answer is "none", as it is in .NET. This class provides that proof; a
/// question it cannot answer that way is a place the program cannot be compiled at.
/// </summary>
internal sealed class CustomAttributeIndex
{
	// Attributes .NET makes up from other metadata when it is asked for them. They are not stored as custom
	// attributes, so not finding them proves nothing.
	private static readonly HashSet<string> pseudoAttributes = new(StringComparer.Ordinal)
	{
		"System.SerializableAttribute",
		"System.NonSerializedAttribute",
		"System.Runtime.InteropServices.ComImportAttribute",
		"System.Runtime.InteropServices.DllImportAttribute",
		"System.Runtime.InteropServices.FieldOffsetAttribute",
		"System.Runtime.InteropServices.InAttribute",
		"System.Runtime.InteropServices.MarshalAsAttribute",
		"System.Runtime.InteropServices.OptionalAttribute",
		"System.Runtime.InteropServices.OutAttribute",
		"System.Runtime.InteropServices.PreserveSigAttribute",
		"System.Runtime.CompilerServices.TypeForwardedToAttribute"
	};

	private readonly TypeSystemContext types;
	private HashSet<string>? appliedTypes;

	public CustomAttributeIndex(TypeSystemContext types)
	{
		this.types = types;
	}

	/// <summary>
	/// Null when no attribute of this type or of a type derived from it exists in the program, so that every
	/// question about such attributes has the empty answer. Otherwise the reason why that cannot be said.
	/// </summary>
	public string? WhyNotEmpty(ResolvedType attributeType)
	{
		var attributeBase = types.GetCoreType("System", "Attribute");
		if (attributeType.Definition == null || attributeType.GenericArguments.Count != 0 || attributeType == attributeBase || !attributeType.IsAssignableTo(attributeBase))
		{
			return $"'{attributeType.FullName}' is not one specific attribute type";
		}

		if (pseudoAttributes.Contains(attributeType.FullName)) return $"'{attributeType.FullName}' is made up by .NET from other metadata";

		appliedTypes ??= FindAppliedTypes();
		return appliedTypes.Contains(attributeType.FullName) ? $"attributes of type '{attributeType.FullName}' are used in the program" : null;
	}

	/// <summary>The full names of the types of all attributes that are applied to anything, and of their base types.</summary>
	private HashSet<string> FindAppliedTypes()
	{
		// Everything the program can consist of: the assemblies that are loaded and the ones they reference.
		// (Assemblies are loaded when something of them is used first, which can be after this question.)
		var assemblies = new List<AssemblyDefinition>(types.Loader.Assemblies);
		var known = new HashSet<AssemblyDefinition>(assemblies);
		for (int i = 0; i != assemblies.Count; ++i)
		{
			foreach (var module in assemblies[i].Modules)
			{
				foreach (var reference in module.AssemblyReferences)
				{
					try
					{
						var referenced = types.Loader.Resolve(reference);
						if (known.Add(referenced)) assemblies.Add(referenced);
					}
					catch (AssemblyResolutionException)
					{
						// nothing of an assembly that is missing can be part of the program
					}
				}
			}
		}

		var names = new HashSet<string>(StringComparer.Ordinal);
		foreach (var assembly in assemblies)
		{
			Add(names, assembly);
			foreach (var module in assembly.Modules)
			{
				Add(names, module);
				foreach (var type in module.GetTypes())
				{
					Add(names, type);
					foreach (var parameter in type.GenericParameters) Add(names, parameter);
					foreach (var field in type.Fields) Add(names, field);
					foreach (var property in type.Properties) Add(names, property);
					foreach (var declaredEvent in type.Events) Add(names, declaredEvent);
					foreach (var method in type.Methods)
					{
						Add(names, method);
						Add(names, method.MethodReturnType);
						foreach (var parameter in method.Parameters) Add(names, parameter);
						foreach (var parameter in method.GenericParameters) Add(names, parameter);
					}
				}
			}
		}
		return names;
	}

	private static void Add(HashSet<string> names, ICustomAttributeProvider provider)
	{
		if (!provider.HasCustomAttributes) return;
		foreach (var attribute in provider.CustomAttributes)
		{
			TypeReference? type = attribute.AttributeType;
			while (type != null && names.Add(type.FullName))
			{
				try
				{
					type = type.Resolve()?.BaseType;
				}
				catch (AssemblyResolutionException)
				{
					// declared in an assembly that is missing: what it derives from is not known, and no
					// object of it can exist in the program
					type = null;
				}
			}
		}
	}
}
