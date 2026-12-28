using System.Text;
using IL2X.Core;
using IL2X.Core.Analysis;
using IL2X.Core.TypeSystem;

namespace IL2X.Emitter.C;

/// <summary>
/// The methods a library shows its host by name (<see cref="LibraryExport"/>).
///
/// Each is a C function of exactly that name in the file of the entry points, which calls the function the
/// compiler made for a call of the method from native code (InteropStubGenerator). It has the types and the
/// calling convention of that function, so the C compiler passes every value as the platform passes a value
/// of that type of C, a struct by value included. No file declares the functions for the host: il2x_library.h
/// has the functions every library has, and a host declares an exported method from the signature of the
/// method, with types of its own (DOCS.md has the table).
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
	private const string ThreadDetachMarks = "/* a host of the library calls this function too (il2x_library.h) */\n"
		+ "#if defined(_WIN32)\n__declspec(dllexport) void __cdecl il2x_thread_detach(void);\n"
		+ "#else\n__attribute__((visibility(\"default\"))) void il2x_thread_detach(void);\n#endif\n\n";

	/// <summary>
	/// The functions of the exported methods. Each only hands its arguments to the function native code calls
	/// for the method, which tells the collector that the thread runs code of the program (il2x_callback_enter).
	/// In a dynamic library each is marked as one the library shows: on Windows what is marked is exported, and
	/// everywhere else the files are compiled with every name hidden that is not marked (GnuToolchain).
	/// </summary>
	private void AppendExportFunctions(StringBuilder code)
	{
		if (Exports.Count == 0) return;
		var names = state.Names;
		bool shown = target.Output == OutputKind.DynamicLibrary;
		if (shown)
		{
			code.Append("\n#if defined(_WIN32)\n#define IL2X_EXPORTED __declspec(dllexport)\n");
			code.Append("#else\n#define IL2X_EXPORTED __attribute__((visibility(\"default\")))\n#endif\n");
		}
		foreach (var export in Exports)
		{
			var entry = export.Entry;
			code.Append("\n/* ").Append(export.Method.FullName.Replace("*/", "* /")).Append(" */\n");
			if (shown) code.Append("IL2X_EXPORTED ");
			code.Append(names.CType(entry.ReturnType)).Append(' ').Append(CEmitState.CallingConvention(entry)).Append(export.Name).Append('(');
			for (int index = 0; index != entry.ParameterTypes.Count; ++index)
			{
				if (index != 0) code.Append(", ");
				code.Append(names.CType(entry.ParameterTypes[index])).Append(' ').Append(ExportArgumentName(index));
			}
			if (entry.ParameterTypes.Count == 0) code.Append("void");
			code.Append(")\n{\n\t");
			if (entry.ReturnType.Kind != ResolvedTypeKind.Void) code.Append("return ");
			// with emulated threads (asm.js) a method takes a frame, and native code reaches it through a function with the parameters of C
			code.Append(entry.NeedsManagedEntryStub ? names.ManagedEntryStub(entry) : names.Method(entry)).Append('(');
			for (int index = 0; index != entry.ParameterTypes.Count; ++index)
			{
				if (index != 0) code.Append(", ");
				code.Append(ExportArgumentName(index));
			}
			code.Append(");\n}\n");
		}
	}

	/// <summary>A name nothing else in the file of the entry points has.</summary>
	private static string ExportArgumentName(int index) => "il2x_argument" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

	/// <summary>What the header says in a library with exported methods, as lines of its comment.</summary>
	private const string ExportHeaderComment = " *\n"
		+ " * The methods of the program marked [UnmanagedCallersOnly(EntryPoint = ...)] are functions of the library under\n"
		+ " * those names. This file does not declare them: a host declares each one itself, from the signature of its method.\n"
		+ " * A host calls them while Main of the program is running: not before IL2X_Main has started the program, and not\n"
		+ " * after Main has returned. Any thread of the host may call them, also several threads at once.\n"
		+ " *\n"
		+ " * il2x_thread_detach is for a thread of the host that has called one of them and is about to end: called on that\n"
		+ " * thread, when no function of the program is running on it, it lets the program let go of what it keeps for the\n"
		+ " * thread. Without the call that stays until the program ends.\n";
}
