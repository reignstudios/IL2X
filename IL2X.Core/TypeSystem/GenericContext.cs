namespace IL2X.Core.TypeSystem;

/// <summary>
/// The concrete types generic parameters stand for while resolving metadata.
/// Everything behind the front end is fully instantiated; emitters never see open generics.
/// </summary>
public readonly struct GenericContext
{
	public static readonly GenericContext Empty = new([], []);

	public GenericContext(IReadOnlyList<ResolvedType> typeArguments, IReadOnlyList<ResolvedType> methodArguments)
	{
		TypeArguments = typeArguments;
		MethodArguments = methodArguments;
	}

	/// <summary>Arguments for the generic parameters of the enclosing type.</summary>
	public IReadOnlyList<ResolvedType> TypeArguments { get; }

	/// <summary>Arguments for the generic parameters of the enclosing method.</summary>
	public IReadOnlyList<ResolvedType> MethodArguments { get; }
}
