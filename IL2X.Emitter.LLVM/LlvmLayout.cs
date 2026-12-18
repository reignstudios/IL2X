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

	/// <summary>offsetof(il2x_type, size): for an array type, where the elements start.</summary>
	public const int TypeSizeOffset = 24;

	/// <summary>offsetof(il2x_type, vtable).</summary>
	public const int TypeVTableOffset = 48;

	/// <summary>
	/// Where the elements of an array of more than one dimension start (IL2X_MDARRAY_DATA_OFFSET of
	/// il2x_mdarray.h): behind the header and the lengths of the dimensions, which take whole headers so
	/// that the elements are aligned.
	/// </summary>
	public static int MultiDimDataOffset(int rank) => ArrayHeaderSize + (rank * 4 + ArrayHeaderSize - 1) / ArrayHeaderSize * ArrayHeaderSize;

	// il2x_exception_frame, the frame of a protected region. It holds a jmp_buf, whose size and alignment are
	// those of the C library of the platform: 256 bytes that start at a multiple of 16 on Windows x64, the
	// only platform so far. A new platform gives its own numbers here.

	/// <summary>sizeof(il2x_exception_frame).</summary>
	public const int ExceptionFrameSize = 288;

	/// <summary>The alignment of il2x_exception_frame, which is the one of its jmp_buf.</summary>
	public const int ExceptionFrameAlignment = 16;

	/// <summary>offsetof(il2x_exception_frame, context); 'previous' is the first member.</summary>
	public const int ExceptionFrameContextOffset = 16;

	/// <summary>sizeof(jmp_buf).</summary>
	public const int JumpBufferSize = 256;

	/// <summary>offsetof(il2x_exception_frame, gc_shadow).</summary>
	public const int ExceptionFrameShadowOffset = 272;

	/// <summary>offsetof(il2x_exception_frame, locals).</summary>
	public const int ExceptionFrameLocalsOffset = 280;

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
		if (type.Kind == ResolvedTypeKind.Struct && DeclaredLayout(type) is { } declared)
		{
			layouts.Add(type, declared);
			return declared;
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
	/// The layout of a struct that says where its fields lie or how large it is ([StructLayout] with Explicit,
	/// Size or Pack, and the fixed size buffers of C#), or null for a struct whose declaration changes nothing.
	///
	/// The result is what a C compiler makes of the struct the C emitter writes for the type (CStructLayout),
	/// whose rules decide which declarations count:
	///   a size           a union of that many bytes and the fields: the larger of the two, rounded up to the alignment
	///   a packing        the fields are aligned to the packing at most, and so is the struct; only when the packing
	///                    is below the alignment of a field, and not together with explicit offsets
	///   explicit offsets every field at its offset; the struct is aligned like the most aligned of its fields
	/// </summary>
	private Fields? DeclaredLayout(ResolvedType type)
	{
		var definition = type.Definition;
		if (definition == null || type.IsVector) return null;

		var fields = type.InstanceFields.ToList();
		int declaredSize = definition.HasLayoutInfo && definition.ClassSize > 0 ? definition.ClassSize : 0;
		if (fields.Count == 0 && declaredSize <= 1) return null;

		int natural = 1;
		foreach (var field in fields) natural = Math.Max(natural, StructAlignment.Alignment(field.FieldType));
		int pack = StructAlignment.IsPacked(type) && definition.PackingSize < natural ? definition.PackingSize : 0;

		bool isExplicit = definition.IsExplicitLayout;
		if (!isExplicit && declaredSize == 0 && pack == 0) return null;

		var offsets = new Dictionary<ResolvedField, int>();
		int alignment = 1;
		int end = 0;
		if (isExplicit)
		{
			foreach (var field in fields)
			{
				int offset = field.Definition.Offset;
				if (offset < 0) throw new CompilationException($"Field '{field.FullName}' of a type with explicit layout has no offset");
				offsets.Add(field, offset);
				end = Math.Max(end, offset + SizeOf(field.FieldType));
				alignment = Math.Max(alignment, AlignOf(field.FieldType));
			}

			// a block of constant data (the C# compiler declares those without fields) is aligned like the elements it holds
			if (fields.Count == 0 && definition.PackingSize is 2 or 4 or 8) alignment = definition.PackingSize;
		}
		else
		{
			foreach (var field in fields)
			{
				int fieldAlignment = AlignOf(field.FieldType);
				if (pack != 0) fieldAlignment = Math.Min(fieldAlignment, pack);
				end = RoundUp(end, fieldAlignment);
				offsets.Add(field, end);
				end += SizeOf(field.FieldType);
				alignment = Math.Max(alignment, fieldAlignment);
			}
		}

		int size = RoundUp(Math.Max(Math.Max(end, declaredSize), 1), alignment);
		return new Fields(size, alignment, offsets);
	}

	/// <summary>
	/// What is known of the address of a field when its struct lies at an address that is a multiple of
	/// <paramref name="baseAlignment"/>: the alignment of the field type, unless the struct places the field
	/// at an offset that is not a multiple of it (a packing, explicit offsets).
	/// </summary>
	public int FieldAlignment(ResolvedField field, int baseAlignment)
	{
		int alignment = Math.Min(AlignOf(field.FieldType), baseAlignment);
		int offset = FieldOffset(field);
		while (alignment > 1 && offset % alignment != 0) alignment /= 2;
		return alignment;
	}

	private static int RoundUp(int value, int alignment) => (value + alignment - 1) / alignment * alignment;
}
