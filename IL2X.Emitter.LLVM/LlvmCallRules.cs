using System.Globalization;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// How one value travels between functions.
/// </summary>
/// <param name="Type">Its LLVM type in a signature: the type of the value, the integer or the pair a small struct travels as, or 'ptr'.</param>
/// <param name="ByAddress">A struct that travels as the address of memory that holds it.</param>
/// <param name="Attributes">What follows the type of such a parameter in a signature and in a call, with a space before it; empty for most.</param>
/// <param name="Parts">
/// Where the type the struct travels as is not what its memory holds (ARM64: an integer wider than the
/// struct, an array of registers), the parts it is put together of. Null where <paramref name="Type"/> is
/// read from the memory of the struct as it is, or is the pair <see cref="LlvmCallRules.PairOf"/> reads.
/// One list for each type, so two values of the same type are equal.
/// </param>
internal readonly record struct LlvmPassed(string Type, bool ByAddress, string Attributes, IReadOnlyList<LlvmPart>? Parts = null)
{
	/// <summary>The type with what follows it: how the parameter stands in a signature, and the argument in a call before its value.</summary>
	public string Text => Type + Attributes;
}

/// <summary>
/// One register of a struct that travels in registers: the type it has there, the type its bytes have in the
/// memory of the struct (narrower when the struct ends inside the register), and where they lie.
/// </summary>
internal readonly record struct LlvmPart(string Register, string Memory, int Offset);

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
///
/// Linux on ARM64 (the rules of the processor, AAPCS64), as Clang writes them: a struct of one to four
/// members that are all float or all double travels in that many vector registers ('[4 x float]'). Any
/// other struct of up to 16 bytes travels in one or two integer registers: 'i64' as an argument and an
/// integer of its own size as a result when it has up to 8 bytes, '[2 x i64]' above that, and 'i128' when it
/// is aligned to 16 bytes. The array is what makes LLVM pass all of it in registers or all of it on the
/// stack, so nothing depends on the parameters before it. A larger struct is passed as the address of a
/// copy the caller made, and returned into memory whose address has a register of its own ('sret'). Small
/// integers are passed as they are: the function that receives one widens it.
/// </summary>
internal sealed class LlvmCallRules
{
	private readonly LlvmEmitState state;
	private readonly Dictionary<ResolvedType, string[]?> halves = [];
	private readonly Dictionary<ResolvedType, (LlvmPassed Argument, LlvmPassed Result)> arm = [];

	public LlvmCallRules(LlvmEmitState state, bool windows, TargetArchitecture architecture, bool mac)
	{
		this.state = state;
		Windows = windows;
		Arm64 = architecture == TargetArchitecture.Arm64;
		Mac = mac;
	}

	/// <summary>The rules of Windows; those of System V or of ARM64 otherwise.</summary>
	public bool Windows { get; }

	/// <summary>The rules of ARM64 (AAPCS64).</summary>
	public bool Arm64 { get; }

	/// <summary>
	/// The program is for macOS. Its rules for ARM64 are those of the processor with one difference that
	/// shows in the IR: the caller widens an integer of 1 or 2 bytes, and a function relies on that
	/// ('zeroext' / 'signext', as with the System V rules).
	/// </summary>
	public bool Mac { get; }

	/// <summary>How a function returns a value of the type. <see cref="LlvmPassed.ByAddress"/>: into memory the caller names with a hidden first argument.</summary>
	public LlvmPassed Returned(ResolvedType type)
	{
		if (type.Kind != ResolvedTypeKind.Struct) return new LlvmPassed(state.ValueType(type), false, "");
		if (Windows)
		{
			string integer = WindowsInteger(type);
			return new LlvmPassed(integer, integer == "ptr", "");
		}
		if (Arm64) return ArmPassed(type).Result;
		return Halves(type) is { } parts ? new LlvmPassed(Join(parts), false, "") : new LlvmPassed("ptr", true, "");
	}

