using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// Where the fields of objects and values lie, and how large they are.
///
/// The C emitter leaves this to the C compiler: it writes a struct per type. The IR of this target has no
/// struct types for managed types. Code reaches a field at its offset from the start of the object, and the
/// offsets are worked out here, by the rules the C compiler of the platform applies to the structs the C
/// emitter writes: a class starts with its base class, every field lies at the next multiple of its
/// alignment, and the size is a multiple of the largest alignment. The runtime is the same C for both
/// targets and sees the same objects.
///
/// Sizes are those of 64 bit targets (the only ones so far).
/// </summary>
internal sealed class LlvmLayout
{
	public const int PointerSize = 8;

	/// <summary>sizeof(il2x_object): the header every object starts with.</summary>
	public const int ObjectSize = 8;

	/// <summary>sizeof(il2x_array) and sizeof(il2x_array_header): the elements of an array start here.</summary>
	public const int ArrayHeaderSize = 16;

	/// <summary>offsetof(il2x_array, length).</summary>
	public const int ArrayLengthOffset = 8;

	private sealed record Fields(int Size, int Alignment, Dictionary<ResolvedField, int> Offsets);

	private readonly Dictionary<ResolvedType, Fields> layouts = [];

	/// <summary>Size of a value of the type: of the reference for classes, interfaces and arrays.</summary>
	public int SizeOf(ResolvedType type)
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
			case ResolvedTypeKind.Int64:
			case ResolvedTypeKind.UInt64:
			case ResolvedTypeKind.Double:
				return 8;
			case ResolvedTypeKind.Enum:
				return SizeOf(type.ElementType!);
			case ResolvedTypeKind.Struct:
				return Layout(type).Size;
			case ResolvedTypeKind.Void:
				throw new CompilationException("Internal error: void has no size");
			default:
				return PointerSize;
		}
	}

	/// <summary>Alignment of a value of the type.</summary>
	public int AlignOf(ResolvedType type)
	{
		return type.Kind switch
		{
			ResolvedTypeKind.Enum => AlignOf(type.ElementType!),
			ResolvedTypeKind.Struct => Layout(type).Alignment,
			_ => SizeOf(type)
		};
	}

	/// <summary>Size of an object of the class, which is what the runtime allocates for one.</summary>
	public int InstanceSize(ResolvedType type)
	{
		if (type == type.Context.Object) return ObjectSize;
		if (type == type.Context.Array) return ArrayHeaderSize;
		if (LlvmNames.IsStaticClass(type)) return 0;
		return Layout(type).Size;
	}

	/// <summary>Where a value lies in its box: behind the object header.</summary>
	public int BoxedValueOffset(ResolvedType valueType) => RoundUp(ObjectSize, AlignOf(valueType));

	/// <summary>Size of a value of the type as an object on the heap.</summary>
	public int BoxedSize(ResolvedType valueType)
	{
		return RoundUp(BoxedValueOffset(valueType) + SizeOf(valueType), Math.Max(PointerSize, AlignOf(valueType)));
	}

	/// <summary>Offset of an instance field from the start of the object or value it is part of.</summary>
	public int FieldOffset(ResolvedField field)
	{
		if (!Layout(field.DeclaringType).Offsets.TryGetValue(field, out int offset))
		{
			throw new CompilationException($"Internal error: field '{field.FullName}' has no place in the layout of its type");
		}
		return offset;
	}

	/// <summary>
	/// Where the references of an object of the class lie, for the collector: every field that holds a
	/// reference or an address, the ones of base classes and of embedded structs included.
	/// </summary>
	public List<int> ClassReferenceOffsets(ResolvedType type)
	{
		var offsets = new List<int>();
		AppendClass(type, offsets);
		return offsets;

		void AppendClass(ResolvedType current, List<int> result)
		{
			if (current.Kind != ResolvedTypeKind.Class) return;
			if (current.BaseType is { Kind: ResolvedTypeKind.Class } parent && parent != parent.Context.Object) AppendClass(parent, result);
			AppendFields(current, 0, result);
		}
	}

	/// <summary>Where the references of a value of the type lie: offset 0 for a reference, the fields of a struct.</summary>
	public List<int> ValueReferenceOffsets(ResolvedType type)
	{
		var offsets = new List<int>();
		if (type.IsObjectReference) offsets.Add(0);
		else if (type.Kind == ResolvedTypeKind.Struct && type.ContainsReferences) AppendFields(type, 0, offsets);
		return offsets;
	}

	private void AppendFields(ResolvedType type, int start, List<int> offsets)
	{
		// the elements of an inline array follow its one field
		int length = type.InlineArrayLength > 1 ? type.InlineArrayLength : 1;
		foreach (var field in type.InstanceFields)
		{
			int offset = start + FieldOffset(field);
			int size = SizeOf(field.FieldType);
			if (field.FieldType.IsObjectReference || field.FieldType.Kind == ResolvedTypeKind.ByRef)
			{
				for (int i = 0; i != length; ++i) offsets.Add(offset + i * size);
			}
			else if (field.FieldType.Kind == ResolvedTypeKind.Struct && field.FieldType.ContainsReferences)
			{
				for (int i = 0; i != length; ++i) AppendFields(field.FieldType, offset + i * size, offsets);
			}
		}
	}

	private Fields Layout(ResolvedType type)
	{
		if (layouts.TryGetValue(type, out var layout)) return layout;
		if (type.Kind is not (ResolvedTypeKind.Struct or ResolvedTypeKind.Class))
		{
			throw new CompilationException($"Internal error: '{type.FullName}' has no fields to lay out");
		}
		if (type.Kind == ResolvedTypeKind.Struct && HasDeclaredLayout(type))
		{
			throw new CompilationException($"Structs with a declared layout ([StructLayout] with Explicit, Size or Pack, fixed size buffers) are not supported by the LLVM target yet: {type.FullName}");
		}

		int offset = 0;
		int alignment = 1;
		if (type.Kind == ResolvedTypeKind.Class && type.BaseType is { } baseType)
		{
			// the base class comes first, so a reference to an object is also one to each of its base classes
			offset = InstanceSize(baseType);
			alignment = PointerSize;
		}

		var offsets = new Dictionary<ResolvedField, int>();
		foreach (var field in type.InstanceFields)
		{
			int fieldAlignment = AlignOf(field.FieldType);
			offset = RoundUp(offset, fieldAlignment);
			offsets.Add(field, offset);
			offset += SizeOf(field.FieldType) * (type.InlineArrayLength > 1 ? type.InlineArrayLength : 1);
			alignment = Math.Max(alignment, fieldAlignment);
		}

		// a struct without fields has the size 1, like the placeholder member the C emitter gives it
		if (offset == 0) offset = 1;

		layout = new Fields(RoundUp(offset, alignment), alignment, offsets);
		layouts.Add(type, layout);
		return layout;
	}

	/// <summary>
	/// The struct says where its fields lie or how large it is, in a way that changes its layout: what the C
	/// emitter writes a union for (CStructLayout).
	/// </summary>
	private static bool HasDeclaredLayout(ResolvedType type)
	{
		var definition = type.Definition;
		if (definition == null || type.IsVector) return false;

		int size = definition.HasLayoutInfo && definition.ClassSize > 0 ? definition.ClassSize : 0;
		if (!type.InstanceFields.Any() && size <= 1) return false;

		int natural = 1;
		foreach (var field in type.InstanceFields) natural = Math.Max(natural, StructAlignment.Alignment(field.FieldType));
		bool packed = StructAlignment.IsPacked(type) && definition.PackingSize < natural;
		return definition.IsExplicitLayout || size != 0 || packed;
	}

	private static int RoundUp(int value, int alignment) => (value + alignment - 1) / alignment * alignment;
}
