using System.Text;
using IL2X.Core.Analysis;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Emitters.C;

/// <summary>
/// Maps types, methods and fields to C identifiers and C types.
///
/// Base names never contain two underscores in a row, so names derived from them with a "__suffix"
/// (type descriptions, boxed forms, static fields, ...) cannot collide with any base name.
/// </summary>
internal sealed class CNames
{
	/// <summary>Room kept for the suffixes of derived names when identifiers are length limited.</summary>
	private const int SuffixReserve = 14;

	private readonly Dictionary<ResolvedType, string> typeNames = [];
	private readonly Dictionary<ResolvedMethod, string> methodNames = [];
	private readonly Dictionary<ResolvedField, string> fieldNames = [];
	private readonly Dictionary<ResolvedType, HashSet<string>> memberNames = [];
	private readonly Dictionary<ResolvedType, CStructLayout?> layouts = [];
	private readonly Dictionary<ResolvedType, bool> containsUnion = [];
	private readonly HashSet<string> globals = new(StringComparer.OrdinalIgnoreCase); // file names derive from these
	private readonly int maxLength;

	public CNames(CompiledProgram program, int maxIdentifierLength)
	{
		maxLength = maxIdentifierLength <= 0 ? int.MaxValue : Math.Max(24, maxIdentifierLength);

		// fixed symbol names first, so no generated name can take them
		foreach (var method in program.Methods)
		{
			string? exported = method.GetNativeExport(NativeTarget.C);
			if (exported == null) continue;
			globals.Add(exported);
			methodNames.Add(method, exported);
		}

		// assign names in program order so output is the same on every run
		foreach (var type in program.UsedTypes) Type(type);
		foreach (var method in program.Methods) Method(method);
	}

	/// <summary>
	/// Types whose full definition the code generated since this was set depends on.
	/// The emitter swaps the set to learn which headers a file has to include.
	/// </summary>
	public HashSet<ResolvedType>? Uses { get; set; }

	// ---- types ----

	/// <summary>Whether values of the type are spelled with a name declared by a generated header.</summary>
	public static bool HasDeclaredName(ResolvedType type)
	{
		return type.Kind switch
		{
			ResolvedTypeKind.Struct or ResolvedTypeKind.Enum => true,
			ResolvedTypeKind.Class => !IsBuiltInClass(type) && !IsStaticClass(type),
			_ => false
		};
	}

	/// <summary>System.Object and System.Array are the runtime structs il2x_object and il2x_array.</summary>
	public static bool IsBuiltInClass(ResolvedType type) => type == type.Context.Object || type == type.Context.Array;

	/// <summary>
	/// A class nothing is an object of: a static class, or the &lt;Module&gt; type of an assembly, which holds
	/// its module initializer and has no base class.
	/// </summary>
	public static bool IsStaticClass(ResolvedType type)
	{
		return type.Kind == ResolvedTypeKind.Class
			&& type.Definition is { IsAbstract: true, IsSealed: true } or { BaseType: null, DeclaringType: null, Name: "<Module>" };
	}

	/// <summary>Identifier of the type itself: the struct name and the base of everything declared for the type.</summary>
	public string Type(ResolvedType type)
	{
		Uses?.Add(type);
		if (typeNames.TryGetValue(type, out string? name)) return name;

		name = type.Kind switch
		{
			ResolvedTypeKind.Array => Type(type.ElementType!) + (type.IsMultiDimArray ? "_Array" + type.ArrayRank + "D" : "_Array"),
			ResolvedTypeKind.Pointer => Type(type.ElementType!) + "_Ptr",
			ResolvedTypeKind.ByRef => Type(type.ElementType!) + "_Ref",
			ResolvedTypeKind.FunctionPointer => "Function_Ptr",
			_ => Sanitize(type.FullName)
		};

		name = MakeGlobal(name);
		typeNames.Add(type, name);
		return name;
	}

	/// <summary>Name of the struct a class embeds as its first member for the given base type.</summary>
	public string StructName(ResolvedType type)
	{
		if (type == type.Context.Object) return "il2x_object";
		if (type == type.Context.Array) return "il2x_array";
		return Type(type);
	}