	/// <summary>
	/// 'zeroext' or 'signext' with a space before it for an integer of 1 or 2 bytes, where the C compiler of
	/// the platform widens such a value to 32 bits when it passes or returns it and relies on that when it
	/// receives one (Clang with the System V rules, and for ARM64 on macOS). Generated code widens what it
	/// hands out, an argument of a call and its own result, and relies on nothing it receives.
	/// </summary>
	public string Extension(ResolvedType type)
	{
		if (Windows || (Arm64 && !Mac)) return "";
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

	/// <summary>The types of the registers of a struct that travels as a pair or as an array of registers ('[2 x i64]'), or null for any other type.</summary>
	public static string[]? RegistersOf(string passedType)
	{
		if (PairOf(passedType) is { } pair) return pair;
		if (!passedType.StartsWith('[')) return null;
		int x = passedType.IndexOf(" x ", StringComparison.Ordinal);
		return Enumerable.Repeat(passedType[(x + 3)..^1], int.Parse(passedType.AsSpan(1, x - 1), NumberStyles.None, CultureInfo.InvariantCulture)).ToArray();
	}

	/// <summary>
	/// Reads a struct from its memory into the value it travels as (<see cref="LlvmPassed.Parts"/>). The name
	/// of the value; <paramref name="line"/> is given the instructions, and <paramref name="name"/> a new
	/// name for a value each time.
	/// </summary>
	public static string Load(LlvmPassed passed, string memory, Func<string> name, Action<string> line)
	{
		var parts = passed.Parts!;
		bool array = passed.Type.StartsWith('[');
		string whole = "poison";
		for (int i = 0; i != parts.Count; ++i)
		{
			string address = Part(parts[i], memory, name, line), read = name(), value = read;
			line(read + " = load " + parts[i].Memory + ", ptr " + address + ", align 1");
			if (parts[i].Memory != parts[i].Register)
			{
				value = name();
				line(value + " = zext " + parts[i].Memory + " " + read + " to " + parts[i].Register);
			}
			if (!array) return value;

			string next = name();
			line(next + " = insertvalue " + passed.Type + " " + whole + ", " + parts[i].Register + " " + value + ", " + i.ToString(CultureInfo.InvariantCulture));
			whole = next;
		}
		return whole;
	}

	/// <summary>Writes a struct that arrived as <paramref name="value"/> (<see cref="LlvmPassed.Parts"/>) into memory.</summary>
	public static void Store(LlvmPassed passed, string value, string memory, Func<string> name, Action<string> line)
	{
		var parts = passed.Parts!;
		bool array = passed.Type.StartsWith('[');
		for (int i = 0; i != parts.Count; ++i)
		{
			string part = value;
			if (array)
			{
				part = name();
				line(part + " = extractvalue " + passed.Type + " " + value + ", " + i.ToString(CultureInfo.InvariantCulture));
			}
			if (parts[i].Memory != parts[i].Register)
			{
				string narrow = name();
				line(narrow + " = trunc " + parts[i].Register + " " + part + " to " + parts[i].Memory);
				part = narrow;
			}
			line("store " + parts[i].Memory + " " + part + ", ptr " + Part(parts[i], memory, name, line) + ", align 1");
		}
	}

	/// <summary>The address of a part of a struct in memory.</summary>
	private static string Part(LlvmPart part, string memory, Func<string> name, Action<string> line)
	{
		if (part.Offset == 0) return memory;

		string address = name();
		line(address + " = getelementptr i8, ptr " + memory + ", i64 " + part.Offset.ToString(CultureInfo.InvariantCulture));
		return address;
	}

	// ---- ARM64 ----

	private (LlvmPassed Argument, LlvmPassed Result) ArmPassed(ResolvedType type)
	{
		if (!arm.TryGetValue(type, out var known)) arm.Add(type, known = ArmClassify(type));
		return known;
	}

	private (LlvmPassed Argument, LlvmPassed Result) ArmClassify(ResolvedType type)
	{
		int size = state.Layout.SizeOf(type);
		if (Homogeneous(type) is var (element, count, width))
		{
			var registers = new LlvmPart[count];
			for (int i = 0; i != count; ++i) registers[i] = new LlvmPart(element, element, i * width);
			var vectors = new LlvmPassed("[" + count.ToString(CultureInfo.InvariantCulture) + " x " + element + "]", false, "", registers);
			return (vectors, vectors);
		}
		if (size > 16)
		{
			// the address of a copy, which is the callee's
			var memory = new LlvmPassed("ptr", true, "");
			return (memory, memory);
		}
		if (state.Layout.AlignOf(type) >= 16)
		{
			var wide = new LlvmPassed("i128", false, "");
			return (wide, wide);
		}
		if (size <= 8)
		{
			string exact = "i" + (size * 8).ToString(CultureInfo.InvariantCulture);
			var result = new LlvmPassed(exact, false, "");
			return (size == 8 ? result : new LlvmPassed("i64", false, "", [new LlvmPart("i64", exact, 0)]), result);
		}
		string last = "i" + ((size - 8) * 8).ToString(CultureInfo.InvariantCulture);
		var pair = new LlvmPassed("[2 x i64]", false, "", [new LlvmPart("i64", "i64", 0), new LlvmPart("i64", last, 8)]);
		return (pair, pair);
	}

	/// <summary>
	/// The member type, the number of members and the size of a member of a struct that is one to four floats
	/// or one to four doubles and nothing else, as a C compiler sees a struct of C with the same fields at the
	/// same places; null for any other struct.
	/// </summary>
	private (string Element, int Count, int Width)? Homogeneous(ResolvedType type)
	{
		var members = new SortedDictionary<int, ResolvedTypeKind>();
		if (!Members(type, 0, members) || members.Count == 0) return null;

		var kind = members.Values.First();
		if (kind is not (ResolvedTypeKind.Single or ResolvedTypeKind.Double)) return null;
		int width = kind == ResolvedTypeKind.Single ? 4 : 8, next = 0;
		if (state.Layout.SizeOf(type) != members.Count * width) return null;
		foreach (var (offset, member) in members)
		{
			if (member != kind || offset != next) return null;
			next += width;
		}
		return (kind == ResolvedTypeKind.Single ? "float" : "double", members.Count, width);
	}

	/// <summary>Notes the members of the struct at <paramref name="start"/> by their place. False when it has more than four, or one that is not a number where another one is.</summary>
	private bool Members(ResolvedType type, int start, SortedDictionary<int, ResolvedTypeKind> members)
	{
		while (type.Kind == ResolvedTypeKind.Enum) type = type.ElementType!;
		if (type.Kind != ResolvedTypeKind.Struct)
		{
			if (members.TryGetValue(start, out var other) && other != type.Kind) return false;
			members[start] = type.Kind;
			return members.Count <= 4;
		}

		// a vector struct is its bytes to C (the struct the bridge declares for it)
		var fields = type.InstanceFields.ToList();
		if (type.IsVector || fields.Count == 0) return false;

		// a struct with one field that is larger than the field is an array of it, as in Classify
		int structSize = state.Layout.SizeOf(type), count = 1;
		if (fields.Count == 1 && type.Definition is { IsExplicitLayout: false })
		{
			count = Math.Max(1, structSize / Math.Max(1, state.Layout.SizeOf(fields[0].FieldType)));
			if (count > 4) return false;
		}
		foreach (var field in fields)
		{
			int offset = state.Layout.FieldOffset(field);
			int size = state.Layout.SizeOf(field.FieldType);
			for (int i = 0; i != count; ++i)
			{
				if (!Members(field.FieldType, start + offset + i * size, members)) return false;
			}
		}
		return true;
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
		if (Arm64) return ArmPassed(type).Argument;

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
