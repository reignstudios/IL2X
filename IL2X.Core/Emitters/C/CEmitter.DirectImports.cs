using System.Text;
using System.Text.RegularExpressions;
using IL2X.Core.Interop;
using IL2X.Core.TypeSystem;
using Mono.Cecil;

namespace IL2X.Core.Emitters.C;

/// <summary>
/// The native functions the linker binds (direct P/Invoke, see <see cref="DirectPInvokeSet"/>).
///
/// The stub of such a P/Invoke method calls the function through its address field like every other stub,
/// but nothing looks the function up: the field is defined here as the address of the function, in a file
/// of its own that declares the function. That file is separate in every layout because of what a
/// declaration needs. C wants one, and the only one IL2X can write is made of the types the stub passes,
/// which are rarely the ones a header uses for the same function ('il2x_native_uint strlen(void*)' against
/// 'size_t strlen(const char*)'): next to the header that is an error. Generated code includes headers of
/// the C library, and in the single file layout all of the runtime's system headers, so a declaration there
/// would make whole libraries impossible to bind (the C library, the Windows API). The file written here
/// includes il2x_platform.h alone, which declares no function.
///
/// A function that takes or returns a struct by value needs the definition of the struct, and with it the
/// headers generated code includes. Those functions are declared in a second file, which keeps the first
/// one free of every other header.
///
/// A function several P/Invoke methods import is declared once, with the signature of the first of them;
/// all of them get its address and call it with their own signature.
/// </summary>
public sealed partial class CEmitter
{
	internal const string DirectImportsFile = "il2x_pinvoke_direct.c";
	internal const string DirectImportsWithStructsFile = "il2x_pinvoke_direct_structs.c";

	private sealed class DirectImportFile
	{
		public StringBuilder Prototypes { get; } = new();
		public StringBuilder Definitions { get; } = new();
		public List<ResolvedType> Structs { get; } = [];
		public bool IsEmpty => Definitions.Length == 0;
	}

	private void AddDirectImportFiles(Dictionary<string, string> files)
	{
		if (state.DirectImports.Count == 0) return;

		var names = state.Names;
		names.Uses = null;
		var plain = new DirectImportFile();
		var withStructs = new DirectImportFile();
		var declared = new Dictionary<string, DirectImportFile>(StringComparer.Ordinal);

		foreach (var (field, import) in state.DirectImports.OrderBy(entry => names.StaticField(entry.Field), StringComparer.Ordinal))
		{
			if (!declared.TryGetValue(import.Symbol, out var file))
			{
				var structs = new List<ResolvedType>();
				string prototype = DirectImportPrototype(import, structs);
				file = structs.Count != 0 ? withStructs : plain;
				foreach (var type in structs)
				{
					if (!file.Structs.Contains(type)) file.Structs.Add(type);
				}
				file.Prototypes.Append("/* ").Append(CommentText(import.Method.DeclaringType.FullName + "::" + import.Method.Name + " of " + import.Library)).Append(" */\n")
					.Append(prototype).Append(";\n");
				declared.Add(import.Symbol, file);
			}
			file.Definitions.Append(names.CType(field.FieldType)).Append(' ').Append(names.StaticField(field))
				.Append(" = (").Append(names.CType(field.FieldType)).Append(")&").Append(import.Symbol).Append(";\n");
		}

		const string description = "/*\n"
			+ " * Native functions the linker binds: the P/Invoke methods that were named as direct. What defines the\n"
			+ " * functions has to be linked. Each variable is the address the stub of one P/Invoke method calls.\n"
			+ " * The functions are declared with the types the stubs pass, every pointer as void*.\n";

		// A C compiler knows the functions of the C library without a header and says so when a declaration
		// differs from what it knows. Only the address is taken here, so that says nothing.
		const string warnings = "#if defined(__clang__)\n"
			+ "#pragma clang diagnostic ignored \"-Wincompatible-library-redeclaration\"\n"
			+ "#elif defined(_MSC_VER)\n"
			+ "#pragma warning(disable: 4391)\n"
			+ "#endif\n\n";

		if (!plain.IsEmpty)
		{
			var output = new StringBuilder(Banner);
			output.Append(description)
				.Append(" * No header that declares functions is included, so nothing here can contradict a system header.\n */\n")
				.Append("#include \"").Append(CRuntimeFiles.PlatformHeader).Append("\"\n\n")
				.Append(warnings).Append(plain.Prototypes).Append('\n').Append(plain.Definitions);
			files.Add(DirectImportsFile, output.ToString());
			files.TryAdd(CRuntimeFiles.PlatformHeader, CRuntimeFiles.Read(CRuntimeFiles.PlatformHeader));
		}

		if (!withStructs.IsEmpty)
		{
			var output = new StringBuilder(Banner);
			output.Append(description)
				.Append(" * These take or return structs by value, which need the definitions of the structs.\n */\n")
				.Append("#include \"").Append(CRuntimeFiles.RuntimeHeader).Append("\"\n");

			if (target.SingleFile)
			{
				// there are no headers of types in this layout: the names of all types, then the structs that are needed
				output.Append('\n');
				foreach (var unit in units) output.Append(unit.ForwardDeclaration);
				output.Append('\n');
				var emitted = new HashSet<CUnit>();
				foreach (var type in withStructs.Structs)
				{
					if (unitsByType.TryGetValue(type, out var unit)) AppendStructs(output, unit, emitted);
				}
			}
			else
			{
				AppendIncludes(output, withStructs.Structs.Select(CompleteHeader), new HashSet<string>(StringComparer.Ordinal));
				output.Append('\n');
			}

			output.Append(warnings).Append(withStructs.Prototypes).Append('\n').Append(withStructs.Definitions);
			files.Add(DirectImportsWithStructsFile, output.ToString());
			AddRuntimeHeaders(files, CRuntimeFiles.RuntimeHeader);
		}
	}

