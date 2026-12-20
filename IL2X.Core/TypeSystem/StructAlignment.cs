namespace IL2X.Core.TypeSystem;

/// <summary>
/// What the layout a struct declares ([StructLayout] with Explicit or Pack) means for the alignment of its
/// fields, the same for every target.
/// </summary>
public static class StructAlignment
{
	/// <summary>
	/// Whether the packing a struct declares counts. It is the layout native code sees. A struct that holds
	/// references is never handed to native code as it is (it is copied into a struct of its own for that, see
	/// InteropStubGenerator), and like in .NET its own fields stay aligned: the collector, and targets
	/// that cannot read a pointer from an address that is not a multiple of its size (asm.js), read the
	/// references where they lie.
	/// </summary>
	public static bool IsPacked(ResolvedType type) =>
		type.Definition is { HasLayoutInfo: true, PackingSize: > 0 } && !type.ContainsReferences;

	/// <summary>
	/// Whether the address of the field need not be a multiple of the alignment of its type: the struct is
	/// packed below that alignment, or places the field at an offset that is not a multiple of it. C reads and
	/// writes such a field correctly where it is named as a member of its struct. Through a pointer to the
	/// type of the field it does not, on a target that needs aligned addresses (see IRUnalignedAddresses).
	/// </summary>
	public static bool IsUnaligned(ResolvedField field)
	{
		var type = field.DeclaringType;
		var definition = type.Definition;
		if (field.IsStatic || definition == null || type.Kind != ResolvedTypeKind.Struct || type.IsVector) return false;

		int alignment = Alignment(field.FieldType);
		if (alignment == 1) return false;
		if (definition.IsExplicitLayout) return field.Definition.Offset % alignment != 0;
		return IsPacked(type) && definition.PackingSize < alignment;
	}

	/// <summary>
	/// An upper bound of the alignment C compilers give a type: exact for the fixed size primitives, and the
	/// alignment of 64 bit targets for everything pointer sized. An offset that is a multiple of it is aligned
	/// on every target.
	/// </summary>
	public static int Alignment(ResolvedType type)
	{
		switch (type.Kind)
		{
			case ResolvedTypeKind.Boolean:
			case ResolvedTypeKind.SByte:
			case ResolvedTypeKind.Byte:
				return 1;
			case ResolvedTypeKind.Char:
			case ResolvedTypeKind.Int16:
			case ResolvedTypeKind.UInt16:
				return 2;
			case ResolvedTypeKind.Int32:
			case ResolvedTypeKind.UInt32:
			case ResolvedTypeKind.Single:
				return 4;
			case ResolvedTypeKind.Enum:
				return Alignment(type.ElementType!);
			case ResolvedTypeKind.Struct:
			{
				int alignment = 1;
				foreach (var field in type.InstanceFields) alignment = Math.Max(alignment, Alignment(field.FieldType));
				if (IsPacked(type)) alignment = Math.Min(alignment, type.Definition!.PackingSize);
				return alignment;
			}
			default:
				return 8;
		}
	}
}
