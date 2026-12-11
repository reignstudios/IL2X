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
		int pack = definition.HasLayoutInfo && definition.PackingSize > 0 && definition.PackingSize < natural ? definition.PackingSize : 0;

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
	/// PNaCl (le32) turns volatile accesses into atomics, which must be naturally aligned, and clang copies an
	/// 8 byte struct as one 64 bit access. A plain struct (no [StructLayout] information) that is exactly 8 bytes
	/// on le32 with no member aligned to 8 is therefore given 8 byte alignment there (IL2X_PNACL_ALIGN8).
	/// Explicit layout, Size and Pack structs are never given it: their layout is what the program declared.
	/// </summary>
	public static bool IsPnaclAlign8(ResolvedType type)
	{
		if (type.Kind != ResolvedTypeKind.Struct || type.IsVector || type.Definition == null) return false;
		if (type.Definition.HasLayoutInfo && (type.Definition.PackingSize > 0 || type.Definition.ClassSize > 0)) return false;
		if (type.Definition.IsExplicitLayout || Create(type) != null) return false;
		var layout = Le32Layout(type, 0, true);
		return layout is { Size: 8, Alignment: <= 4 };
	}

	/// <summary>A field of the struct itself has a type that <see cref="IsPnaclAlign8"/> aligns to 8.</summary>
	public static bool HasPnaclAlign8Field(ResolvedType type) => type.InstanceFields.Any(field => IsPnaclAlign8(field.FieldType));

	/// <summary>
	/// The packing that gives a struct with [StructLayout] information (Explicit or Pack) its .NET layout on
	/// PNaCl again, when one of its fields is an IL2X_PNACL_ALIGN8 struct: the .NET alignment on le32, capped by
	/// the declared packing. 0 when no packing is needed. Written under a __pnacl__ guard only.
	/// </summary>
	public static int PnaclRestorePack(ResolvedType type)
	{
		var definition = type.Definition;
		if (definition == null || type.Kind != ResolvedTypeKind.Struct || !HasPnaclAlign8Field(type)) return 0;
		bool declaredPack = definition.HasLayoutInfo && definition.PackingSize > 0;
		if (!definition.IsExplicitLayout && !declaredPack) return 0;
		int alignment = 1;
		foreach (var field in type.InstanceFields)
		{
			var member = Le32Layout(field.FieldType, 1, false);
			alignment = Math.Max(alignment, member?.Alignment ?? 8);
		}
		if (declaredPack) alignment = Math.Min(alignment, definition.PackingSize);
		return alignment < 8 ? alignment : 0;
	}

	/// <summary>.NET alignment on le32 of a field type (an IL2X_PNACL_ALIGN8 struct counts with its .NET alignment, 4).</summary>
	public static int NetLe32Alignment(ResolvedType type) => Le32Layout(type, 1, false)?.Alignment ?? 8;

	/// <summary>
	/// Size and alignment on le32 (PNaCl), or null when they are not known here. With <paramref name="pnacl"/>
	/// an IL2X_PNACL_ALIGN8 struct nested in the type counts as 8-aligned, without it as .NET lays it out.
	/// </summary>
	private static (int Size, int Alignment)? Le32Layout(ResolvedType type, int depth, bool pnacl)
	{
		if (depth > 32) return null;
		switch (type.Kind)
		{
			case ResolvedTypeKind.Boolean:
			case ResolvedTypeKind.SByte:
			case ResolvedTypeKind.Byte:
				return (1, 1);
			case ResolvedTypeKind.Char:
			case ResolvedTypeKind.Int16:
			case ResolvedTypeKind.UInt16:
				return (2, 2);
			case ResolvedTypeKind.Int32:
			case ResolvedTypeKind.UInt32:
			case ResolvedTypeKind.Single:
			case ResolvedTypeKind.IntPtr:
			case ResolvedTypeKind.UIntPtr:
			case ResolvedTypeKind.Class:
			case ResolvedTypeKind.Interface:
			case ResolvedTypeKind.Array:
			case ResolvedTypeKind.Pointer:
			case ResolvedTypeKind.ByRef:
			case ResolvedTypeKind.FunctionPointer:
				return (4, 4);
			case ResolvedTypeKind.Int64:
			case ResolvedTypeKind.UInt64:
			case ResolvedTypeKind.Double:
				return (8, 8);
			case ResolvedTypeKind.Enum:
				return Le32Layout(type.ElementType!, depth + 1, pnacl);
			case ResolvedTypeKind.Struct:
			{
				if (type.IsVector || type.Definition == null || type.Definition.IsExplicitLayout || Create(type) != null) return null;
				if (pnacl && depth != 0 && IsPnaclAlign8(type)) return (8, 8);
				int size = 0, alignment = 1;
				foreach (var field in type.InstanceFields)
				{
					var member = Le32Layout(field.FieldType, depth + 1, pnacl);
					if (member == null) return null;
					int count = type.InlineArrayLength > 1 ? type.InlineArrayLength : 1;
					size = (size + member.Value.Alignment - 1) / member.Value.Alignment * member.Value.Alignment + member.Value.Size * count;
					alignment = Math.Max(alignment, member.Value.Alignment);
				}
				if (size == 0) size = 1;
				return ((size + alignment - 1) / alignment * alignment, alignment);
			}
			default:
				return null;
		}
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
				var definition = type.Definition;
				if (definition is { HasLayoutInfo: true, PackingSize: > 0 }) alignment = Math.Min(alignment, definition.PackingSize);
				return alignment;
			}
			default:
				return 8;
		}
	}
}