	/// <summary>The C type of a value of the given type.</summary>
	public string CType(ResolvedType type)
	{
		switch (type.Kind)
		{
			case ResolvedTypeKind.Void: return "void";
			case ResolvedTypeKind.Boolean: return "il2x_bool";
			case ResolvedTypeKind.Char: return "il2x_char";
			case ResolvedTypeKind.SByte: return "il2x_i8";
			case ResolvedTypeKind.Byte: return "il2x_u8";
			case ResolvedTypeKind.Int16: return "il2x_i16";
			case ResolvedTypeKind.UInt16: return "il2x_u16";
			case ResolvedTypeKind.Int32: return "il2x_i32";
			case ResolvedTypeKind.UInt32: return "il2x_u32";
			case ResolvedTypeKind.Int64: return "il2x_i64";
			case ResolvedTypeKind.UInt64: return "il2x_u64";
			case ResolvedTypeKind.IntPtr: return "il2x_native_int";
			case ResolvedTypeKind.UIntPtr: return "il2x_native_uint";
			case ResolvedTypeKind.Single: return "il2x_f32";
			case ResolvedTypeKind.Double: return "il2x_f64";

			case ResolvedTypeKind.Class:
				if (type == type.Context.Array) return "il2x_array*";
				return HasDeclaredName(type) ? Type(type) + "*" : "il2x_object*";

			case ResolvedTypeKind.Interface: return "il2x_object*";
			case ResolvedTypeKind.Array: return "il2x_array*";
			case ResolvedTypeKind.Struct:
			case ResolvedTypeKind.Enum: return Type(type);
			case ResolvedTypeKind.Pointer:
			case ResolvedTypeKind.ByRef: return CType(type.ElementType!) + "*";
			case ResolvedTypeKind.FunctionPointer: return "il2x_fnptr";
			default: throw new ArgumentOutOfRangeException(nameof(type));
		}
	}

	/// <summary>Unsigned C type of the same width as a stack type (Int32, Int64 or IntPtr).</summary>
	public static string UnsignedCType(ResolvedType stackType) => stackType.Kind switch
	{
		ResolvedTypeKind.Int32 => "il2x_u32",
		ResolvedTypeKind.Int64 => "il2x_u64",
		ResolvedTypeKind.IntPtr => "il2x_native_uint",
		_ => throw new ArgumentOutOfRangeException(nameof(stackType), stackType.FullName)
	};

	public string TypeInfo(ResolvedType type) => Type(type) + "__type";
	public string Boxed(ResolvedType type) => Type(type) + "__boxed";
	public string BoxFunction(ResolvedType type) => Type(type) + "__box";
	/// <summary>Functions that convert a vector struct to and from the vector type of the C compiler (il2x_simd.h).</summary>
	public string ToNativeVector(ResolvedType type) => Type(type) + "__to_simd";
	public string FromNativeVector(ResolvedType type) => Type(type) + "__from_simd";

	/// <summary>Global variable holding where a thread static field lies in the block of a thread (il2x_thread_static).</summary>
	public string ThreadStaticOffset(ResolvedField field) => StaticField(field) + "__offset";

	/// <summary>Function that reserves the room of the thread static fields of a type when the program starts.</summary>
	public string ThreadStaticsFunction(ResolvedType type) => Type(type) + "__thread_statics";

	/// <summary>
	/// What generated code reads and writes a static field through: the global variable, or for a thread
	/// static field the place in the block of the running thread.
	/// </summary>
	public string StaticFieldAccess(ResolvedField field)
	{
		if (!field.IsThreadStatic) return StaticField(field);
		return "(*(" + CType(field.FieldType) + "*)il2x_thread_static(" + ThreadStaticOffset(field) + "))";
	}

	public string StaticInitFlag(ResolvedType type) => Type(type) + "__cctor_ran";
	public string StaticInitFunction(ResolvedType type) => Type(type) + "__cctor_run";

	/// <summary>C-ABI wrapper that pushes a resumable frame (native→managed / managed calli).</summary>
	public string ManagedEntryStub(ResolvedMethod method) => Method(method) + "__entry";

	// ---- members ----

	public string Method(ResolvedMethod method)
	{
		if (methodNames.TryGetValue(method, out string? name))
		{
			Uses?.Add(method.DeclaringType);
			return name;
		}

		string memberName = method.Name switch
		{
			".ctor" => "ctor",
			".cctor" => "cctor",
			_ => Sanitize(method.Name)
		};

		var builder = new StringBuilder(Type(method.DeclaringType)).Append('_').Append(memberName);
		var saved = Uses;
		Uses = null; // generic arguments only take part in the name
		foreach (var argument in method.GenericArguments) builder.Append('_').Append(Type(argument));
		Uses = saved;

		name = MakeGlobal(builder.ToString());
		methodNames.Add(method, name);
		return name;
	}

	/// <summary>The method a C function was generated for, by the name of the function; null for every other function.</summary>
	public ResolvedMethod? MethodOfFunction(string function)
	{
		foreach (var (method, name) in methodNames)
		{
			if (name == function) return method;
		}
		return null;
	}

	/// <summary>Thunk that takes a boxed receiver and calls a value type method with the address of the value.</summary>
	public string UnboxThunk(ResolvedMethod method) => Method(method) + "__unbox";

	/// <summary>Function that calls the implementation of a generic virtual method for the type of the receiver.</summary>
	public string GenericVirtualDispatcher(ResolvedMethod method) => Method(method) + "__dispatch";

	/// <summary>Name of the member that holds an instance field, as it is declared.</summary>
	public string FieldMember(ResolvedField field)
	{
		if (!fieldNames.TryGetValue(field, out string? name))
		{
			name = MakeMember(field.DeclaringType, "f_" + Sanitize(field.Name));
			fieldNames.Add(field, name);
		}
		return name;
	}

