using System.Text;

namespace IL2X.Core.Emitters.C.Toolchains;

/// <summary>
/// One toolchain for the four hosted C targets (Wasm, Asm.js, PNaCl, NaCl). Compile flags and batching
/// are shared; only the driver binary, link output and how the test runner starts the program differ.
/// </summary>
internal sealed class HostedToolchain : CToolchain
{
	private readonly CCompiler compiler;
	private string? driver;
	private bool located;

	public HostedToolchain(CCompiler compiler)
	{
		if (!HostedPlatform.IsHosted(compiler)) throw new ArgumentOutOfRangeException(nameof(compiler));
		this.compiler = compiler;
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
			CCompiler.Wasm or CCompiler.AsmJs => HostedPlatform.FindEmcc(),
			CCompiler.PNaCl => HostedPlatform.FindPnaclClang(),
			CCompiler.NaCl => HostedPlatform.FindNaClClang(),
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
				CCompiler.Wasm or CCompiler.AsmJs =>
					"'emcc' was not found (activate the Emscripten SDK so emcc is on PATH, or set EMSDK / IL2X_EMSDK)",
				CCompiler.PNaCl =>
					"'pnacl-clang' was not found (set NACL_SDK_ROOT / IL2X_NACL_SDK to a pepper_* SDK)",
				CCompiler.NaCl =>
					"'x86_64-nacl-clang' / 'x86_64-nacl-gcc' was not found (set NACL_SDK_ROOT / IL2X_NACL_SDK)",
				_ => "hosted compiler was not found"
			};
			return false;
		}

		if (compiler is CCompiler.Wasm or CCompiler.AsmJs && HostedPlatform.FindNode() == null)
		{
			problem = "'node' was not found (needed to run Emscripten output; EMSDK_NODE or PATH)";
			return false;
		}

		if (compiler is CCompiler.PNaCl or CCompiler.NaCl && HostedPlatform.FindSelLdr() == null)
		{
			problem = OperatingSystem.IsWindows()
				? "'sel_ldr' for Windows was not found (pepper_63 tools/ is Linux ELF; set IL2X_NACL_SEL_LDR or keep a pepper_* with sel_ldr_x86_64.exe, e.g. pepper_37)"
				: "'sel_ldr' was not found under the NaCl SDK tools/ directory";
			return false;
		}

		if (compiler is CCompiler.PNaCl && OperatingSystem.IsWindows() && HostedPlatform.FindPython27() == null)
		{
			problem = "Python 2.7 was not found (pnacl-*.bat needs it; set IL2X_PYTHON27 or install to C:\\Python27)";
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
		string optimization = request.Configuration == CBuildConfiguration.Release ? "-O2 -DNDEBUG" : "-O0 -g";
		// Portable C flags. NaCl's GCC 4.4 does not know -ffp-contract=off (Clang/emcc do).
		string common = " -fno-strict-aliasing";
		if (compiler is CCompiler.Wasm or CCompiler.AsmJs) common += " -ffp-contract=off";
		// Real pthreads: Wasm (-pthread) and NaCl (-lpthread at link). Asm.js (wasm2js) cannot lower 64-bit atomics.
		if (request.Threads && compiler == CCompiler.Wasm) common += " -pthread";
		string objectExtension = ".o";
		const string compile = "-c";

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
				string arguments = compile + " -w " + optimization + common
					+ Options(thirdParty.IncludeDirectoriesFor(compiler), defines) + " @\"" + responseFile + "\"";
				var (exitCode, text) = Run(tool, arguments, cache, ToolEnvironment());
				return new CBuildResult(exitCode == 0, null, text);
			});
			output.Append(thirdPartyOutput);
			if (directory == null) return new CBuildResult(false, null, output.ToString());
			objects.AddRange(thirdParty.Sources.Select(source => Path.Combine(directory, Path.GetFileNameWithoutExtension(source) + objectExtension)));
		}

		{
			// Hosted targets stay on portable code: no SIMD -march flags.
			// -iquote (not -I): on Windows, generated Signal.h would otherwise shadow <signal.h> when
			// pthread/time include it (case-insensitive FS), breaking pthread types on NaCl.
			string options = compile + " -std=c89 -pedantic -Wall " + optimization + common
				+ QuoteIncludeOptions(request.IncludeDirectories, request.Defines.Concat(PlatformDefines()));
			foreach (string directory in request.ThirdParty.SelectMany(thirdParty => thirdParty.PublicIncludeDirectories))
			{
				options += " -isystem \"" + directory.TrimEnd('\\', '/').Replace('\\', '/') + "\"";
			}

			int batchCount = Math.Clamp(Environment.ProcessorCount, 1, Math.Max(1, request.Sources.Count));
			var batches = Enumerable.Range(0, batchCount)
				.Select(batch => request.Sources.Where((_, index) => index % batchCount == batch).ToList())
				.ToList();
			var results = new (int ExitCode, string Output)[batchCount];

			Parallel.For(0, batchCount, batch =>
			{
				string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, "sources" + batch + ".rsp"), batches[batch]);
				results[batch] = Run(tool, options + " @\"" + responseFile + "\"", request.ObjectDirectory, ToolEnvironment());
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
			// Primary artifact is a Node-runnable .js (suite runner for WASM and asm.js).
			// Boehm is not allow-listed for Emscripten; PortableGC / none use growable memory.
			string jsPath = Path.Combine(request.OutputDirectory, request.Name + ".js");
			// 64 MiB initial: Vectors and similar single-file wasm modules OOMed Node's Zone at 16 MiB
			// even with growth enabled; growth still allowed for larger heaps.
			// 1 MiB stacks (the Windows main-thread default) instead of Emscripten's 64 KiB: deep
			// recursion such as System.Text.Json's cycle check overflowed the main stack.
			string memory = " -sINITIAL_MEMORY=67108864 -sALLOW_MEMORY_GROWTH=1 -sSTACK_SIZE=1048576";
			// Real OS threads: -pthread (SharedArrayBuffer). Link -pthread only for Wasm
			// (same wasm2js 64-bit atomic limit as compile).
			string threads = request.Threads && compiler == CCompiler.Wasm ? " -pthread -sPTHREAD_POOL_SIZE=8 -sDEFAULT_PTHREAD_STACK_SIZE=1048576" : "";
			string commonLink = " -sEXIT_RUNTIME=1" + memory + threads
				+ (compiler == CCompiler.AsmJs ? " -sWASM=0" : "")
				+ string.Concat(request.Libraries.Select(library => " \"" + library + "\""));
			// MEMFS (not NODERAWFS): Node on Windows would otherwise return host "D:\..." paths while the
			// runtime uses Unix separators, which breaks Path.Combine / GetFullPath. Relative FileIO and
			// FileSystem tests run in the virtual FS.
			string debug = request.Configuration != CBuildConfiguration.Release ? " -g" : "";
			// Pack large manifest resources into MEMFS. Runtime opens AppContext.BaseDirectory + relativePath;
			// BaseDirectory under MEMFS is "/il2x/" (see il2x_osinfo.c), so preload under that prefix.
			string preloads = "";
			foreach (var (source, relativePath) in request.DataFiles)
			{
				string dest = "/il2x/" + relativePath.Replace('\\', '/');
				preloads += " --preload-file \"" + source.Replace('\\', '/') + "@" + dest + "\"";
			}
			string link = "@\"" + responseFile + "\" -o \"" + jsPath + "\""
				+ debug
				+ commonLink + preloads + " -sENVIRONMENT=node";

			var (exitCode, text) = Run(tool, link, request.ObjectDirectory, ToolEnvironment());
			output.Append(text);
			if (exitCode != 0) return new CBuildResult(false, null, output.ToString());

			string note = "Node entry: " + jsPath;
			// WASM suite is Node-only. Optional Firefox HTML smoke remains for asm.js (wasm2js) only.
			if (compiler == CCompiler.AsmJs)
			{
				bool emitBrowser = IsTruthy(Environment.GetEnvironmentVariable("IL2X_ASMJS_BROWSER"))
					|| IsTruthy(Environment.GetEnvironmentVariable("IL2X_WASM_BROWSER"))
					|| request.Defines.Any(define => define == "IL2X_EMIT_BROWSER_HTML");
				if (emitBrowser)
				{
					string htmlPath = Path.Combine(request.OutputDirectory, request.Name + ".browser.html");
					string browserLink = "@\"" + responseFile + "\" -o \"" + htmlPath + "\""
						+ debug
						+ commonLink + preloads + " --emrun -sENVIRONMENT=web";
					var (browserExit, browserText) = Run(tool, browserLink, request.ObjectDirectory, ToolEnvironment());
					output.Append(browserText);
					if (browserExit != 0)
					{
						note += ". Firefox browser link failed; Node build is usable";
					}
					else
					{
						note += ". Browser entry (Firefox): " + htmlPath;
						string? smoke = Environment.GetEnvironmentVariable("IL2X_ASMJS_BROWSER_SMOKE")
							?? Environment.GetEnvironmentVariable("IL2X_WASM_BROWSER_SMOKE");
						if (IsTruthy(smoke) || string.Equals(smoke, "firefox", StringComparison.OrdinalIgnoreCase))
						{
							string? captured = HostedBrowserRunner.RunWithFirefox(htmlPath, timeoutSeconds: 60, out string browserLog);
							string capturePath = Path.ChangeExtension(htmlPath, ".out.txt");
							if (captured != null)
							{
								File.WriteAllText(capturePath, captured);
								note += ". Firefox capture: " + capturePath;
							}
							else
							{
								note += ". Firefox capture skipped: " + browserLog.Trim().Replace("\r\n", " ").Replace('\n', ' ');
							}
						}
					}
				}
			}
			return new CBuildResult(true, jsPath, output.ToString()) { Note = note };
		}

		if (compiler == CCompiler.PNaCl)
		{
			string bitcode = Path.Combine(request.ObjectDirectory, request.Name + ".bc");
			string pexe = Path.Combine(request.OutputDirectory, request.Name + ".pexe");
			var (linkExit, linkText) = Run(tool, "@\"" + responseFile + "\" -o \"" + bitcode + "\""
				+ string.Concat(request.Libraries.Select(library => " \"" + library + "\"")) + " -lpthread", request.ObjectDirectory, ToolEnvironment());
			output.Append(linkText);
			if (linkExit != 0) return new CBuildResult(false, null, output.ToString());

			string? finalize = FindSiblingTool(tool, "pnacl-finalize");
			if (finalize == null) return new CBuildResult(false, null, output + "\npnacl-finalize was not found next to pnacl-clang");
			var (finExit, finText) = Run(finalize, "\"" + bitcode + "\" -o \"" + pexe + "\"", request.ObjectDirectory, ToolEnvironment());
			output.Append(finText);
			if (finExit != 0) return new CBuildResult(false, null, output.ToString());

			// Translate to x86-64 .nexe for sel_ldr
			string? translate = FindSiblingTool(tool, "pnacl-translate");
			string nexe = Path.Combine(request.OutputDirectory, request.Name + ".nexe");
			if (translate != null)
			{
				var (trExit, trText) = Run(translate, "-arch x86-64 \"" + pexe + "\" -o \"" + nexe + "\"", request.ObjectDirectory, ToolEnvironment());
				output.Append(trText);
				if (trExit == 0) return new CBuildResult(true, nexe, output.ToString()) { Note = "PNaCl portable: " + pexe + "; sel_ldr runs: " + nexe };
			}
			return new CBuildResult(true, pexe, output.ToString()) { Note = "PNaCl portable executable: " + pexe };
		}

		// NaCl: link to .nexe (-lm; -lnacl for nacl_secure_random / IRT helpers; -lpthread always, since
		// PortableGC takes the stack end from pthread_get_stack_end_np in single-threaded programs too).
		{
			string nexe = Path.Combine(request.OutputDirectory, request.Name + ".nexe");
			string libs = string.Concat(request.Libraries.Select(library => " \"" + library + "\""))
				+ " -lm -lnacl -lpthread";
			var (exitCode, text) = Run(tool, "@\"" + responseFile + "\" -o \"" + nexe + "\"" + libs, request.ObjectDirectory, ToolEnvironment());
			output.Append(text);
			return new CBuildResult(exitCode == 0, exitCode == 0 ? nexe : null, output.ToString());
		}
	}

	private IEnumerable<string> PlatformDefines()
	{
		// Disable host-only surfaces that the CLI runners cannot provide.
		yield return "IL2X_NO_SOCKETS";
		/* wasm / asm.js / NaCl / PNaCl are native to their VM or sandbox — skip the desktop arch check. */
		yield return "IL2X_SKIP_NATIVE_ARCH_CHECK";
		if (compiler is CCompiler.PNaCl or CCompiler.NaCl)
		{
			// -std=c89 sets __STRICT_ANSI__, which would hide ftruncate; FileStream.SetLength needs it.
			yield return "_POSIX_C_SOURCE=200112L";
		}
	}

	private IReadOnlyDictionary<string, string>? ToolEnvironment()
	{
		var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
		{
			env[(string)entry.Key!] = (string)entry.Value!;
		}

		if (compiler is CCompiler.Wasm or CCompiler.AsmJs)
		{
			// emcc.bat needs the EMSDK variables; when EM_CONFIG is already set (emsdk_env), inherit as-is.
			string? root = HostedPlatform.FindEmscriptenRoot();
			if (root == null) return null;
			if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("EM_CONFIG"))) return null;

			env["EMSDK"] = root.Replace('\\', '/');
			string emscripten = Path.Combine(root, "upstream", "emscripten");
			string path = env.GetValueOrDefault("PATH", "");
			env["PATH"] = emscripten + Path.PathSeparator + root + Path.PathSeparator + path;
			string? node = HostedPlatform.FindNode();
			if (node != null) env["EMSDK_NODE"] = node;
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
				string? python27 = HostedPlatform.FindPython27();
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

	private static bool IsTruthy(string? value) =>
		value is "1" or "true" or "TRUE" or "yes" or "YES";

}
