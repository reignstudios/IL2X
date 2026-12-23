using System.Globalization;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// How one value travels between functions.
/// </summary>
/// <param name="Type">Its LLVM type in a signature: the type of the value, the integer or the pair a small struct travels as, or 'ptr'.</param>
/// <param name="ByAddress">A struct that travels as the address of memory that holds it.</param>
/// <param name="Attributes">What follows the type of such a parameter in a signature and in a call, with a space before it; empty for most.</param>
internal readonly record struct LlvmPassed(string Type, bool ByAddress, string Attributes)
{
	/// <summary>The type with what follows it: how the parameter stands in a signature, and the argument in a call before its value.</summary>
	public string Text => Type + Attributes;
}

/// <summary>
/// The calling rules of the platform the program is for: how the C compiler of that platform passes the same
/// values of C. Generated code, the bridge and native code call each other through function pointers with
/// nothing in between, so every function takes and returns its values exactly that way.
///
/// Windows on x64: a struct of 1, 2, 4 or 8 bytes travels as an integer of that size, whatever its fields
/// are. Any other struct is passed as the address of a copy the caller made, and returned into memory of the
/// caller whose address is a hidden first argument. Nothing depends on the other parameters.
///
/// Linux and macOS on x64 (the System V rules): a struct of up to 16 bytes travels in one or two registers,
/// each half ("eightbyte") in an integer register or, when it holds nothing but float and double fields, in
/// a vector register. A struct travels in memory instead (a copy on the stack, 'byval') when it is larger,
/// when a field of it lies at an address that is no multiple of its alignment, or when the registers that
/// are left do not hold all of it: so how a struct is passed depends on the parameters before it, and
/// <see cref="LlvmPassing"/> counts them. A larger struct is returned through a hidden first argument, which
/// takes an integer register.
/// </summary>
internal sealed class LlvmCallRules
{
	private readonly LlvmEmitState state;
	private readonly Dictionary<ResolvedType, string[]?> halves = [];

	public LlvmCallRules(LlvmEmitState state, bool windows)
	{
		this.state = state;
		Windows = windows;
	}

	/// <summary>The rules of Windows; those of System V otherwise.</summary>
	public bool Windows { get; }

	/// <summary>How a function returns a value of the type. <see cref="LlvmPassed.ByAddress"/>: into memory the caller names with a hidden first argument.</summary>
	public LlvmPassed Returned(ResolvedType type)
	{
		if (type.Kind != ResolvedTypeKind.Struct) return new LlvmPassed(state.ValueType(type), false, "");
		if (Windows)
		{
			string integer = WindowsInteger(type);
			return new LlvmPassed(integer, integer == "ptr", "");
		}
		return Halves(type) is { } parts ? new LlvmPassed(Join(parts), false, "") : new LlvmPassed("ptr", true, "");
	}

	/// <summary>
	/// 'zeroext' or 'signext' with a space before it for an integer of 1 or 2 bytes, where the C compiler of
	/// the platform widens such a value to 32 bits when it passes or returns it and relies on that when it
	/// receives one (Clang with the System V rules). Generated code widens what it hands out, an argument of
	/// a call and its own result, and relies on nothing it receives.
	/// </summary>
	public string Extension(ResolvedType type)
	{
		if (Windows) return "";
		while (type.Kind == ResolvedTypeKind.Enum) type = type.ElementType!;
		return type.Kind switch
		{
			ResolvedTypeKind.Boolean or ResolvedTypeKind.Byte or ResolvedTypeKind.Char or ResolvedTypeKind.UInt16 => " zeroext",
			ResolvedTypeKind.SByte or ResolvedTypeKind.Int16 => " signext",
			_ => ""
		};
	}

	/// <summary>The integer a struct travels as on Windows, or 'ptr'.</summary>
	private string WindowsInteger(ResolvedType type)
	{
		return state.Layout.SizeOf(type) switch
		{
			1 => "i8",
			2 => "i16",
			4 => "i32",
			8 => "i64",
			_ => "ptr"
		};
	}

	/// <summary>The type of a struct that travels in registers: its one half, or both as a pair.</summary>
	private static string Join(string[] parts) => parts.Length == 1 ? parts[0] : "{ " + parts[0] + ", " + parts[1] + " }";

	/// <summary>The members of the type of a struct that travels as a pair ('{ i64, double }'), or null for any other type.</summary>
	public static string[]? PairOf(string passedType)
	{
		if (!passedType.StartsWith('{')) return null;
		int comma = passedType.IndexOf(',');
		return [passedType[2..comma], passedType[(comma + 2)..^2]];
	}

	// ---- System V ----

	private enum Half
	{
		Nothing,
		Float,
		Integer
	}

	/// <summary>
	/// The types of the halves a struct travels as in registers by the System V rules, or null when it travels
	/// in memory. A half that is an integer has the type of the bytes the struct has there (i8 to i64, i24
	/// among them), so that reading it reads nothing behind the struct; a half of float and double fields is
	/// 'float' when the struct has four bytes there and 'double' otherwise, which is the same register with
	/// the same bits as the two floats Clang names.
	/// </summary>
	private string[]? Halves(ResolvedType type)
	{
		if (halves.TryGetValue(type, out var known)) return known;

		string[]? result = null;
		int size = state.Layout.SizeOf(type);
		if (size <= 16)
		{
			var classes = new Half[(size + 7) / 8];
			if (Classify(type, 0, classes))
			{
				result = new string[classes.Length];
				for (int i = 0; i != classes.Length; ++i)
				{
					int bytes = Math.Min(8, size - i * 8);
					result[i] = classes[i] == Half.Float && bytes is 4 or 8 ? (bytes == 4 ? "float" : "double")
						: "i" + (bytes * 8).ToString(CultureInfo.InvariantCulture);
				}
			}
		}
		halves.Add(type, result);
		return result;
	}

