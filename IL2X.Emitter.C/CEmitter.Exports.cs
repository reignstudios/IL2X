using System.Text;
using IL2X.Core;
using IL2X.Core.Analysis;
using IL2X.Core.TypeSystem;
using Mono.Cecil;

namespace IL2X.Emitter.C;

/// <summary>
/// The methods a library shows its host by name (<see cref="LibraryExport"/>).
///
/// Each is a C function of exactly that name in the file of the entry points, which calls the function the
/// compiler made for a call of the method from native code (InteropStubGenerator), and a declaration in
/// il2x_embed.h. The declaration is written with types of C alone, so a host needs no other file of IL2X:
/// a number is the C type of its size, an enum the type of its numbers, a pointer to a number a pointer to
/// that type, any other pointer <c>void *</c>, and a function pointer a function pointer of C. The function
/// includes the header, so a C compiler holds the two to each other, and it converts every value to the
/// type the compiled method has for it (<c>long long</c> is <c>long</c> to the runtime where that has 64
/// bits, and a pointer to one is no pointer to the other).
/// </summary>
public sealed partial class CEmitter
{
	private IReadOnlyList<LibraryExport> Exports => state.Program.Exports;

	/// <summary>
	/// A dynamic library with exported methods shows its host il2x_thread_detach of the runtime as well: a
	/// thread of the host that has called the program says with it that it ends (il2x_native_thread.h). A
	/// static library needs nothing for that, since its host is linked with the runtime itself.
	/// </summary>
	private bool ShowsThreadDetach => Exports.Count != 0 && target.Output == OutputKind.DynamicLibrary;

	/// <summary>
	/// What makes il2x_thread_detach visible, in front of the file that defines it: on Windows what is marked
	/// is exported, and everywhere else the files are compiled with every name hidden that is not marked.
	/// A mark only counts where the function is defined and before its first other declaration, so this
	/// stands at the head of il2x_native_thread.c, and at the head of the one file of the single file layout.
	/// The file of the runtime itself is the same for every program.
	/// </summary>
	private const string ThreadDetachMarks = "/* a host of the library calls this function too (il2x_embed.h) */\n"
		+ "#if defined(_WIN32)\n__declspec(dllexport) void __cdecl il2x_thread_detach(void);\n"
		+ "#else\n__attribute__((visibility(\"default\"))) void il2x_thread_detach(void);\n#endif\n\n";

	private static readonly string[] conventionMacros = ["IL2X_EMBED_STDCALL", "IL2X_EMBED_FASTCALL", "IL2X_EMBED_THISCALL"];

	/// <summary>
	/// The macros for the calling conventions the declarations name, besides IL2X_EMBED_CALL. Only Windows on
	/// x86 has more than one convention; these are the ones of il2x_platform.h under names of the header.
	/// </summary>
	private static string ExportConventions(IEnumerable<string> declarations)
	{
		var used = conventionMacros.Where(macro => declarations.Any(declaration => declaration.Contains(macro, StringComparison.Ordinal))).ToList();
		if (used.Count == 0) return "";

		var text = new StringBuilder("#if defined(_WIN32) && (defined(_M_IX86) || defined(__i386__))\n");
		foreach (string macro in used) text.Append("#define ").Append(macro).Append(" __").Append(macro["IL2X_EMBED_".Length..].ToLowerInvariant()).Append('\n');
		text.Append("#else\n");
		foreach (string macro in used) text.Append("#define ").Append(macro).Append('\n');
		return text.Append("#endif\n").ToString();
	}

	private static string ConventionMacro(MethodCallingConvention convention) => convention switch
	{
		MethodCallingConvention.C => "IL2X_EMBED_CALL ",
		MethodCallingConvention.StdCall => "IL2X_EMBED_STDCALL ",
		MethodCallingConvention.ThisCall => "IL2X_EMBED_THISCALL ",
		MethodCallingConvention.FastCall => "IL2X_EMBED_FASTCALL ",
		// the convention of the platform's own interfaces, as IL2X_CALL_UNMANAGED of the runtime
		_ => "IL2X_EMBED_STDCALL "
	};

