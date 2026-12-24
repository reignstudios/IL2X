using System.Text;
using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

/// <summary>
/// What a program knows of its types when it runs (System.Type): the class <c>IL2X/Types</c> of the jar,
/// whose one method returns a text with a line for each type. The core library reads it when the first Type
/// is asked for (System.RuntimeType), and the number of a type is the number of its line.
///
/// A line has nine fields, separated by tabs: the name of the class of Java the objects of the type have
/// (with dots, as <c>Class.getName</c> writes it; empty when the type has no objects or another type has that
/// class), the full name of the type, its flags, the numbers of its base type and of its element type (the
/// elements of an array, the type an enum is stored as, the T of a Nullable&lt;T&gt;; -1 for none), the numbers
/// of its interfaces, the names and the values of the members of an enum, and the numbers of the interfaces
/// its objects are used through by variance without the type implementing them, each list with commas.
///
/// The JVM has one class for the arrays of <c>int</c> and of <c>uint</c> and of every enum that is stored
/// as one: the type of such an array object is the one with the plainest element type.
/// </summary>
internal static class JavaTypeTable
{
	public const string ClassName = "IL2X/Types";
	public const string DataMethod = "data", DataDescriptor = "()[Ljava/lang/String;";

	// the flags of a type, as System.RuntimeType of the core library reads them
	private const int FlagEnumFlags = 0x1, FlagValueType = 0x2, FlagInterface = 0x4, FlagArray = 0x8, FlagEnum = 0x10, FlagAbstract = 0x20,
		FlagGeneric = 0x40, FlagPrimitive = 0x80, FlagNullable = 0x100, FlagSealed = 0x400;

	/// <summary>The most characters one string constant of the text has: each can need three bytes of the 65535 a constant has.</summary>
	private const int ChunkLength = 20000;

	/// <summary>The number of a type: its line in the text.</summary>
	public static int NumberOf(JavaEmitState state, ResolvedType type)
	{
		if (!state.TypeNumbers.TryGetValue(type, out int number))
		{
			number = state.DescribedTypes.Count;
			state.TypeNumbers.Add(type, number);
			state.DescribedTypes.Add(type);
		}
		return number;
	}

	/// <summary>The type has objects a program can ask for their type.</summary>
	private static bool HasObjects(ResolvedType type)
	{
		if (type.IsPointerLike || type.IsGenericDefinition || type.Definition == null && !type.IsArray) return false;
		return type.IsConstructed || type.IsBoxed;
	}

	public static ClassWriter Emit(JavaEmitState state)
	{
		// every type an object can be of, and what the described types name
		foreach (var type in state.Program.UsedTypes)
		{
			if (HasObjects(type)) NumberOf(state, type);
		}
		var described = state.DescribedTypes;
		for (int i = 0; i < described.Count; ++i)
		{
			var type = described[i];
			if (type.BaseType is { } baseType) NumberOf(state, baseType);
			if (ElementOf(type) is { } element) NumberOf(state, element);
			foreach (var implemented in type.Interfaces) NumberOf(state, implemented);
		}

		// which type gets a class of Java that several have
		var owners = new Dictionary<string, (ResolvedType Type, int Rank)>(StringComparer.Ordinal);
		foreach (var type in described)
		{
			if (JavaNameOf(state, type) is not { } name) continue;
			int rank = RankOf(state, type);
			if (!owners.TryGetValue(name, out var owner) || rank < owner.Rank) owners[name] = (type, rank);
		}

		// the described interfaces with variant type parameters, by the generic interface they are made of
		var variant = new Dictionary<Mono.Cecil.TypeDefinition, List<ResolvedType>>();
		foreach (var type in described)
		{
			if (!type.IsVariantInterface) continue;
			if (!variant.TryGetValue(type.Definition!, out var list)) variant.Add(type.Definition!, list = []);
			list.Add(type);
		}

		var chunks = new List<string>();
		var text = new StringBuilder();
		foreach (var type in described)
		{
			var line = new StringBuilder();
			string? javaName = JavaNameOf(state, type);
			if (javaName != null && owners[javaName].Type == type) line.Append(javaName);
			line.Append('\t').Append(type.FullName);
			line.Append('\t').Append(FlagsOf(type));
			line.Append('\t').Append(type.BaseType is { } baseType ? state.TypeNumbers[baseType] : -1);
			line.Append('\t').Append(ElementOf(type) is { } element ? state.TypeNumbers[element] : -1);
			line.Append('\t').AppendJoin(',', type.Interfaces.Select(implemented => state.TypeNumbers[implemented]));

			var members = type.Kind == ResolvedTypeKind.Enum ? EnumMembers(type) : [];
			line.Append('\t').AppendJoin(',', members.Select(member => member.Name));
			line.Append('\t').AppendJoin(',', members.Select(member => member.Value));
			line.Append('\t').AppendJoin(',', VariantsOf(type, variant).Select(target => state.TypeNumbers[target]));
			line.Append('\n');

			if (text.Length != 0 && text.Length + line.Length > ChunkLength)
			{
				chunks.Add(text.ToString());
				text.Clear();
			}
			for (int start = 0; start < line.Length; start += ChunkLength)
			{
				// a line that is longer than a constant may be (an enum with thousands of members) is cut
				int length = Math.Min(ChunkLength, line.Length - start);
				if (length == line.Length) text.Append(line);
				else chunks.Add(line.ToString(start, length));
			}
		}
		if (text.Length != 0) chunks.Add(text.ToString());

		var writer = new ClassWriter(state.Version, Access.Public | Access.Final | Access.Super, ClassName, "java/lang/Object");
		var code = writer.AddMethod(Access.Public | Access.Static, DataMethod, DataDescriptor);
		code.PushInt(chunks.Count);
		code.NewArray("Ljava/lang/String;");
		for (int i = 0; i < chunks.Count; ++i)
		{
			code.Op(Opcode.Dup);
			code.PushInt(i);
			code.PushString(chunks[i]);
			code.Op(Opcode.Aastore);
		}
		code.Return();
		return writer;
	}

