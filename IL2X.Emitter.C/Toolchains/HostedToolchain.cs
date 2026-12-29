using System.Text;
using IL2X.Core.Toolchains;

namespace IL2X.Emitter.C.Toolchains;

/// <summary>
/// One toolchain for the four hosted C targets (Wasm, Asm.js, PNaCl, NaCl). Compile flags and batching
/// are shared; only the driver binary, link output and how the test runner starts the program differ.
/// </summary>
internal sealed class HostedToolchain : CToolchain
{
	/// <summary>The fixed heap of asm.js programs, in bytes (a multiple of 16 MiB).</summary>
	public const int AsmJsMemory = 256 * 1024 * 1024;

	/// <summary>JS library that implements <c>il2x_em_getentropy</c> for fastcomp (no libc getentropy, no EM_ASM under -std=c89).</summary>
	public const string AsmJsRandomJsLibrary =
		"""
		mergeInto(LibraryManager.library, {
		  il2x_em_getentropy: function (buf, len) {
		    try {
		      var view = HEAPU8.subarray(buf, buf + len);
		      if (typeof crypto !== "undefined" && crypto.getRandomValues) {
		        crypto.getRandomValues(view);
		        return 0;
		      }
		      if (typeof require !== "undefined") {
		        view.set(require("crypto").randomBytes(len));
		        return 0;
		      }
		    } catch (e) {}
		    return -1;
		  }
		});
		""";

	private readonly CCompiler compiler;
	private readonly CToolLocations? tools;
	private string? driver;
	private bool located;

	public HostedToolchain(CCompiler compiler, CToolLocations? tools = null)
	{
		if (!HostedPlatform.IsHosted(compiler)) throw new ArgumentOutOfRangeException(nameof(compiler));
		this.compiler = compiler;
		this.tools = tools;
	}

	public override CCompiler Compiler => compiler;

	public override string Name => compiler switch
	{
		CCompiler.Wasm => "wasm",
		CCompiler.AsmJs => "asmjs",
		CCompiler.PNaCl => "pnacl",
		CCompiler.NaCl => "nacl",
		_ => compiler.ToString().ToLowerInvariant()
	};

	private string? LocateDriver()
	{
		if (located) return driver;
		located = true;
		driver = compiler switch
		{
			CCompiler.Wasm or CCompiler.AsmJs => HostedPlatform.FindEmcc(compiler, tools),
			CCompiler.PNaCl => HostedPlatform.FindPnaclClang(tools),
			CCompiler.NaCl => HostedPlatform.FindNaClClang(tools),
			_ => null
		};
		return driver;
	}

	public override bool IsAvailable(out string problem)
	{
		if (LocateDriver() == null)
		{
			problem = compiler switch
			{
				CCompiler.Wasm =>
					"'emcc' was not found (pass --emsdk <dir> with the Emscripten SDK, set EMSDK / IL2X_EMSDK, or activate the SDK so emcc is on PATH)",
				CCompiler.AsmJs =>
					"the fastcomp Emscripten SDK (1.40.1-fastcomp) was not found (pass --asmjs-emsdk <dir> with its emsdk directory or set IL2X_ASMJS_EMSDK)",
				CCompiler.PNaCl =>
					"'pnacl-clang' was not found (pass --nacl-sdk <dir> with a pepper_* SDK or set NACL_SDK_ROOT / IL2X_NACL_SDK)",
				CCompiler.NaCl =>
					"'x86_64-nacl-clang' / 'x86_64-nacl-gcc' was not found (pass --nacl-sdk <dir> with a pepper_* SDK or set NACL_SDK_ROOT / IL2X_NACL_SDK)",
				_ => "hosted compiler was not found"
			};
			return false;
		}

		if (compiler is CCompiler.Wasm or CCompiler.AsmJs && HostedPlatform.FindNode(compiler, tools) == null)
		{
			problem = compiler == CCompiler.Wasm
				? "'node' was not found (needed to run Emscripten output; pass --emsdk-node <file>, set EMSDK_NODE, or put node on PATH)"
				: "'node' was not found (emcc of the fastcomp SDK runs on it; looked in the node directory of the SDK and on PATH)";
			return false;
		}

		if (compiler is CCompiler.PNaCl or CCompiler.NaCl && HostedPlatform.FindSelLdr(tools) == null)
		{
			problem = OperatingSystem.IsWindows()
				? "'sel_ldr' for Windows was not found (pepper_63 tools/ is Linux ELF; pass --nacl-sel-ldr <file> or set IL2X_NACL_SEL_LDR to a sel_ldr_x86_64.exe, e.g. the one of pepper_37)"
				: "'sel_ldr' was not found under the NaCl SDK tools/ directory (pass --nacl-sel-ldr <file> or set IL2X_NACL_SEL_LDR)";
			return false;
		}

		if (compiler is CCompiler.PNaCl && OperatingSystem.IsWindows() && HostedPlatform.FindPython27(tools) == null)
		{
			problem = "Python 2.7 was not found (pnacl-*.bat needs it; pass --python27 <file>, set IL2X_PYTHON27, put it on PATH, or install it to C:\\Python27)";
			return false;
		}

		problem = "";
		return true;
	}

