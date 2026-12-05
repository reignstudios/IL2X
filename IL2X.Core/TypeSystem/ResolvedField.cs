using Mono.Cecil;

namespace IL2X.Core.TypeSystem;

/// <summary>A field of a fully instantiated type.</summary>
public sealed class ResolvedField
{
	private ResolvedType? fieldType;

	internal ResolvedField(ResolvedType declaringType, FieldDefinition definition)
	{
		DeclaringType = declaringType;
		Definition = definition;
	}

	public ResolvedType DeclaringType { get; }
	public FieldDefinition Definition { get; }

	public string Name => Definition.Name;
	public string FullName => DeclaringType.FullName + "::" + Name;
	public bool IsStatic => Definition.IsStatic;

	/// <summary>Compile time constant; never accessed at run time.</summary>
	public bool IsLiteral => Definition.IsLiteral;

	public ResolvedType FieldType => fieldType ??= DeclaringType.Context.ResolveType(Definition.FieldType, DeclaringType.GenericContext);

	/// <summary>Constant data attached to the field (array initializers), or null.</summary>
	public byte[]? InitialValue => Definition.InitialValue is { Length: > 0 } data ? data : null;

	/// <summary>Set by the program analysis for static fields that are accessed by reachable code.</summary>
	public bool IsUsed { get; internal set; }

	public override string ToString() => FullName;
}