	/// <summary>The described interfaces the type does not implement and can be used through all the same, by variance.</summary>
	private static List<ResolvedType> VariantsOf(ResolvedType type, Dictionary<Mono.Cecil.TypeDefinition, List<ResolvedType>> variant)
	{
		var result = new List<ResolvedType>();
		if (variant.Count == 0) return result;

		void Add(ResolvedType implemented)
		{
			if (!implemented.IsVariantInterface || !variant.TryGetValue(implemented.Definition!, out var candidates)) return;
			foreach (var candidate in candidates)
			{
				if (candidate != type && !type.Interfaces.Contains(candidate) && !result.Contains(candidate) && type.FindVariantOf(candidate) != null) result.Add(candidate);
			}
		}

		if (type.IsInterface) Add(type);
		foreach (var implemented in type.Interfaces) Add(implemented);
		return result;
	}

	/// <summary>The type the line of a type names next to its base: the elements of an array, what an enum is stored as, the T of a Nullable&lt;T&gt;.</summary>
	private static ResolvedType? ElementOf(ResolvedType type)
	{
		if (type.IsArray || type.Kind == ResolvedTypeKind.Enum) return type.ElementType;
		return TypeSystemContext.IsNullable(type) ? type.GenericArguments[0] : null;
	}

	private static int FlagsOf(ResolvedType type)
	{
		int flags = 0;
		if (type.IsValueType) flags |= FlagValueType;
		if (type.IsInterface) flags |= FlagInterface;
		if (type.IsArray) flags |= FlagArray;
		if (type.IsAbstract) flags |= FlagAbstract;
		if (type.IsSealed || type.IsValueType || type.IsArray) flags |= FlagSealed;
		if (type.GenericArguments.Count != 0) flags |= FlagGeneric;
		if (type.IsPrimitive) flags |= FlagPrimitive;
		if (TypeSystemContext.IsNullable(type)) flags |= FlagNullable;
		if (type.Kind == ResolvedTypeKind.Enum)
		{
			flags |= FlagEnum;
			if (type.Definition is { HasCustomAttributes: true } definition && definition.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "System.FlagsAttribute")) flags |= FlagEnumFlags;
		}
		return flags;
	}

	/// <summary>The name <c>Class.getName</c> gives the class of the objects of a type, or null for a type without objects.</summary>
	private static string? JavaNameOf(JavaEmitState state, ResolvedType type)
	{
		if (type.IsArray)
		{
			if (type.ElementType!.IsPointerLike) return null;
			if (type.IsSZArray) return state.Names.FieldDescriptor(type).Replace('/', '.');

			// several dimensions: all such arrays are objects of one class, so the name is the class of the
			// array with the elements and the number of dimensions, which RuntimeType.Of puts together
			return state.Names.DataDescriptor(type).Replace('/', '.') + "," + type.ArrayRank;
		}
		if (type.IsInterface || type.IsPointerLike || type.IsGenericDefinition || type.Definition == null) return null;
		if (type.Kind is not (ResolvedTypeKind.Class or ResolvedTypeKind.Struct or ResolvedTypeKind.Enum) && !type.IsPrimitive) return null;
		if (type.Kind == ResolvedTypeKind.Void) return null;
		return state.Names.ClassName(type).Replace('/', '.');
	}

	/// <summary>Which of the types with the same class of Java the objects of that class are of: the lowest number.</summary>
	private static int RankOf(JavaEmitState state, ResolvedType type)
	{
		if (type.IsArray)
		{
			var element = type.ElementType!;
			while (element.IsArray) element = element.ElementType!;
			if (element.IsInterface) return 3;
			return element.Kind switch
			{
				ResolvedTypeKind.Enum => 2,
				ResolvedTypeKind.SByte or ResolvedTypeKind.UInt16 or ResolvedTypeKind.UInt32 or ResolvedTypeKind.UInt64 or ResolvedTypeKind.IntPtr or ResolvedTypeKind.UIntPtr => 1,
				_ => 0,
			};
		}
		if (type == state.Types.Object) return 0;
		if (type.IsAbstract) return 3;
		return type.Definition is { IsPublic: true } or { IsNestedPublic: true } ? 1 : 2;
	}

	/// <summary>The members of an enum in the order .NET lists them: by their values as unsigned numbers of 64 bits.</summary>
	private static List<(string Name, long Value)> EnumMembers(ResolvedType type)
	{
		var members = new List<(string Name, long Value)>();
		foreach (var field in type.Definition!.Fields)
		{
			if (!field.IsStatic || !field.HasConstant) continue;
			long value = field.Constant switch
			{
				sbyte number => number,
				byte number => number,
				short number => number,
				ushort number => number,
				char number => number,
				int number => number,
				uint number => number,
				long number => number,
				ulong number => (long)number,
				_ => 0,
			};
			members.Add((field.Name, value));
		}
		return [.. members.OrderBy(member => (ulong)member.Value)];
	}
}