	public override CBuildResult Build(CBuildRequest request)
	{
		if (!IsAvailable(out string problem)) return new CBuildResult(false, null, problem);

		string tool = LocateDriver()!;
		var output = new StringBuilder();
		var objects = new List<string>();
		var (optimization, common) = CompileParts(request);
		string objectExtension = ".o";

		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);

		foreach (var thirdParty in request.ThirdParty)
		{
			var defines = thirdParty.DefinesFor(compiler).ToList();
			// Third-party (desktop Boehm when selected elsewhere): keep emitter static/interior flags.
			string settings = optimization + "|" + Name;
			string? directory = GetThirdPartyObjects(thirdParty, settings, objectExtension, out string thirdPartyOutput, cache =>
			{
				string responseFile = WriteResponseFile(Path.Combine(cache, "sources.rsp"), thirdParty.Sources);
				string arguments = "-c -w " + optimization + common
					+ Options(thirdParty.IncludeDirectoriesFor(compiler), defines) + " @\"" + responseFile + "\"";
				var (exitCode, text) = Run(tool, arguments, cache, ToolEnvironment(cache));
				return new CBuildResult(exitCode == 0, null, text);
			});
			output.Append(thirdPartyOutput);
			if (directory == null) return new CBuildResult(false, null, output.ToString());
			objects.AddRange(thirdParty.Sources.Select(source => Path.Combine(directory, Path.GetFileNameWithoutExtension(source) + objectExtension)));
		}