	/// <summary>
	/// What follows '.' or '->' to reach an instance field. Usually the member itself; fields of structs with
	/// layout information are members of members (see <see cref="CStructLayout"/>).
	/// </summary>
	public string Field(ResolvedField field)
	{
		string member = FieldMember(field);
		var layout = Layout(field.DeclaringType);
		if (layout == null || !layout.UsesUnion) return member;
		if (!layout.IsExplicit) return CStructLayout.Union + "." + CStructLayout.Fields + "." + member;

		foreach (var placed in layout.Members)
		{
			if (placed.Field != field) continue;
			return placed.Wrapper == null ? CStructLayout.Union + "." + member : CStructLayout.Union + "." + placed.Wrapper + "." + member;
		}
		throw new CompilationException($"Field '{field.FullName}' has no place in the layout of its type");
	}

	/// <summary>The C representation of a struct with layout information; null for plain structs and all other types.</summary>
	public CStructLayout? Layout(ResolvedType type)
	{
		if (!layouts.TryGetValue(type, out var layout))
		{
			layout = CStructLayout.Create(type);
			layouts.Add(type, layout);
		}
		return layout;
	}

	/// <summary>
	/// The type is one of the structs the C# compiler declares for constant data: no fields, only a size.
	/// Static fields of such a type are initialized where they are defined; the data of all other fields is
	/// copied into them when the program starts (see CEmitter.GenerateMain).
	/// </summary>
	public bool IsDataBlock(ResolvedType type, int dataLength)
	{
		return Layout(type) is { ExplicitSize: > 0 } layout && layout.ExplicitSize >= dataLength && !type.InstanceFields.Any();
	}

	/// <summary>
	/// A value of the type contains a union, directly or in a nested struct. C only says what '= {0}' does
	/// to the first member of a union, so such values are zeroed with memset instead.
	/// </summary>
	public bool ContainsUnion(ResolvedType type)
	{
		if (type.Kind != ResolvedTypeKind.Struct) return false;
		if (!containsUnion.TryGetValue(type, out bool result))
		{
			containsUnion.Add(type, false); // guards against recursion through invalid metadata
			result = Layout(type) is { UsesUnion: true } || type.InstanceFields.Any(field => ContainsUnion(field.FieldType));
			containsUnion[type] = result;
		}
		return result;
	}

	/// <summary>Global variable holding a static field.</summary>
	public string StaticField(ResolvedField field)
	{
		if (!fieldNames.TryGetValue(field, out string? name))
		{
			name = MakeMember(field.DeclaringType, "s_" + Sanitize(field.Name));
			fieldNames.Add(field, name);
		}

		// The header of the declaring type declares the field with the name of its type alone. Code that passes
		// the value on without a variable of its own (an argument read straight from the field) never names the
		// type, but needs the complete struct: cl compiles a call with an incomplete argument without a word
		// and passes garbage, or crashes.
		if (field.FieldType.Kind == ResolvedTypeKind.Struct) Uses?.Add(field.FieldType);
		return Type(field.DeclaringType) + "__" + name;
	}

	// ---- helpers ----

	/// <summary>Turns any text into identifier characters without leading, trailing or repeated underscores.</summary>
	public static string Sanitize(string text)
	{
		var builder = new StringBuilder(text.Length);
		bool separator = false;
		foreach (char c in text)
		{
			bool valid = c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9');
			if (!valid)
			{
				separator = true;
				continue;
			}
			if (separator && builder.Length != 0) builder.Append('_');
			separator = false;
			builder.Append(c);
		}
		return builder.Length == 0 ? "x" : builder.ToString();
	}

	private string MakeGlobal(string name)
	{
		// Names of the C library and of compilers are all lower case, all upper case or start with an underscore,
		// and the runtime owns the il2x prefix. Anything else cannot collide with them.
		bool hasLower = name.Any(char.IsAsciiLetterLower);
		bool hasUpper = name.Any(char.IsAsciiLetterUpper);
		bool safe = hasLower && hasUpper && !char.IsAsciiDigit(name[0])
			&& !name.StartsWith("il2x", StringComparison.OrdinalIgnoreCase) && name != "L_tmpnam";
		if (!safe) name = "m_" + name;

		return MakeUnique(name, globals, maxLength == int.MaxValue ? maxLength : maxLength - SuffixReserve);
	}

	private string MakeMember(ResolvedType type, string name)
	{
		if (!memberNames.TryGetValue(type, out var names)) memberNames.Add(type, names = new HashSet<string>(StringComparer.Ordinal));
		return MakeUnique(name, names, maxLength);
	}

	internal static string MakeUnique(string name, HashSet<string> taken, int limit)
	{
		if (name.Length > limit) name = name[..limit].TrimEnd('_');

		string candidate = name;
		for (int number = 2; !taken.Add(candidate); ++number)
		{
			string suffix = "_" + number;
			string stem = name.Length + suffix.Length > limit ? name[..(limit - suffix.Length)].TrimEnd('_') : name;
			candidate = stem + suffix;
		}
		return candidate;
	}
}
