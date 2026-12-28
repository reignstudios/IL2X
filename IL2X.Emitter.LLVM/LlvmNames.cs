using System.Text;
using IL2X.Core.Analysis;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// Maps types, methods and static fields to the names of the symbols generated for them.
///
/// The names are identifiers of C, although LLVM takes any text as a name: the runtime and the bridge to it
/// are C and refer to some of them, files are named after types, and a name a debugger or a linker map shows
/// is easier to read that way. Base names never contain two underscores in a row, so names derived from
/// them with a "__suffix" (type descriptions, static fields, ...) cannot collide with any base name.
/// </summary>
internal sealed class LlvmNames
{
	private readonly Dictionary<ResolvedType, string> typeNames = [];
	private readonly Dictionary<ResolvedMethod, string> methodNames = [];
	private readonly Dictionary<ResolvedField, string> fieldNames = [];
	private readonly Dictionary<ResolvedType, HashSet<string>> memberNames = [];
	private readonly HashSet<string> globals = new(StringComparer.OrdinalIgnoreCase); // file names derive from these

	public LlvmNames(CompiledProgram program)
	{
		// fixed symbol names first, so no generated name can take them. In a library the function native code
		// calls for an exported method is the function of the name the host calls (ResolvedMethod.ExportName):
		// it has the types and the calling rules of C already (LlvmCallRules), so nothing stands in between.
		foreach (var method in program.Methods)
		{
			string? exported = method.ExportName ?? method.GetNativeExport(NativeTarget.C);
			if (exported == null) continue;
			globals.Add(exported);
			methodNames.Add(method, exported);
		}

		// assign names in program order so output is the same on every run
		foreach (var type in program.UsedTypes) Type(type);
		foreach (var method in program.Methods) Method(method);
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

	/// <summary>Identifier of the type itself: the name of its module and the base of everything defined for the type.</summary>
	public string Type(ResolvedType type)
	{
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

	/// <summary>The runtime description of the type (il2x_type).</summary>
	public string TypeInfo(ResolvedType type) => Type(type) + "__type";

	public string StaticInitFlag(ResolvedType type) => Type(type) + "__cctor_ran";
	public string StaticInitFunction(ResolvedType type) => Type(type) + "__cctor_run";

	public string Method(ResolvedMethod method)
	{
		if (methodNames.TryGetValue(method, out string? name)) return name;

		string memberName = method.Name switch
		{
			".ctor" => "ctor",
			".cctor" => "cctor",
			_ => Sanitize(method.Name)
		};

		var builder = new StringBuilder(Type(method.DeclaringType)).Append('_').Append(memberName);
		foreach (var argument in method.GenericArguments) builder.Append('_').Append(Type(argument));

		name = MakeGlobal(builder.ToString());
		methodNames.Add(method, name);
		return name;
	}

	/// <summary>
	/// The function tables and delegates call an instance method of a value type through: it takes the boxed
	/// value as an object and calls the method with the address of the value in the box.
	/// </summary>
	public string UnboxThunk(ResolvedMethod method) => Method(method) + "__unbox";

	/// <summary>The function that calls the implementation of a generic virtual method for the type of the receiver.</summary>
	public string GenericVirtualDispatcher(ResolvedMethod method) => Method(method) + "__dispatch";

	/// <summary>The C function of the bridge that calls the native function a [NativeExtern] method stands for.</summary>
	public string BridgeFunction(ResolvedMethod method) => Method(method) + "__bridge";

	/// <summary>Global variable holding a static field.</summary>
	public string StaticField(ResolvedField field)
	{
		if (!fieldNames.TryGetValue(field, out string? name))
		{
			name = MakeMember(field.DeclaringType, "s_" + Sanitize(field.Name));
			fieldNames.Add(field, name);
		}
		return Type(field.DeclaringType) + "__" + name;
	}

	/// <summary>Global variable holding where a thread static field lies in the block of a thread (il2x_thread_static of il2x_runtime.h).</summary>
	public string ThreadStaticOffset(ResolvedField field) => StaticField(field) + "__offset";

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

		return MakeUnique(name, globals);
	}

	private string MakeMember(ResolvedType type, string name)
	{
		if (!memberNames.TryGetValue(type, out var names)) memberNames.Add(type, names = new HashSet<string>(StringComparer.Ordinal));
		return MakeUnique(name, names);
	}

	private static string MakeUnique(string name, HashSet<string> taken)
	{
		string candidate = name;
		for (int number = 2; !taken.Add(candidate); ++number) candidate = name + "_" + number;
		return candidate;
	}
}