	/// <summary>
	/// Notes what the struct or value at <paramref name="start"/> has in each half, as a C compiler sees a
	/// struct of C with the same fields at the same places: that is what native code declares for a struct it
	/// is passed. False when a field lies at an address that is no multiple of its alignment: such a struct
	/// travels in memory.
	/// </summary>
	private bool Classify(ResolvedType type, int start, Half[] classes)
	{
		while (type.Kind == ResolvedTypeKind.Enum) type = type.ElementType!;
		if (type.Kind != ResolvedTypeKind.Struct)
		{
			int size = state.Layout.SizeOf(type);
			if (start % size != 0) return false;
			Note(classes, start, size, type.Kind is ResolvedTypeKind.Single or ResolvedTypeKind.Double ? Half.Float : Half.Integer);
			return true;
		}

		var fields = type.InstanceFields.ToList();
		int structSize = state.Layout.SizeOf(type);
		if (fields.Count == 0)
		{
			// the placeholder member of a struct without fields, or the bytes of one that only has a size
			Note(classes, start, structSize, Half.Integer);
			return true;
		}

		// A struct with one field that is larger than the field is an array of it: a fixed size buffer of C#
		// ('fixed float values[4]' is a struct with the size 16 and one float) or an inline array.
		int count = 1;
		if (fields.Count == 1 && !type.IsVector && type.Definition is { IsExplicitLayout: false })
		{
			count = Math.Max(1, structSize / Math.Max(1, state.Layout.SizeOf(fields[0].FieldType)));
		}
		else if (!type.IsVector && type.Definition is { HasLayoutInfo: true, ClassSize: > 0 })
		{
			// any other struct that names its size: what its fields leave open is taken for bytes
			Note(classes, start, structSize, Half.Integer);
		}

		foreach (var field in fields)
		{
			int offset = state.Layout.FieldOffset(field);
			int size = state.Layout.SizeOf(field.FieldType);
			for (int i = 0; i != count; ++i)
			{
				if (!Classify(field.FieldType, start + offset + i * size, classes)) return false;
			}
		}
		return true;
	}

	private static void Note(Half[] classes, int start, int size, Half half)
	{
		for (int i = start / 8; i < classes.Length && i * 8 < start + size; ++i)
		{
			if (half > classes[i]) classes[i] = half;
		}
	}

	/// <summary>
	/// How the next parameter of a function is passed, given what the parameters before it have taken.
	/// </summary>
	/// <param name="integers">The integer registers that are left; counted down.</param>
	/// <param name="floats">The vector registers that are left; counted down.</param>
	public LlvmPassed Next(ResolvedType type, ref int integers, ref int floats)
	{
		if (type.Kind != ResolvedTypeKind.Struct)
		{
			var kind = type;
			while (kind.Kind == ResolvedTypeKind.Enum) kind = kind.ElementType!;
			if (kind.Kind is ResolvedTypeKind.Single or ResolvedTypeKind.Double) --floats;
			else --integers;
			return new LlvmPassed(state.ValueType(type), false, "");
		}
		if (Windows)
		{
			string integer = WindowsInteger(type);
			return new LlvmPassed(integer, integer == "ptr", "");
		}

		if (Halves(type) is { } parts)
		{
			int neededFloats = parts.Count(part => part is "float" or "double");
			int neededIntegers = parts.Length - neededFloats;

			// all of a struct travels in registers or none of it
			if (neededIntegers <= Math.Max(integers, 0) && neededFloats <= Math.Max(floats, 0))
			{
				integers -= neededIntegers;
				floats -= neededFloats;
				return new LlvmPassed(Join(parts), false, "");
			}
		}

		// a copy on the stack, which is the callee's: Clang aligns it to 8 at least
		int alignment = Math.Max(8, state.Layout.AlignOf(type));
		return new LlvmPassed("ptr", true, " byval(" + state.ValueType(type) + ") align " + alignment.ToString(CultureInfo.InvariantCulture));
	}
}

/// <summary>
/// The parameters of one function, in their order: says how each is passed (<see cref="LlvmCallRules"/>).
/// </summary>
internal sealed class LlvmPassing
{
	private readonly LlvmCallRules rules;
	private int integers = 6;
	private int floats = 8;

	/// <param name="returnType">What the function returns: a struct that is returned into memory takes the first integer register for its address.</param>
	public LlvmPassing(LlvmCallRules rules, ResolvedType returnType)
	{
		this.rules = rules;
		if (returnType.Kind == ResolvedTypeKind.Struct && rules.Returned(returnType).ByAddress) --integers;
	}

	/// <summary>How the next parameter is passed.</summary>
	public LlvmPassed Next(ResolvedType type) => rules.Next(type, ref integers, ref floats);

	/// <summary>The next parameter is a reference or an address.</summary>
	public void NextPointer() => --integers;
}
