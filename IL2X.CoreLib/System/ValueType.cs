namespace System
{
	/// <summary>
	/// Base of all value types.
	/// Deviation from .NET: Equals and GetHashCode are not implemented here with reflection. The compiler
	/// generates field by field overrides for every value type that does not override them itself
	/// (see IL2X.Runtime.ValueTypeHelpers), which gives the same results for Equals; hash codes differ.
	/// </summary>
	public abstract class ValueType
	{
	}

	/// <summary>
	/// Base of all enums. Equals and GetHashCode are generated like those of other value types.
	/// Deviation from .NET: ToString returns the type name, not the name of the member, because member
	/// names are not kept in the program.
	/// </summary>
	public abstract class Enum : ValueType
	{
	}

	public struct Void
	{
	}
}