	/// <summary>Adds a runtime header and the runtime headers it includes, for the layout that has them inside its one file.</summary>
	private void AddRuntimeHeaders(Dictionary<string, string> files, string header)
	{
		if (!files.TryAdd(header, CRuntimeFiles.Read(header))) return;
		foreach (string included in CRuntimeFiles.RuntimeIncludes(header))
		{
			if (included == CRuntimeFiles.PortableGCHeader && target.GarbageCollector != CGarbageCollector.Portable) continue;
			if (CRuntimeFiles.Exists(included)) AddRuntimeHeaders(files, included);
		}
	}

	private string DirectImportPrototype(DirectImport import, List<ResolvedType> structs)
	{
		var signature = import.Signature;
		string convention = signature.CallingConvention switch
		{
			MethodCallingConvention.C => "IL2X_CDECL ",
			MethodCallingConvention.StdCall => "IL2X_STDCALL ",
			MethodCallingConvention.ThisCall => "IL2X_THISCALL ",
			MethodCallingConvention.FastCall => "IL2X_FASTCALL ",
			_ => "IL2X_CALL_UNMANAGED "
		};

		var builder = new StringBuilder();
		builder.Append(DirectImportType(signature.ReturnType, structs)).Append(' ').Append(convention).Append(import.Symbol).Append('(');
		if (signature.Parameters.Count == 0) builder.Append("void");
		for (int i = 0; i != signature.Parameters.Count; ++i)
		{
			if (i != 0) builder.Append(", ");
			builder.Append(DirectImportType(signature.Parameters[i].ParameterType, structs));
		}
		return builder.Append(')').ToString();
	}

	/// <summary>
	/// The C type of a parameter or the result of a native function, written without the name of any type
	/// of the program where that is possible: all pointers are passed alike.
	/// </summary>
	private string DirectImportType(TypeReference reference, List<ResolvedType> structs)
	{
		var type = state.Types.ResolveType(reference, GenericContext.Empty);
		switch (type.Kind)
		{
			case ResolvedTypeKind.Struct:
				if (!structs.Contains(type)) structs.Add(type);
				return state.Names.CType(type);

			case ResolvedTypeKind.Enum:
				return state.Names.CType(type.ElementType!);

			case ResolvedTypeKind.Class:
			case ResolvedTypeKind.Interface:
			case ResolvedTypeKind.Array:
			case ResolvedTypeKind.Pointer:
			case ResolvedTypeKind.ByRef:
			case ResolvedTypeKind.FunctionPointer:
				return "void*";

			default:
				return state.Names.CType(type);
		}
	}

	private static string CommentText(string text) => text.Replace("*/", "* /").Replace("/*", "/ *").Replace('\n', ' ').Replace('\r', ' ');

	// how the linkers say that nothing defines a function: link.exe, lld and wasm-ld, GNU ld, the JS linker of Emscripten
	private static readonly string[] MissingSymbolPhrases = ["unresolved external symbol", "undefined symbol", "undefined reference", "unresolved symbol"];

	/// <summary>
	/// A linker that does not find a function names the function and an object file, which says nothing to
	/// someone who wrote a P/Invoke method. For every function of a direct P/Invoke method that the output of
	/// a failed build reports as missing: which method it is, and what can be done. The same text for every
	/// compiler, so that it is given once when several of them miss the function.
	/// </summary>
	private IEnumerable<string> DescribeMissingDirectImports(string buildOutput)
	{
		if (state.DirectImports.Count == 0) yield break;

		var lines = buildOutput.Split('\n')
			.Where(line => MissingSymbolPhrases.Any(phrase => line.Contains(phrase, StringComparison.OrdinalIgnoreCase)))
			.ToList();
		if (lines.Count == 0) yield break;

		foreach (var imports in state.DirectImports.Select(entry => entry.Import).GroupBy(import => import.Symbol, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal))
		{
			// the name as a whole, also the way a linker for 32 bits writes it ('_name', '_name@8', '__imp__name')
			var name = new Regex(@"(?<![A-Za-z0-9_$])(?:__imp_)?_?" + Regex.Escape(imports.Key) + @"(?:@\d+)?(?![A-Za-z0-9_$@])");
			if (!lines.Any(name.IsMatch)) continue;

			var methods = imports.Select(import => import.Method).Distinct().OrderBy(method => method.FullName, StringComparer.Ordinal).ToList();
			var first = imports.First(import => import.Method == methods[0]);
			string others = methods.Count == 1 ? "" : $" (and {methods.Count - 1} other{(methods.Count == 2 ? "" : "s")})";
			yield return $"The linker did not find the function '{imports.Key}' for the P/Invoke method '{first.Method.DeclaringType.FullName}.{first.Method.Name}'{others} "
				+ $"of the library '{first.Library}', which is bound when the program is linked (direct P/Invoke). "
				+ "Link what defines the function (--native-library, --lib or --source), "
				+ "or do not name the method with --direct-pinvoke, so that the function is looked up when the program runs.";
		}
	}
}
