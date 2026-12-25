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
/// A program that asks more of its types at run time has more fields behind those, and a line ends with the
/// last field that is not empty, so the table of a program that asks nothing more is as it was:
/// <list type="bullet">
/// <item>9: for an instantiation of a generic type, the number of the generic type and the numbers of the type arguments (-1 for one without a description); for a generic type without type arguments, <c>#</c> and the number of its type parameters.</item>
/// <item>10: the number of the assembly that defined the type (<see cref="JavaReflection"/>).</item>
/// <item>11: the fields the type declares, each as <c>name:type:flags</c> (the flags of il2x_runtime.h); the first of an enum is <c>value__</c>.</item>
/// <item>12: the first row and the number of rows of the methods and constructors of a reflectable type, <c>first:count</c>.</item>
/// <item>13: its properties, each as <c>name:getter:setter</c>, the rows of the two methods (-1 for none).</item>
/// <item>14: its events, each as <c>name:adder:remover</c>.</item>
/// <item>15: the GUID of its GuidAttribute.</item>
/// <item>16: the name of the class of Java that has its static constructor, where the program runs those by a Type.</item>
/// </list>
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
		FlagGeneric = 0x40, FlagPrimitive = 0x80, FlagNullable = 0x100, FlagSealed = 0x400, FlagGenericDefinition = 0x800;

	// What a program that finds types and members at run time is told as well. Described: the compiler counts
	// the type as one with a description, which is what is found by a name, as an instantiation of a generic
	// type or as an array type. The others: the class IL2X/Reflection has code for the type (JavaReflection).
	private const int FlagDescribed = 0x1000, FlagActivator = 0x2000, FlagInitializer = 0x4000, FlagMembers = 0x8000, FlagFieldGetter = 0x10000,
		FlagFieldSetter = 0x20000, FlagAttributes = 0x40000, FlagCreated = 0x80000;

	// the flags of a field, as il2x_runtime.h of the C runtime has them
	private const int FieldPublic = 0x1, FieldPrivate = 0x2, FieldInitOnly = 0x4, FieldStatic = 0x8, FieldLiteral = 0x10;

	/// <summary>The most characters one string constant of the text has: each can need three bytes of the 65535 a constant has.</summary>
	public const int ChunkLength = 20000;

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

	/// <summary>
	/// Gives every type an object can be of its number and, in a program that finds types it does not name,
	/// every type the compiler counts as described.
	/// </summary>
	public static void NumberTypes(JavaEmitState state)
	{
		foreach (var type in state.Program.UsedTypes)
		{
			if (HasObjects(type)) NumberOf(state, type);
		}
		if (!state.FindsTypes) return;
		foreach (var type in state.Program.UsedTypes)
		{
			if (type.RequiresRuntimeType && !type.IsPointerLike) NumberOf(state, type);
		}
	}

	public static ClassWriter Emit(JavaEmitState state)
	{
		// every type an object can be of, and what the described types name
		NumberTypes(state);
		var described = state.DescribedTypes;
		var more = new List<string>();
		for (int i = 0; i < described.Count; ++i)
		{
			var type = described[i];
			if (type.BaseType is { } baseType) NumberOf(state, baseType);
			if (ElementOf(type) is { } element) NumberOf(state, element);
			foreach (var implemented in type.Interfaces) NumberOf(state, implemented);

			// what the line says about generic parts and members can name types that get a number only here
			more.Add(MoreOf(state, type));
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
		for (int index = 0; index != described.Count; ++index)
		{
			var type = described[index];
			var line = new StringBuilder();
			string? javaName = JavaNameOf(state, type);
			if (javaName != null && owners[javaName].Type == type) line.Append(javaName);
			line.Append('\t').Append(type.FullName);
			line.Append('\t').Append(FlagsOf(state, type));
			line.Append('\t').Append(type.BaseType is { } baseType ? state.TypeNumbers[baseType] : -1);
			line.Append('\t').Append(ElementOf(type) is { } element ? state.TypeNumbers[element] : -1);
			line.Append('\t').AppendJoin(',', type.Interfaces.Select(implemented => state.TypeNumbers[implemented]));

			var members = type.Kind == ResolvedTypeKind.Enum ? EnumMembers(type) : [];
			line.Append('\t').AppendJoin(',', members.Select(member => member.Name));
			line.Append('\t').AppendJoin(',', members.Select(member => member.Value));
			line.Append('\t').AppendJoin(',', VariantsOf(type, variant).Select(target => state.TypeNumbers[target]));
			if (more[index].Length != 0) line.Append('\t').Append(more[index]);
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

	/// <summary>
	/// The fields of a line behind the ninth, which only a program that asks for them at run time has
	/// (see the class), with tabs between them and without the empty ones at the end.
	/// </summary>
	private static string MoreOf(JavaEmitState state, ResolvedType type)
	{
		var reflection = state.Reflection;
		string[] fields = new string[8];
		Array.Fill(fields, "");

		// 9: the parts of a generic type
		if (state.DescribesGenerics)
		{
			if (type.GenericDefinition is { } open) fields[0] = "#" + open.GenericParameters.Count;
			else if (type.Definition != null && type.GenericArguments.Count != 0 && !type.IsArray)
			{
				// Every type of the table says what it was made of, also one the compiler does not count as
				// described: the interfaces of a type are in the table whether the program lists them or not.
				var definition = state.Types.GetGenericDefinitionType(type.Definition);
				fields[0] = NumberOf(state, definition) + "," + string.Join(',', type.GenericArguments.Select(argument => argument.IsPointerLike ? -1 : NumberOf(state, argument)));
			}
		}

		// 10: the assembly
		if (state.UsesAssemblies) fields[1] = state.AssemblyIndex(type).ToString();

		// 11: the fields
		bool isEnum = type.Kind == ResolvedTypeKind.Enum;
		if (state.ListsFields && type.Definition != null && type.GenericDefinition == null && (isEnum || type.Fields.Count != 0))
		{
			var rows = new List<string>();

			// the value of an enum is its one instance field; it is no field of the type to the compiler
			if (isEnum) rows.Add("value__:" + JavaReflection.Number(state, type.ElementType) + ":" + FieldPublic);
			foreach (var field in type.Fields)
			{
				// a type without a description (a pointer, what the analysis did not get to) is none
				ResolvedType? fieldType = null;
				try
				{
					fieldType = field.FieldType;
				}
				catch (CompilationException)
				{
				}

				var definition = field.Definition;
				int flags = 0;
				if (definition.IsPublic) flags |= FieldPublic;
				if (definition.IsPrivate) flags |= FieldPrivate;
				if (definition.IsInitOnly) flags |= FieldInitOnly;
				if (definition.IsStatic) flags |= FieldStatic;
				if (definition.IsLiteral) flags |= FieldLiteral;
				rows.Add(JavaReflection.Clean(field.Name) + ":" + JavaReflection.Number(state, fieldType) + ":" + flags);
			}
			fields[2] = string.Join(',', rows);
		}

		// 12 to 14: the methods, properties and events of a reflectable type
		if (reflection != null && reflection.MemberMethodRows.TryGetValue(type, out var methods))
		{
			fields[3] = methods.First + ":" + methods.Count;

			// a name and the rows of two methods of the type; -1 for one that is not described
			string Accessors(string name, Mono.Cecil.MethodDefinition? first, Mono.Cecil.MethodDefinition? second)
			{
				int Row(Mono.Cecil.MethodDefinition? accessor) => accessor != null && reflection.MemberMethodRow.TryGetValue(type.GetMethod(accessor), out int row) ? row : -1;
				return JavaReflection.Clean(name) + ":" + Row(first) + ":" + Row(second);
			}

			if (state.ReflectsProperties && type.Definition is { HasProperties: true } withProperties)
			{
				fields[4] = string.Join(',', withProperties.Properties.Select(property => Accessors(property.Name, property.GetMethod, property.SetMethod)));
			}
			if (state.ReflectsEvents && type.Definition is { HasEvents: true } withEvents)
			{
				fields[5] = string.Join(',', withEvents.Events.Select(declared => Accessors(declared.Name, declared.AddMethod, declared.RemoveMethod)));
			}
		}

		// 15: the GUID
		if (state.ReadsGuids && type.Definition is { HasCustomAttributes: true } attributed)
		{
			foreach (var attribute in attributed.CustomAttributes)
			{
				if (attribute.AttributeType.FullName == "System.Runtime.InteropServices.GuidAttribute" && attribute.ConstructorArguments.Count == 1
					&& attribute.ConstructorArguments[0].Value is string guid)
				{
					fields[6] = JavaReflection.Clean(guid);
				}
			}
		}

		// 16: the class with the static constructor, which the JVM runs when the class is first used: the core
		// library asks for the class by this name
		if (state.RunsStaticConstructors && type.StaticConstructor != null && state.ClassOf(type) != null) fields[7] = state.Names.HomeClass(type).Replace('/', '.');

		int count = fields.Length;
		while (count != 0 && fields[count - 1].Length == 0) --count;
		return string.Join('\t', fields, 0, count);
	}

	private static int FlagsOf(JavaEmitState state, ResolvedType type)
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

		// a generic type without type arguments (typeof(List<>)): what the type is, said by its definition
		if (type.GenericDefinition is { } open)
		{
			flags = FlagGeneric | FlagGenericDefinition;
			if (open.IsInterface) flags |= FlagInterface;
			else if (open.IsValueType) flags |= FlagValueType;
			if (open.IsEnum) flags |= FlagEnum;
			if (open.IsAbstract) flags |= FlagAbstract;
			if (open.IsSealed || open.IsValueType) flags |= FlagSealed;
		}

		if (state.FindsTypes && type.RequiresRuntimeType && !type.IsPointerLike) flags |= FlagDescribed;
		if (state.RunsTypeInitializers && type.TypeInitializerRunner is { IsReachable: true } && type.StaticConstructor != null && state.ClassOf(type) != null) flags |= FlagInitializer;
		if (state.Reflection is { } reflection)
		{
			if (reflection.Activated.Contains(type)) flags |= FlagActivator;
			if (reflection.Created.Contains(type)) flags |= FlagCreated;
			if (reflection.Reflected.Contains(type)) flags |= FlagMembers;
			if (reflection.Read.Contains(type)) flags |= FlagFieldGetter;
			if (reflection.Written.Contains(type)) flags |= FlagFieldSetter;
			if (reflection.Attributed.Contains(type)) flags |= FlagAttributes;
		}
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

		// 'new object()' is an object of the class the jar has for System.Object, not of java.lang.Object
		if (type == state.Types.Object && state.ClassOf(type) != null) return state.Names.HomeClass(type).Replace('/', '.');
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
