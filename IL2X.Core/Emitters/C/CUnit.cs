using IL2X.Core.TypeSystem;

namespace IL2X.Core.Emitters.C;

/// <summary>
/// Generated C code for one type (or one generated helper such as the string table), split into the sections
/// that have to be ordered differently depending on the output layout:
///  - <see cref="ForwardDeclaration"/>: the type name, enough to declare pointers and prototypes (N_decl.h)
///  - <see cref="Structs"/>: complete struct definitions, which need the structs they embed defined first (N.h)
///  - <see cref="Declarations"/>: extern variables and function prototypes (N.h)
///  - <see cref="Code"/>: definitions (N.c)
/// </summary>
internal sealed class CUnit
{
	public CUnit(string name, ResolvedType? type = null)
	{
		Type = type;

		// long names of generic instantiations would exceed path limits
		FileName = name.Length <= 80 ? name : name[..70].TrimEnd('_') + "_" + (type?.Id ?? 0);
	}

	public ResolvedType? Type { get; }

	/// <summary>File name without extension.</summary>
	public string FileName { get; }

	public string ForwardDeclaration { get; set; } = "";
	public string Structs { get; set; } = "";
	public string Declarations { get; set; } = "";
	public string Code { get; set; } = "";

	/// <summary>Types whose complete definition <see cref="Structs"/> embeds.</summary>
	public HashSet<ResolvedType> StructDependencies { get; } = [];

	/// <summary>
	/// Types whose complete definition <see cref="Declarations"/> embeds: what the call frames of methods with
	/// the resumable ABI hold by value. Unlike <see cref="StructDependencies"/> these can go in circles (a method
	/// of A returns a B and a method of B returns an A).
	/// </summary>
	public HashSet<ResolvedType> FrameDependencies { get; } = [];

	/// <summary>Types the header mentions; their forward declarations are enough.</summary>
	public HashSet<ResolvedType> HeaderDependencies { get; } = [];

	/// <summary>Types <see cref="Code"/> uses; it needs their complete headers.</summary>
	public HashSet<ResolvedType> CodeDependencies { get; } = [];

	/// <summary>Native headers named by NativeExtern attributes of functions the code calls.</summary>
	public SortedSet<string> NativeHeaders { get; } = new(StringComparer.Ordinal);

	/// <summary>Native headers the declarations in the header of the unit need (the vector types of il2x_simd.h).</summary>
	public SortedSet<string> HeaderNativeHeaders { get; } = new(StringComparer.Ordinal);

	/// <summary>Every native header the unit needs.</summary>
	public IEnumerable<string> AllNativeHeaders => NativeHeaders.Union(HeaderNativeHeaders);

	public bool HeaderUsesStrings { get; set; }
	public bool CodeUsesStrings { get; set; }

	public bool HasForwardDeclaration => ForwardDeclaration.Length != 0;
	public bool HasHeader => Structs.Length != 0 || Declarations.Length != 0;
	public bool HasCode => Code.Length != 0;
	public bool IsEmpty => !HasForwardDeclaration && !HasHeader && !HasCode;
}