	/// <summary>
	/// The declaration of the function of an exported method, without the semicolon. The header names the
	/// parameters as the method does; the function itself is written with names nothing else in its file has
	/// (<paramref name="ownNames"/>), since it names types of the program next to them.
	/// </summary>
	private string ExportDeclaration(LibraryExport export, bool ownNames = false)
	{
		var method = export.Method.Definition;
		var parameters = new StringBuilder();
		for (int index = 0; index != method.Parameters.Count; ++index)
		{
			if (index != 0) parameters.Append(", ");
			parameters.Append(HostDeclaration(method.Parameters[index].ParameterType, ownNames ? ExportArgumentName(index) : ExportParameterName(method, index)));
		}
		if (method.Parameters.Count == 0) parameters.Append("void");
		return HostDeclaration(method.ReturnType, ConventionMacro(export.Entry.Definition.CallingConvention) + export.Name + "(" + parameters + ")");
	}

	/// <summary>The name of a parameter in the header: its own, unless a C or C++ compiler could not read it.</summary>
	private static string ExportParameterName(MethodDefinition method, int index)
	{
		string name = method.Parameters[index].Name;
		return CTargetDescription.IsCName(name) && !CTargetDescription.IsCKeyword(name) && !name.StartsWith('_')
			&& !name.StartsWith("IL2X", StringComparison.OrdinalIgnoreCase) && name is not ("size_t" or "ptrdiff_t" or "wchar_t")
			? name : "p" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
	}

	private static string ExportArgumentName(int index) => "il2x_argument" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

	/// <summary>
	/// A declaration of C for a value of the type, in types a host has without a file of IL2X:
	/// <paramref name="declarator"/> is what is declared (a name, a function with its parameters, or nothing
	/// for the type alone).
	/// </summary>
	private string HostDeclaration(TypeReference type, string declarator)
	{
		type = LibraryExports.WithoutModifiers(type);
		if (type is FunctionPointerType function)
		{
			string parameters = function.Parameters.Count == 0 ? "void"
				: string.Join(", ", function.Parameters.Select(parameter => HostDeclaration(parameter.ParameterType, "")));
			return HostDeclaration(function.ReturnType, "(" + ConventionMacro(LibraryExports.ConventionOf(function)) + "*" + declarator + ")(" + parameters + ")");
		}
		if (type is PointerType pointer)
		{
			var element = LibraryExports.WithoutModifiers(pointer.ElementType);
			if (element is PointerType or FunctionPointerType || HostType(state.Types.ResolveType(element, GenericContext.Empty)) != null)
			{
				return HostDeclaration(element, "*" + declarator);
			}
			// a pointer to a struct: the host knows what lies there, this file does not
			return "void *" + declarator;
		}

		string name = HostType(state.Types.ResolveType(type, GenericContext.Empty))
			?? throw new InvalidOperationException($"An exported method has a value of the type {type.FullName}, which the compiler was to refuse");
		return declarator.Length == 0 ? name : name + " " + declarator;
	}

	/// <summary>The type of C a number of the managed type is to a host, or null for a type that is no number.</summary>
	private static string? HostType(ResolvedType type) => type.Kind switch
	{
		ResolvedTypeKind.Void => "void",
		ResolvedTypeKind.Boolean => "unsigned char",
		ResolvedTypeKind.Char => "unsigned short",
		ResolvedTypeKind.SByte => "signed char",
		ResolvedTypeKind.Byte => "unsigned char",
		ResolvedTypeKind.Int16 => "short",
		ResolvedTypeKind.UInt16 => "unsigned short",
		ResolvedTypeKind.Int32 => "int",
		ResolvedTypeKind.UInt32 => "unsigned int",
		ResolvedTypeKind.Int64 => "long long",
		ResolvedTypeKind.UInt64 => "unsigned long long",
		ResolvedTypeKind.IntPtr => "ptrdiff_t",
		ResolvedTypeKind.UIntPtr => "size_t",
		ResolvedTypeKind.Single => "float",
		ResolvedTypeKind.Double => "double",
		ResolvedTypeKind.Enum => HostType(type.ElementType!),
		_ => null
	};