		{
			string options = GeneratedCodeOptions(request, optimization, common);

			int batchCount = Math.Clamp(Environment.ProcessorCount, 1, Math.Max(1, request.Sources.Count));
			var batches = Enumerable.Range(0, batchCount)
				.Select(batch => request.Sources.Where((_, index) => index % batchCount == batch).ToList())
				.ToList();
			var results = new (int ExitCode, string Output)[batchCount];

			Parallel.For(0, batchCount, batch =>
			{
				string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, "sources" + batch + ".rsp"), batches[batch]);
				results[batch] = Run(tool, options + " @\"" + responseFile + "\"", request.ObjectDirectory, ToolEnvironment(request.ObjectDirectory));
			});

			foreach (var result in results) output.Append(result.Output);
			if (results.Any(result => result.ExitCode != 0)) return new CBuildResult(false, null, output.ToString());
			objects.AddRange(request.Sources.Select(source => Path.Combine(request.ObjectDirectory, Path.GetFileNameWithoutExtension(source) + objectExtension)));
		}

		return Link(request, tool, objects, output);
	}

	private CBuildResult Link(CBuildRequest request, string tool, List<string> objects, StringBuilder output)
	{
		string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"), objects);

		if (compiler is CCompiler.Wasm or CCompiler.AsmJs)
		{
			// Primary artifact is a .js: the suite runs the one of WASM under Node and the one of asm.js in a page of Firefox.
			// Boehm is not allow-listed for Emscripten; PortableGC / none use growable memory.
			string jsPath = Path.Combine(request.OutputDirectory, request.Name + ".js");
			/* Fastcomp has no getentropy; keep -std=c89 and supply the CSPRNG as a JS library. */
			string? libraryPath = null;
			if (compiler == CCompiler.AsmJs)
			{
				libraryPath = Path.Combine(request.ObjectDirectory, AsmJsRandomJsLibraryName);
				File.WriteAllText(libraryPath, AsmJsRandomJsLibrary);
			}
			string link = "@\"" + responseFile + "\" -o \"" + jsPath + "\"" + EmscriptenLinkOptions(request, libraryPath);

			var (exitCode, text) = Run(tool, link, request.ObjectDirectory, ToolEnvironment(request.ObjectDirectory));
			string symbolMap = jsPath + ".symbols";
			if (compiler == CCompiler.AsmJs)
			{
				// emcc says where it wrote the map, which is not a warning of the build
				text = string.Join("\n", text.Split('\n').Where(line => !line.StartsWith("wrote symbol map file to ", StringComparison.Ordinal)));
			}
			output.Append(text);
			if (exitCode != 0)
			{
				File.Delete(symbolMap);
				return new CBuildResult(false, null, output.ToString());
			}

			IReadOnlyList<CLargeFunction> largeFunctions = [];
			if (compiler == CCompiler.AsmJs)
			{
				string script = File.ReadAllText(jsPath);
				string[] symbols = File.Exists(symbolMap) ? File.ReadAllLines(symbolMap) : [];
				File.Delete(symbolMap);
				if (!script.Contains("\"use asm\"", StringComparison.Ordinal) && !script.Contains("'use asm'", StringComparison.Ordinal))
					return new CBuildResult(false, null, output + "\nemcc did not emit asm.js (no \"use asm\" in " + jsPath + ")");
				largeFunctions = AsmJsModule.LargeFunctions(script, symbols);
			}

			string note = compiler == CCompiler.AsmJs
				? "asm.js entry (for a page to load): " + jsPath
				: "Node entry: " + jsPath;
			return new CBuildResult(true, jsPath, output.ToString()) { Note = note, LargeFunctions = largeFunctions };
		}

		if (compiler == CCompiler.PNaCl)
		{
			string bitcode = Path.Combine(request.ObjectDirectory, request.Name + ".bc");
			string pexe = Path.Combine(request.OutputDirectory, request.Name + ".pexe");
			var (linkExit, linkText) = Run(tool, "@\"" + responseFile + "\" -o \"" + bitcode + "\"" + NaClLinkOptions(request), request.ObjectDirectory, ToolEnvironment(request.ObjectDirectory));
			output.Append(linkText);
			if (linkExit != 0) return new CBuildResult(false, null, output.ToString());

			string? finalize = FindSiblingTool(tool, "pnacl-finalize");
			if (finalize == null) return new CBuildResult(false, null, output + "\npnacl-finalize was not found next to pnacl-clang");
			var (finExit, finText) = Run(finalize, "\"" + bitcode + "\" -o \"" + pexe + "\"", request.ObjectDirectory, ToolEnvironment(request.ObjectDirectory));
			output.Append(finText);
			if (finExit != 0) return new CBuildResult(false, null, output.ToString());

			// Translate to x86-64 .nexe for sel_ldr
			string? translate = FindSiblingTool(tool, "pnacl-translate");
			string nexe = Path.Combine(request.OutputDirectory, request.Name + ".nexe");
			if (translate != null)
			{
				var (trExit, trText) = Run(translate, PNaClTranslateOptions + " \"" + pexe + "\" -o \"" + nexe + "\"", request.ObjectDirectory, ToolEnvironment(request.ObjectDirectory));
				output.Append(trText);
				if (trExit == 0) return new CBuildResult(true, nexe, output.ToString()) { Note = "PNaCl portable: " + pexe + "; sel_ldr runs: " + nexe };
			}
			return new CBuildResult(true, pexe, output.ToString()) { Note = "PNaCl portable executable: " + pexe };
		}

		// NaCl: link to .nexe
		{
			string nexe = Path.Combine(request.OutputDirectory, request.Name + ".nexe");
			var (exitCode, text) = Run(tool, "@\"" + responseFile + "\" -o \"" + nexe + "\"" + NaClLinkOptions(request), request.ObjectDirectory, ToolEnvironment(request.ObjectDirectory));
			output.Append(text);
			return new CBuildResult(exitCode == 0, exitCode == 0 ? nexe : null, output.ToString());
		}
	}

	public override IEnumerable<string> DescribedDefines(CBuildRequest request) => PlatformDefines(request);

	public override void Describe(CBuildRequest request, BuildSettingsFile file)
	{
		var (optimization, common) = CompileParts(request);
		string name = compiler switch
		{
			CCompiler.Wasm or CCompiler.AsmJs => "emcc",
			CCompiler.PNaCl => "pnacl-clang",
			_ => "x86_64-nacl-clang"
		};
		string archiver = compiler switch
		{
			CCompiler.Wasm or CCompiler.AsmJs => "emar",
			CCompiler.PNaCl => "pnacl-ar",
			_ => "x86_64-nacl-ar"
		};
		bool emscripten = compiler is CCompiler.Wasm or CCompiler.AsmJs;
		string programFile = request.Name + (emscripten ? ".js" : compiler == CCompiler.PNaCl ? ".bc" : ".nexe");
		string linkOptions = emscripten
			? EmscriptenLinkOptions(request, compiler == CCompiler.AsmJs ? AsmJsRandomJsLibraryName : null)
			: NaClLinkOptions(request);

		file.Section("Build with " + HostedPlatform.CompilerName(compiler));
		file.Line("Compile each C file (several in one command work too; the object files are <file>.o):");
		file.Item(name + " " + BuildSettingsFile.Flags(GeneratedCodeOptions(request, optimization, common)) + " <file>.c");
		foreach (var thirdParty in request.ThirdParty)
		{
			file.Line($"Compile the third party code {thirdParty.Name}, which is not held to the checks of the code above:");
			file.Item(name + " " + BuildSettingsFile.Flags("-c -w " + optimization + common + Options(thirdParty.IncludeDirectoriesFor(compiler), thirdParty.DefinesFor(compiler)))
				+ " " + string.Join(' ', thirdParty.Sources));
		}

		if (request.Output == OutputKind.StaticLibrary)
		{
			file.Line("Collect the object files in the library:");
			file.Item(archiver + " rcs lib" + request.Name + ".a <object files>");
			file.Line("IL2X builds no library for this platform: these two steps are what its tools do with the code, and a host application can as well compile the C files with its own.");
			file.Line("A host application is a program of the platform. Its link is given the library, or the object files, and behind them what the link of a program of IL2X gets:");
			file.Item(BuildSettingsFile.Flags(linkOptions));
			if (emscripten)
			{
				file.Line("-sENVIRONMENT names where the script runs, and the sizes of memory and stack are those IL2X gives a program: a host application sets its own.");
			}
			if (compiler == CCompiler.Wasm && request.Threads)
			{
				file.Line("The code is built with threads, so every C file of the host application is compiled with -pthread too, and its memory is shared: a browser allows that only on a page that is cross-origin isolated.");
			}
			if (compiler == CCompiler.AsmJs)
			{
				file.Line(request.ThreadEmulation
					? "The program starts threads, and asm.js has one: its threads are emulated, and they run inside IL2X_Main and the exported methods, on the thread that calls those."
					: "asm.js has one thread, and the code is built without threads: the host application calls it from that thread.");
			}
			if (compiler != CCompiler.Wasm || !request.Threads)
			{
				file.Line(compiler is CCompiler.NaCl or CCompiler.PNaCl
					? "IL2X_Main returns when Main has returned. A host application that goes on meanwhile calls it on a thread of its own."
					: "IL2X_Main returns when Main has returned, and nothing else of the script runs until then: on the one thread a host application can call IL2X_Shutdown or an exported method only from a function of its own that the program calls.");
			}
			else
			{
				file.Line("IL2X_Main returns when Main has returned. A host application that goes on meanwhile calls it on a thread of its own (a pthread, which is a worker).");
			}
		}
		else
		{
			file.Line(request.ThirdParty.Count != 0 ? "Link all object files to the program:" : "Link the object files to the program:");
			file.Item(name + " <object files> -o " + programFile + " " + BuildSettingsFile.Flags(linkOptions));
		}
		if (compiler == CCompiler.AsmJs)
		{
			file.Line(AsmJsRandomJsLibraryName + " is in this folder: the random numbers of the runtime, as a JavaScript library of emcc.");
		}
		if (compiler == CCompiler.PNaCl)
		{
			// of a library the linked file is the one of the host application
			string linked = request.Output == OutputKind.Executable ? request.Name : "<host application>";
			file.Line((request.Output == OutputKind.Executable ? "The linked file is bitcode." : "The linked file of the host application is bitcode.") + " Make the portable executable of it, and of that the program for sel_ldr:");
			file.Item("pnacl-finalize " + linked + ".bc -o " + linked + ".pexe");
			file.Item("pnacl-translate " + PNaClTranslateOptions + " " + linked + ".pexe -o " + linked + ".nexe");
		}
		if (emscripten && request.DataFiles.Count != 0)
		{
			file.Line(compiler == CCompiler.AsmJs
				? "The files the program reads when it runs are part of the script (--embed-file): the program finds them under /il2x/."
				: "The files the program reads when it runs are packed into <program>.data, which lies next to the script (--preload-file): the program finds them under /il2x/.");
		}

		file.Line("What a build of IL2X takes from the machine it runs on:");
		switch (compiler)
		{
			case CCompiler.Wasm:
				file.Item("emcc is the one of an Emscripten SDK (--emsdk, EMSDK or the PATH), and it writes its temporary files into the object directory (EMCC_TEMP_DIR).");
				break;
			case CCompiler.AsmJs:
				file.Item("emcc is the one of the fastcomp Emscripten SDK (1.40.1-fastcomp; --asmjs-emsdk), which writes asm.js; the Emscripten of today cannot. It writes its temporary files into the object directory (EMCC_TEMP_DIR).");
				break;
			case CCompiler.PNaCl:
				file.Item("pnacl-clang, pnacl-finalize and pnacl-translate are those of a Native Client SDK (pepper_*, --nacl-sdk).");
				break;
			default:
				file.Item("The compiler is x86_64-nacl-clang of a Native Client SDK (pepper_*, --nacl-sdk), or x86_64-nacl-gcc where the SDK has no Clang.");
				break;
		}
	}

	// ---- the options of a build, which Build runs and Describe writes down ----

	/// <summary>The file of the JavaScript library an asm.js program is linked with (<see cref="AsmJsRandomJsLibrary"/>).</summary>
	public const string AsmJsRandomJsLibraryName = "il2x_random_emscripten.js";

	/// <summary>The processor pnacl-translate makes the program for sel_ldr of.</summary>
	private const string PNaClTranslateOptions = "-arch x86-64";

	/// <summary>How far the code is optimized, and what all files are compiled with (a space in front of each option).</summary>
	private (string Optimization, string Common) CompileParts(CBuildRequest request)
	{
		// fastcomp emits "use asm" only from -O1 up, so level 0 of asm.js is compiled and linked with -O1
		// (still without NDEBUG, which belongs to the levels from 1 up).
		string unoptimized = compiler == CCompiler.AsmJs ? "-O1" : "-O0";
		string optimization = (request.OptimizationLevel >= 1 ? "-O" + request.OptimizationLevel + " -DNDEBUG" : unoptimized) + (request.DebugInformation ? " -g" : "");
		// Portable C flags. NaCl's GCC 4.4 does not know -ffp-contract=off (Clang/emcc do).
		string common = " -fno-strict-aliasing";
		if (compiler is CCompiler.Wasm or CCompiler.AsmJs) common += " -ffp-contract=off";
		// Real pthreads: Wasm (-pthread) and NaCl (-lpthread at link). Asm.js (wasm2js) cannot lower 64-bit atomics.
		if (request.Threads && compiler == CCompiler.Wasm) common += " -pthread";
		return (optimization, common);
	}

	/// <summary>What the generated code and the runtime are compiled with.</summary>
	private string GeneratedCodeOptions(CBuildRequest request, string optimization, string common)
	{
		// Hosted targets stay on portable code: no SIMD -march flags.
		// -iquote (not -I): on Windows, generated Signal.h would otherwise shadow <signal.h> when
		// pthread/time include it (case-insensitive FS), breaking pthread types on NaCl.
		string options = "-c -std=c89 -pedantic -Wall " + optimization + common
			+ QuoteIncludeOptions(request.IncludeDirectories, request.Defines.Concat(PlatformDefines(request)));
		foreach (string directory in request.ThirdParty.SelectMany(thirdParty => thirdParty.PublicIncludeDirectories))
		{
			options += " -isystem \"" + directory.TrimEnd('\\', '/').Replace('\\', '/') + "\"";
		}
		return options;
	}

	/// <summary>
	/// What the link of NaCl and PNaCl is given behind the object files and the name of its output: -lm;
	/// -lnacl for nacl_secure_random / IRT helpers; -lpthread always, since PortableGC takes the stack end
	/// from pthread_get_stack_end_np in single-threaded programs too. PNaCl names -lpthread alone.
	/// </summary>
	private string NaClLinkOptions(CBuildRequest request) =>
		string.Concat(request.Libraries.Select(library => " \"" + library + "\"")) + (compiler == CCompiler.PNaCl ? " -lpthread" : " -lm -lnacl -lpthread");

	/// <summary>
	/// What the link of emcc (wasm and asm.js) is given behind the object files and the name of its output.
	/// <paramref name="jsLibrary"/> is the file of <see cref="AsmJsRandomJsLibrary"/> for asm.js.
	/// </summary>
	private string EmscriptenLinkOptions(CBuildRequest request, string? jsLibrary)
	{
		// 64 MiB initial: Vectors and similar single-file wasm modules OOMed Node's Zone at 16 MiB
		// even with growth enabled; growth still allowed for larger heaps.
		// 1 MiB stacks (the Windows main-thread default) instead of Emscripten's 64 KiB: deep
		// recursion such as System.Text.Json's cycle check overflowed the main stack.
		// asm.js: a growable heap turns the output into "almost asm" (no "use asm", not validated), so its
		// heap is fixed (AsmJsMemory); fastcomp names the stack size TOTAL_STACK.
		string memory = compiler == CCompiler.AsmJs
			? " -sINITIAL_MEMORY=" + AsmJsMemory + " -sTOTAL_STACK=1048576"
			: " -sINITIAL_MEMORY=67108864 -sALLOW_MEMORY_GROWTH=1 -sSTACK_SIZE=1048576";
		// Real OS threads: -pthread (SharedArrayBuffer), Wasm only. Asm.js uses IL2X_THREAD_EMULATION (no -pthread).
		string threads = request.Threads && compiler == CCompiler.Wasm ? " -pthread -sPTHREAD_POOL_SIZE=8 -sDEFAULT_PTHREAD_STACK_SIZE=1048576" : "";
		// The asm.js optimizer and "use asm" emission run at link time, so the link gets the -O level too.
		// The asm.js artifact is tested in a page of Firefox (see HostedBrowserRunner); -sENVIRONMENT=web,node
		// lets it start under Node as well, which no test does.
		/* The JavaScript optimizer of fastcomp stays on (no --js-opts 0): it is what merges the local
		 * variables of a function and makes the output a quarter of the size. Without it every value
		 * has a variable of its own, a long method has more than the 50,000 Firefox compiles, and
		 * Firefox then runs the whole program as ordinary JavaScript without saying so (see AsmJsModule).
		 * ALIASING_FUNCTION_POINTERS=0: at -O2 functions of different signatures share table indices;
		 * MethodNative.Find compares function pointers and needs distinct values (otherwise
		 * Delegate.Method can resolve to the wrong described method).
		 * No EMULATED_FUNCTION_POINTERS: with it every call through a function pointer leaves the module
		 * for a JavaScript function and comes back, and fastcomp no longer wraps the C library functions
		 * that are JavaScript's own (abs, sqrtf, ...) where one lands in a function table, which is not
		 * valid asm.js (direct P/Invoke of abs; any call of sqrtf in a method with a try block).
		 * PRECISE_F32=1: every float operation is rounded to a float (Math.fround). Without it fastcomp
		 * computes floats as doubles and only rounds what is stored to memory, so 16777216f + 1f is
		 * 16777217, float comparisons differ from .NET and MathF.Round(2.5f, AwayFromZero) is 2.
		 * --emit-symbol-map: the optimizer shortens the names of the functions; the map is read for the
		 * names of the functions that are too large and then deleted. */
		string asmJs = compiler == CCompiler.AsmJs
			? (request.OptimizationLevel >= 1 ? " -O" + request.OptimizationLevel : " -O1")
				+ " -sWASM=0 -sPRECISE_F32=1 -sALIASING_FUNCTION_POINTERS=0 --emit-symbol-map"
			: "";
		string commonLink = " -sEXIT_RUNTIME=1" + memory + threads + asmJs
			+ string.Concat(request.Libraries.Select(library => " \"" + library + "\""));
		// MEMFS (not NODERAWFS): Node on Windows would otherwise return host "D:\..." paths while the
		// runtime uses Unix separators, which breaks Path.Combine / GetFullPath. Relative FileIO and
		// FileSystem tests run in the virtual FS.
		string debug = request.DebugInformation ? " -g" : "";
		// Pack large manifest resources into MEMFS. Runtime opens AppContext.BaseDirectory + relativePath;
		// BaseDirectory under MEMFS is "/il2x/" (see il2x_osinfo.c), so preload under that prefix.
		/* WASM Node understands --preload-file (.data + FS). Fastcomp's preload loader only runs in a
		 * browser/worker, so asm.js embeds the bytes in the JS (works in Node and in a page). */
		string preloads = "";
		string fileFlag = compiler == CCompiler.AsmJs ? " --embed-file " : " --preload-file ";
		foreach (var (source, relativePath) in request.DataFiles)
		{
			string dest = "/il2x/" + relativePath.Replace('\\', '/');
			preloads += fileFlag + "\"" + source.Replace('\\', '/') + "@" + dest + "\"";
		}
		return debug + commonLink + preloads
			+ (jsLibrary != null ? " --js-library \"" + jsLibrary.Replace('\\', '/') + "\"" : "")
			+ (compiler == CCompiler.AsmJs ? " -sENVIRONMENT=web,node" : " -sENVIRONMENT=node");
	}

	public override CBuildResult BuildStaticLibrary(CStaticLibraryRequest request)
	{
		if (!IsAvailable(out string problem)) return new CBuildResult(false, null, problem);

		string tool = LocateDriver()!;
		string driverName = Path.GetFileNameWithoutExtension(tool);
		string archiverName = compiler switch
		{
			CCompiler.Wasm or CCompiler.AsmJs => "emar",
			CCompiler.PNaCl => "pnacl-ar",
			// x86_64-nacl-clang or x86_64-nacl-gcc: the archiver has the prefix of the driver
			_ => driverName[..(driverName.LastIndexOf('-') + 1)] + "ar"
		};
		string? archiver = FindSiblingTool(tool, archiverName);
		if (archiver == null) return new CBuildResult(false, null, $"{archiverName} was not found next to {Path.GetFileName(tool)}");

		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);
		var output = new StringBuilder();

		string sources = WriteResponseFile(Path.Combine(request.ObjectDirectory, "sources.rsp"), request.Sources);
		var (compileExit, compileText) = Run(tool, "-c -Wall -O2 -DNDEBUG" + Options([], request.Defines) + " @\"" + sources + "\"", request.ObjectDirectory, ToolEnvironment(request.ObjectDirectory));
		output.Append(compileText);
		if (compileExit != 0) return new CBuildResult(false, null, output.ToString());

		string library = Path.Combine(request.OutputDirectory, "lib" + request.Name + ".a");
		var (exitCode, text) = Archive(archiver, library,
			request.Sources.Select(source => Path.Combine(request.ObjectDirectory, Path.GetFileNameWithoutExtension(source) + ".o")), request.ObjectDirectory, ToolEnvironment(request.ObjectDirectory));
		output.Append(text);
		return new CBuildResult(exitCode == 0, exitCode == 0 ? library : null, output.ToString());
	}

	private IEnumerable<string> PlatformDefines(CBuildRequest? request = null)
	{
		// Disable host-only surfaces that the CLI runners cannot provide.
		yield return "IL2X_NO_SOCKETS";
		if (compiler is CCompiler.PNaCl or CCompiler.NaCl)
		{
			// -std=c89 sets __STRICT_ANSI__, which would hide ftruncate; FileStream.SetLength needs it.
			yield return "_POSIX_C_SOURCE=200112L";
		}
		// Asm.js + reachable Thread.Start: logical threads only (no -pthread). Other hosted targets never get this.
		if (compiler == CCompiler.AsmJs && request != null && request.ThreadEmulation)
			yield return CRuntimeFiles.ThreadEmulationDefine;
	}

	/// <summary>
	/// The environment of a tool that runs in <paramref name="directory"/>, the object directory of the build.
	/// emcc writes its temporary files into a directory of that one (<c>EMCC_TEMP_DIR</c>, unless the user set
	/// it) and not into the temporary directory of the user: the parts of the program it writes for its
	/// JavaScript optimizer are scripts without line breaks or names, and in the temporary directory Windows
	/// Defender took some for obfuscated malware and removed them while the optimizer read them, which ended
	/// the build with <c>optimizer.exe ... failed (3221226505)</c> (DelegateMethods, every time; Cryptography,
	/// once in a run of all tests). The same files in the directory of the build were left alone.
	/// </summary>
	private IReadOnlyDictionary<string, string>? ToolEnvironment(string directory)
	{
		var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
		{
			env[(string)entry.Key!] = (string)entry.Value!;
		}

		if (compiler is CCompiler.Wasm or CCompiler.AsmJs && !env.ContainsKey("EMCC_TEMP_DIR"))
		{
			string temporary = Path.Combine(directory, "tmp");
			Directory.CreateDirectory(temporary);
			env["EMCC_TEMP_DIR"] = temporary;
		}

		if (compiler == CCompiler.AsmJs)
		{
			// Always this SDK's own config, Python and Node, whatever another (upstream) SDK set for the process:
			// both Emscripten SDKs can be used by one publish run.
			string? root = HostedPlatform.FindAsmJsEmscriptenRoot(tools);
			if (root == null) return null;
			string? wasmRoot = HostedPlatform.FindEmscriptenRoot(tools);
			foreach (string key in new[] { "EMSDK", "EM_CONFIG", "EM_CACHE", "EMSDK_NODE", "EMSDK_PYTHON", "EMSCRIPTEN", "EM_LLVM_ROOT", "EMCC_WASM_BACKEND" })
				env.Remove(key);
			string emscripten = Path.Combine(root, "fastcomp", "emscripten");
			env["EMSDK"] = root.Replace('\\', '/');
			env["EM_CONFIG"] = Path.Combine(root, ".emscripten");
			env["EM_CACHE"] = Path.Combine(emscripten, "cache");
			var prepend = new List<string> { emscripten, root };
			string? python = HostedPlatform.FindSdkTool(root, "python", OperatingSystem.IsWindows() ? "python.exe" : Path.Combine("bin", "python3"));
			if (python != null)
			{
				env["EMSDK_PYTHON"] = python;
				prepend.Add(Path.GetDirectoryName(python)!);
			}
			string? node = HostedPlatform.FindNode(compiler, tools);
			if (node != null)
			{
				env["EMSDK_NODE"] = node;
				prepend.Add(Path.GetDirectoryName(node)!);
			}
			IEnumerable<string> rest = env.GetValueOrDefault("PATH", "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
			if (wasmRoot != null && !string.Equals(wasmRoot, root, StringComparison.OrdinalIgnoreCase))
				rest = rest.Where(entry => !entry.StartsWith(wasmRoot, StringComparison.OrdinalIgnoreCase));
			env["PATH"] = string.Join(Path.PathSeparator, prepend.Concat(rest));
			return env;
		}

		if (compiler == CCompiler.Wasm)
		{
			// emcc.bat needs the EMSDK variables; when EM_CONFIG is already set (emsdk_env), inherit as-is.
			string? root = HostedPlatform.FindEmscriptenRoot(tools);
			if (root == null) return null;
			if (tools?.EmscriptenSdk != null)
			{
				// the SDK named with --emsdk is used with its own config, whatever SDK the process was activated for
				foreach (string key in new[] { "EM_CONFIG", "EM_CACHE", "EMSDK_PYTHON", "EMSCRIPTEN", "EM_LLVM_ROOT" })
					env.Remove(key);
			}
			else if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EM_CONFIG"))) return env;

			env["EMSDK"] = root.Replace('\\', '/');
			string emscripten = Path.Combine(root, "upstream", "emscripten");
			string path = env.GetValueOrDefault("PATH", "");
			env["PATH"] = emscripten + Path.PathSeparator + root + Path.PathSeparator + path;
			string? node = HostedPlatform.FindNode(tools);
			if (node != null) env["EMSDK_NODE"] = node;
			// The SDK's own Python 3, not whatever python is first on PATH (NaCl's SDK wants Python 2.7 there).
			if (!env.ContainsKey("EMSDK_PYTHON")
				&& HostedPlatform.FindSdkTool(root, "python", OperatingSystem.IsWindows() ? "python.exe" : Path.Combine("bin", "python3")) is string python)
				env["EMSDK_PYTHON"] = python;
			return env;
		}

		if (compiler is CCompiler.PNaCl or CCompiler.NaCl)
		{
			// NaCl win_* toolchains are Cygwin-based; silence MS-DOS path warnings.
			string cygwin = env.GetValueOrDefault("CYGWIN", "");
			if (!cygwin.Contains("nodosfilewarning", StringComparison.OrdinalIgnoreCase))
				env["CYGWIN"] = ("nodosfilewarning " + cygwin).Trim();
			// pnacl-*.bat runs `python` from PATH and only works on 2.7; put it first so Python 3 cannot win.
			if (compiler is CCompiler.PNaCl && OperatingSystem.IsWindows())
			{
				string? python27 = HostedPlatform.FindPython27(tools);
				if (python27 != null)
				{
					string? dir = Path.GetDirectoryName(python27);
					if (!string.IsNullOrEmpty(dir))
						env["PATH"] = dir + Path.PathSeparator + env.GetValueOrDefault("PATH", "");
				}
			}
			return env;
		}

		return null;
	}

	private static string? FindSiblingTool(string driverPath, string toolName)
	{
		string? directory = Path.GetDirectoryName(driverPath);
		if (directory == null) return null;
		foreach (string extension in OperatingSystem.IsWindows() ? new[] { ".bat", ".exe", "" } : new[] { "" })
		{
			string candidate = Path.Combine(directory, toolName + extension);
			if (File.Exists(candidate)) return candidate;
		}
		return null;
	}

	private static string Options(IEnumerable<string> includeDirectories, IEnumerable<string> defines)
	{
		var builder = new StringBuilder();
		foreach (string directory in includeDirectories) builder.Append(" -I\"").Append(directory.TrimEnd('\\', '/').Replace('\\', '/')).Append('"');
		foreach (string define in defines) builder.Append(" -D").Append(define);
		return builder.ToString();
	}

	/// <summary>Like <see cref="Options"/> but uses -iquote so angle-bracket system headers are not shadowed.</summary>
	private static string QuoteIncludeOptions(IEnumerable<string> includeDirectories, IEnumerable<string> defines)
	{
		var builder = new StringBuilder();
		foreach (string directory in includeDirectories) builder.Append(" -iquote\"").Append(directory.TrimEnd('\\', '/').Replace('\\', '/')).Append('"');
		foreach (string define in defines) builder.Append(" -D").Append(define);
		return builder.ToString();
	}
}
