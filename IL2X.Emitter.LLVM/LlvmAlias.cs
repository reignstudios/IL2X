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
/// different places by how objects are laid out and by who writes them. Types of fields play no part: two
/// fields of an object are of one kind whatever their types, so a class with explicit layout, whose fields
/// overlap, is read correctly.
///
/// A read or write that carries no kind may touch anything. That is every access through a managed
/// pointer ('ref', the fields of a struct behind an address, a span) or an unmanaged one, every copy of a
/// struct, and everything the runtime does (its C code has the kinds of Clang, a tree of its own, which
/// LLVM takes to overlap with this one). So unsafe code needs no care: a pointer into an array may be
/// written through as any type.
///
/// What would break it is a field access on a reference that is not an object of that class, which only
/// Unsafe.As on an object can make: reading the elements or the length of an array as fields of a class,
/// or the reverse. Such a cast is not allowed by .NET either ("the caller must ensure the cast is legal").
/// The core library does not do it; code that needs the memory of an array takes a 'ref' to it.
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

	/// <summary>A field of an object of a class, reached through a reference to the object.</summary>
	public const string Field = ", !tbaa !10";

	/// <summary>An element of an array, reached through a reference to the array and an index.</summary>
	public const string Element = ", !tbaa !12";

	/// <summary>
	/// The nodes the kinds above name: a root, and below it a type and the tag of an access for each kind;
	/// last the range of a length, which ends before the number it names. The same in every module.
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
		+ "!13 = !{i32 0, i32 -2147483648}\n";
}
