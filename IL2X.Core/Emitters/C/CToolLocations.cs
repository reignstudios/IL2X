namespace IL2X.Core.Emitters.C;

/// <summary>
/// Where tools of the C target are on this machine, as named on the command line. A location that is set is
/// the only one tried for its tool; without it the environment variable of the tool is used, then PATH where
/// the tool is looked up there. The compiler knows no fixed directories of any machine.
/// </summary>
public sealed class CToolLocations
{
	/// <summary>The gcc executable (--gcc; IL2X_GCC).</summary>
	public string? Gcc { get; set; }

	/// <summary>A clang executable to use in place of the one of Visual Studio (--clang; IL2X_CLANG).</summary>
	public string? Clang { get; set; }

	/// <summary>Root of the upstream Emscripten SDK that builds WASM (--emsdk; EMSDK / IL2X_EMSDK).</summary>
	public string? EmscriptenSdk { get; set; }

	/// <summary>The Node binary that runs WASM output (--emsdk-node; EMSDK_NODE).</summary>
	public string? EmscriptenNode { get; set; }

	/// <summary>Root of the fastcomp Emscripten SDK that builds asm.js (--asmjs-emsdk; IL2X_ASMJS_EMSDK).</summary>
	public string? AsmJsEmscriptenSdk { get; set; }

	/// <summary>
	/// The Node binary that runs asm.js output in tests (--asmjs-node; IL2X_ASMJS_NODE). Building asm.js always
	/// uses the Node inside its SDK; without this, tests run on that one too.
	/// </summary>
	public string? AsmJsNode { get; set; }

	/// <summary>Pepper SDK root, a pepper_* directory, of NaCl and PNaCl (--nacl-sdk; NACL_SDK_ROOT / IL2X_NACL_SDK).</summary>
	public string? NaClSdk { get; set; }

	/// <summary>The sel_ldr that runs NaCl and PNaCl output (--nacl-sel-ldr; IL2X_NACL_SEL_LDR).</summary>
	public string? NaClSelLdr { get; set; }

	/// <summary>The Python 2.7 interpreter of the PNaCl drivers (--python27; IL2X_PYTHON27).</summary>
	public string? Python27 { get; set; }

	/// <summary>The Firefox that runs asm.js tests in a browser (--firefox; IL2X_FIREFOX).</summary>
	public string? Firefox { get; set; }

	/// <summary>The Chrome, a build that still has Native Client, that runs NaCl and PNaCl tests in a browser (--chrome; IL2X_CHROME).</summary>
	public string? Chrome { get; set; }
}