	/// <summary>The marks of the exported functions for a dynamic library, in front of the header (see <see cref="GenerateMain"/>).</summary>
	private void AppendExportMarks(StringBuilder code)
	{
		if (Exports.Count == 0) return;
		var declarations = Exports.Select(export => ExportDeclaration(export)).ToList();
		code.Append("#if defined(_WIN32)\n#define IL2X_EMBED_CALL __cdecl\n#define IL2X_EMBED_SHOWN __declspec(dllexport)\n");
		code.Append("#else\n#define IL2X_EMBED_CALL\n#define IL2X_EMBED_SHOWN __attribute__((visibility(\"default\")))\n#endif\n");
		code.Append(ExportConventions(declarations));
		foreach (string declaration in declarations) code.Append("IL2X_EMBED_SHOWN ").Append(declaration).Append(";\n");
	}

	/// <summary>
	/// The functions of the exported methods. Each only hands its arguments to the function native code calls
	/// for the method, which tells the collector that the thread runs code of the program (il2x_callback_enter).
	/// </summary>
	private void AppendExportFunctions(StringBuilder code)
	{
		var names = state.Names;
		foreach (var export in Exports)
		{
			var method = export.Method.Definition;
			var entry = export.Entry;
			code.Append("\n/* ").Append(export.Method.FullName.Replace("*/", "* /")).Append(" */\n");
			code.Append(ExportDeclaration(export, ownNames: true)).Append("\n{\n\t");
			if (entry.ReturnType.Kind != ResolvedTypeKind.Void) code.Append("return (").Append(HostDeclaration(method.ReturnType, "")).Append(')');
			code.Append(names.Method(entry)).Append('(');
			for (int index = 0; index != entry.ParameterTypes.Count; ++index)
			{
				if (index != 0) code.Append(", ");
				code.Append('(').Append(names.CType(entry.ParameterTypes[index])).Append(')').Append(ExportArgumentName(index));
			}
			code.Append(");\n}\n");
		}
	}

	/// <summary>What the header says about the exported functions, as lines of its comment.</summary>
	private const string ExportHeaderComment = " *\n"
		+ " * The functions below IL2X_Shutdown are the methods of the program marked [UnmanagedCallersOnly(EntryPoint = ...)].\n"
		+ " * A host calls them while Main of the program is running: not before IL2X_Main has started the program, and not\n"
		+ " * after Main has returned. Any thread of the host may call them, also several threads at once.\n"
		+ " *\n"
		+ " * il2x_thread_detach is for a thread of the host that has called one of them and is about to end: called on that\n"
		+ " * thread, when no function of the program is running on it, it lets the program let go of what it keeps for the\n"
		+ " * thread. Without the call that stays until the program ends.\n";

	/// <summary>The declarations of the exported functions for the header, with what they need in front.</summary>
	private void AppendExportDeclarations(StringBuilder header, bool functions)
	{
		if (Exports.Count == 0) return;
		var declarations = Exports.Select(export => ExportDeclaration(export)).ToList();
		if (!functions)
		{
			// size_t and ptrdiff_t, and the calling conventions the declarations name
			header.Append("#include <stddef.h>\n\n");
			string conventions = ExportConventions(declarations);
			if (conventions.Length != 0) header.Append(conventions).Append('\n');
			return;
		}
		for (int index = 0; index != Exports.Count; ++index)
		{
			header.Append("/* ").Append(Exports[index].Method.FullName.Replace("*/", "* /")).Append(" */\n");
			header.Append(declarations[index]).Append(";\n\n");
		}
		header.Append("void IL2X_EMBED_CALL il2x_thread_detach(void);\n\n");
	}
}
