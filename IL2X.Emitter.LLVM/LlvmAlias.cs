namespace IL2X.Emitter.LLVM;

/// <summary>
/// What the emitter tells LLVM about which reads and writes can touch the same memory (type based alias
/// information, the '!tbaa' of a load or store).
///
/// Without it a write through a reference may change anything as far as LLVM knows, so a loop that writes
/// the elements of an array reads the length of the array again on every round, checks the index against
/// it again, and is not vectorized.
///
/// The kinds below never share a byte in a program, whatever it does within the rules of .NET: they are
/// different places by how objects are laid out and by who writes them.
///
/// The fields of objects are one kind, divided by the form a field is stored in (<see cref="FieldOf"/>): a
/// number of 8, 16, 32 or 64 bits, a float, a double, a reference or pointer. A class lays its fields
/// out side by side, so a field of one form shares no byte with a field of another, in the same object
/// or in any other. That is not so in a class with explicit layout, whose fields lie where the program
/// puts them: they all stay of the undivided kind, which overlaps with every form. (Today the fields of
/// such a class are laid out side by side like any other, with a warning; the rule is here so that it
/// holds on the day they overlap.) The fields of a struct have no kind, see below.
///
/// A read or write that carries no kind may touch anything. That is every access through a managed
/// pointer ('ref', the fields of a struct behind an address, a span) or an unmanaged one, every copy of a
/// struct, and everything the runtime does (its C code has the kinds of Clang, a tree of its own, which
/// LLVM takes to overlap with this one). So unsafe code needs no care: a pointer into an array may be
/// written through as any type.
///
/// What would break it is a field access on a reference that is not an object of that class, which only
/// Unsafe.As on an object can make: reading the elements or the length of an array as fields of a class,
/// or the reverse, or reading a field of one form where the class of the object has one of another (an
/// int where it has a float). Such a cast is not allowed by .NET either ("the caller must ensure the
/// cast is legal"). The core library does not do it; code that needs the memory of an array or the bytes
/// of a field takes a 'ref' to it. A cast to a class that has fields of the same forms at the same
/// places, which code does to reach the private fields of a class it cannot name, reads correctly:
/// that is why the forms are the division, and not the types or the fields themselves.
/// </summary>
internal static class LlvmAlias
{
	/// <summary>The reference to the type of an object, at the start of every object. Written when the object is created, by the runtime.</summary>
	public const string TypePointer = ", !tbaa !2";

	/// <summary>
	/// The length of an array or of one of its dimensions. Written when the array is created, by the runtime,
	/// which makes no array of a negative length (il2x_new_array, il2x_new_mdarray): the read says so too
	/// ('!range', 0 up to the largest int). LLVM needs that to see that the check of an index repeats the
	/// condition of a loop that counts up to the length. Once the length stays in a register it compares
	/// the index with it for equality, and a length that might be negative is then never reached.
	/// </summary>
	public const string Length = ", !tbaa !4, !range !13";

	/// <summary>The variable of a type that says its static constructor ran. Written by the runtime.</summary>
	public const string StaticInitFlag = ", !tbaa !6";

	/// <summary>A static field that is read or written by its name. Not a thread static field: its place comes from the runtime.</summary>
	public const string StaticField = ", !tbaa !8";

	/// <summary>
	/// A field of an object of a class, reached through a reference to the object, when nothing says which
	/// form it has: a field of a class with explicit layout. It overlaps with the fields of every form.
	/// </summary>
	public const string Field = ", !tbaa !10";

	/// <summary>
	/// A field of an object of a class without explicit layout, reached through a reference to the object:
	/// the kind of the form it is stored in, the LLVM type of its value (<see cref="LlvmEmitState.ValueType"/>).
	/// Signed and unsigned numbers, enums, bool and char are the numbers of their size, and every reference
	/// and pointer is one form. A form that is not listed is of the undivided kind.
	/// </summary>
	public static string FieldOf(string valueType) => valueType switch
	{
		"i8" => ", !tbaa !15",
		"i16" => ", !tbaa !17",
		"i32" => ", !tbaa !19",
		"i64" => ", !tbaa !21",
		"float" => ", !tbaa !23",
		"double" => ", !tbaa !25",
		"ptr" => ", !tbaa !27",
		_ => Field,
	};

	/// <summary>An element of an array, reached through a reference to the array and an index.</summary>
	public const string Element = ", !tbaa !12";

	/// <summary>
	/// The nodes the kinds above name: a root, and below it a type and the tag of an access for each kind;
	/// then the range of a length, which ends before the number it names; last the forms of fields, each
	/// a type below "field of an object" with its tag. The same in every module.
	/// </summary>
	public const string Definitions =
		"!0 = !{!\"IL2X\"}\n"
		+ "!1 = !{!\"type of an object\", !0, i64 0}\n"
		+ "!2 = !{!1, !1, i64 0}\n"
		+ "!3 = !{!\"length of an array\", !0, i64 0}\n"
		+ "!4 = !{!3, !3, i64 0}\n"
		+ "!5 = !{!\"static constructor ran\", !0, i64 0}\n"
		+ "!6 = !{!5, !5, i64 0}\n"
		+ "!7 = !{!\"static field\", !0, i64 0}\n"
		+ "!8 = !{!7, !7, i64 0}\n"
		+ "!9 = !{!\"field of an object\", !0, i64 0}\n"
		+ "!10 = !{!9, !9, i64 0}\n"
		+ "!11 = !{!\"element of an array\", !0, i64 0}\n"
		+ "!12 = !{!11, !11, i64 0}\n"
		+ "!13 = !{i32 0, i32 -2147483648}\n"
		+ "!14 = !{!\"field of 8 bits\", !9, i64 0}\n"
		+ "!15 = !{!14, !14, i64 0}\n"
		+ "!16 = !{!\"field of 16 bits\", !9, i64 0}\n"
		+ "!17 = !{!16, !16, i64 0}\n"
		+ "!18 = !{!\"field of 32 bits\", !9, i64 0}\n"
		+ "!19 = !{!18, !18, i64 0}\n"
		+ "!20 = !{!\"field of 64 bits\", !9, i64 0}\n"
		+ "!21 = !{!20, !20, i64 0}\n"
		+ "!22 = !{!\"float field\", !9, i64 0}\n"
		+ "!23 = !{!22, !22, i64 0}\n"
		+ "!24 = !{!\"double field\", !9, i64 0}\n"
		+ "!25 = !{!24, !24, i64 0}\n"
		+ "!26 = !{!\"reference or pointer field\", !9, i64 0}\n"
		+ "!27 = !{!26, !26, i64 0}\n";
}
