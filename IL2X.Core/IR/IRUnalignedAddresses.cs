using IL2X.Core.Emitters.C;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.IR;

/// <summary>
/// The addresses in a method body that need not be a multiple of the alignment of what they point to. They
/// all start at the address of a field that lies unaligned in its struct (<see cref="CStructLayout.IsUnaligned"/>:
/// a struct with a Pack, or explicit offsets), and reach everything that is made of such an address in the
/// method: the fields of a struct that lies there, the variables it is copied to ('ref' locals, the
/// pointer of a 'fixed' statement), pointer arithmetic on it and what a method returns that was given it
/// and returns a reference or a pointer.
///
/// Only a target that reads and writes values at aligned addresses alone needs to know them
/// (<see cref="TargetDescription.NeedsAlignedAddresses"/>). A variable counts as holding such an address when
/// any assignment in the method gives it one, wherever that assignment is: an address that is taken for
/// unaligned without being it is read and written correctly, only slower.
/// </summary>
public sealed class IRUnalignedAddresses
{
	private readonly HashSet<IRVariable> variables = [];

	private IRUnalignedAddresses()
	{
	}

	/// <summary>The unaligned addresses of the method, or null when it has none, as nearly every method.</summary>
	public static IRUnalignedAddresses? Find(IRMethod method)
	{
		bool any = false;
		foreach (var node in method.AllNodes())
		{
			if (node is IRFieldAddress address && CStructLayout.IsUnaligned(address.Field))
			{
				any = true;
				break;
			}
		}
		if (!any) return null;

		var result = new IRUnalignedAddresses();
		for (bool changed = true; changed;)
		{
			changed = false;
			foreach (var block in method.Blocks)
			{
				foreach (var statement in block.Statements)
				{
					var (target, value) = statement switch
					{
						IRAssign assign => (assign.Target, assign.Value),
						// a pointer variable that is written through its own address
						IRStoreIndirect { Address: IRVariableAddress variable } store => (variable.Variable, store.Value),
						_ => (null, null)
					};
					if (target != null && result.Contains(value!) && result.variables.Add(target)) changed = true;
				}
			}
		}
		return result;
	}

	/// <summary>Whether the value is an address that need not be aligned for what it points to.</summary>
	public bool Contains(IRExpression address)
	{
		switch (address)
		{
			case IRVariableRef reference:
				return variables.Contains(reference.Variable);

			case IRFieldAddress field:
				// a field of a struct that itself lies at such an address
				return CStructLayout.IsUnaligned(field.Field) || (field.Field.DeclaringType.IsValueType && Contains(field.Target));

			case IRConvert convert:
				return IsAddress(convert.Type) && Contains(convert.Operand);

			case IRBinary { Op: IRBinaryOp.Add or IRBinaryOp.Subtract } sum:
				return IsAddress(sum.Type) && (Contains(sum.Left) || Contains(sum.Right));

			case IRCall call:
			{
				// Unsafe.Add, Unsafe.As and the like: what they return is made of what they were given
				if (call.Type.Kind is not (ResolvedTypeKind.ByRef or ResolvedTypeKind.Pointer)) return false;
				foreach (var argument in call.Operands)
				{
					if (Contains(argument)) return true;
				}
				return false;
			}

			default:
				return false;
		}
	}

	private static bool IsAddress(ResolvedType type) =>
		type.Kind is ResolvedTypeKind.ByRef or ResolvedTypeKind.Pointer or ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr;

	/// <summary>
	/// Whether a value of the type that is read or written through an unaligned address has to be accessed in
	/// a way that works at any address. Not what has no alignment (bytes, structs of bytes, packed structs),
	/// and not references: the collector reads those where they lie, so a struct that holds one is never packed.
	/// </summary>
	public static bool NeedsAlignment(ResolvedType type) =>
		type.Kind != ResolvedTypeKind.Void && !type.ContainsReferences && CStructLayout.Alignment(type) > 1;

	/// <summary>
	/// Whether a method works with the addresses it is given as such, so that it has to get the address itself
	/// and not that of a copy: it returns a reference or a pointer, returns or is a member of a ref struct (a
	/// Span keeps the address), or belongs to one of the classes that compare, measure and reinterpret
	/// addresses (Unsafe.AreSame, Unsafe.ByteOffset, MemoryMarshal.CreateSpan).
	/// </summary>
	public static bool KeepsAddresses(ResolvedMethod method)
	{
		if (method.ReturnType.Kind is ResolvedTypeKind.ByRef or ResolvedTypeKind.Pointer || IsRefStruct(method.ReturnType)) return true;

		var declaring = method.DeclaringType;
		if (!method.IsStatic && IsRefStruct(declaring)) return true;
		return declaring.FullName is "System.Runtime.CompilerServices.Unsafe" or "System.Runtime.InteropServices.MemoryMarshal";
	}

	private static bool IsRefStruct(ResolvedType type)
	{
		if (type.Kind != ResolvedTypeKind.Struct || type.Definition is not { HasCustomAttributes: true } definition) return false;
		foreach (var attribute in definition.CustomAttributes)
		{
			if (attribute.AttributeType.FullName == "System.Runtime.CompilerServices.IsByRefLikeAttribute") return true;
		}
		return false;
	}
}
