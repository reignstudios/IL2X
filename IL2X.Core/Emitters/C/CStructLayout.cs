using System.Globalization;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Emitters.C;

/// <summary>
/// How a struct with layout information ([StructLayout] with Explicit, Size or Pack, and the fixed size
/// buffers of C#) is written in C89, which has neither field offsets nor anonymous members:
///
///   explicit size       struct X { union { il2x_u8 il2x_size[N]; struct { fields } il2x_f; } il2x_v; };
///   explicit offsets    struct X__o1 { il2x_u8 il2x_pad[OFFSET]; T field; };
///                       struct X { union { T fieldAtOffset0; struct X__o1 il2x_o1; ... } il2x_v; };
///   packing             #pragma pack(push, N) around the struct, only when N is below the alignment of a field
///
/// The members of a union all start at offset 0, so a field behind OFFSET padding bytes sits at that offset as
/// long as the offset is a multiple of the alignment of its type. Where it is not, the padded struct is packed
/// (the pragma is not part of C89, but every supported compiler has it) and the union gets a member that
/// restores the alignment of the field type.
///
/// Fields are then reached through a path (il2x_v.il2x_f.f_x), see <see cref="CNames.Field"/>.
/// </summary>
internal sealed class CStructLayout
{
	public const string Union = "il2x_v";
	public const string Fields = "il2x_f";
	public const string Size = "il2x_size";
	public const string Padding = "il2x_pad";

	/// <summary>A field placed at an explicit offset.</summary>
	public sealed record Member(ResolvedField Field, int Offset, int Index, bool Packed)
	{
		/// <summary>Union member holding the padded struct of the field; null for a field at offset 0, which is a union member itself.</summary>
		public string? Wrapper => Offset == 0 ? null : "il2x_o" + Index.ToString(CultureInfo.InvariantCulture);

		/// <summary>Union member that gives the union the alignment of the field when the padded struct is packed.</summary>
		public string Alignment => "il2x_a" + Index.ToString(CultureInfo.InvariantCulture);
	}

	private CStructLayout(bool isExplicit, int explicitSize, int pack, List<Member> members)
	{
		IsExplicit = isExplicit;
		ExplicitSize = explicitSize;
		Pack = pack;
		Members = members;
	}

	/// <summary>Every field has its own offset ([StructLayout(LayoutKind.Explicit)]).</summary>
	public bool IsExplicit { get; }

	/// <summary>Size in bytes the struct is given, or 0 ([StructLayout(Size = N)], fixed size buffers).</summary>
	public int ExplicitSize { get; }

	/// <summary>Packing the struct is compiled with, or 0 when the declared packing does not change the layout.</summary>
	public int Pack { get; }

	/// <summary>The fields of an explicit layout.</summary>
	public IReadOnlyList<Member> Members { get; }

	/// <summary>The fields live inside a union member.</summary>
	public bool UsesUnion => IsExplicit || ExplicitSize != 0;

	/// <summary>The layout of a struct, or null when it is a plain C struct of its fields.</summary>
	public static CStructLayout? Create(ResolvedType type)
	{
		var definition = type.Definition;
		if (definition == null || type.Kind != ResolvedTypeKind.Struct || type.IsVector) return null;

		var fields = type.InstanceFields.ToList();
		int size = definition.HasLayoutInfo && definition.ClassSize > 0 ? definition.ClassSize : 0;

		// the C# compiler gives structs without fields the size 1, which is what the placeholder member of an empty C struct has
		if (fields.Count == 0 && size <= 1) return null;

		int natural = 1;
		foreach (var field in fields) natural = Math.Max(natural, Alignment(field.FieldType));
		int pack = IsPacked(type) && definition.PackingSize < natural ? definition.PackingSize : 0;

		bool isExplicit = definition.IsExplicitLayout;
		if (!isExplicit && size == 0 && pack == 0) return null;

		var members = new List<Member>();
		if (isExplicit)
		{
			foreach (var field in fields)
			{
				int offset = field.Definition.Offset;
				if (offset < 0) throw new CompilationException($"Field '{field.FullName}' of a type with explicit layout has no offset");
				members.Add(new Member(field, offset, members.Count, offset % Alignment(field.FieldType) != 0));
			}
		}
		return new CStructLayout(isExplicit, size, isExplicit ? 0 : pack, members);
	}

	/// <summary>
	/// Whether the packing a struct declares counts. It is the layout native code sees. A struct that holds
	/// references is never handed to native code as it is (it is copied into a struct of its own for that, see
	/// InteropStubGenerator), and like in .NET its own fields stay aligned: the collector, and targets
	/// that cannot read a pointer from an address that is not a multiple of its size (asm.js), read the
	/// references where they lie.
	/// </summary>
	private static bool IsPacked(ResolvedType type) =>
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
