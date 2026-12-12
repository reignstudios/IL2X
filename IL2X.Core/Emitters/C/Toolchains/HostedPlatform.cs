using System.Diagnostics;

namespace IL2X.Core.Emitters.C.Toolchains;

/// <summary>
/// What a hosted (non-desktop) C target can do at run time. The four web / sandbox compilers share this
/// description so skip rules and link flags stay in one place instead of four copies.
/// </summary>
[Flags]
public enum HostedCapabilities
{
	None = 0,
	Stdio = 1 << 0,
	/// <summary>Ordinary file open/read/write in the process working directory (MEMFS or a real FS mount).</summary>
	FileIO = 1 << 1,
	/// <summary>CreateDirectory, enumeration, GetCurrentDirectory and friends.</summary>
	Directories = 1 << 2,
	/// <summary>TCP / UDP sockets of the operating system.</summary>
	Sockets = 1 << 3,
	/// <summary>OS threads and anything that starts them (Thread, ThreadPool, Parallel, …).</summary>
	Threads = 1 << 4,
	/// <summary>Starting other processes.</summary>
	Processes = 1 << 5,
	/// <summary>Loading native shared libraries at run time (LoadLibrary / dlopen of host DLLs).</summary>
	DynamicPInvoke = 1 << 6,
	/// <summary>Named pipes / serial ports / similar host devices.</summary>
	HostDevices = 1 << 7,
	/// <summary>HTTP listener / server sockets bound on the host.</summary>
	HttpServer = 1 << 8,
	/// <summary>OS / environment CSPRNG (Cryptography.RandomNumberGenerator).</summary>
	SecureRandom = 1 << 9
}

/// <summary>
/// Shared facts about the four hosted C compilers (Wasm, Asm.js, PNaCl, NaCl): capabilities, how to find
/// their SDKs, and how the test runner starts a built program. Toolchain build logic lives in
/// <see cref="HostedToolchain"/>.
/// </summary>
public static class HostedPlatform
{
	public static bool IsHosted(CCompiler compiler) => compiler is CCompiler.Wasm or CCompiler.AsmJs or CCompiler.PNaCl or CCompiler.NaCl;

	/// <summary>Capabilities of a hosted compiler when the program is run the way IL2X drives it (Node for Emscripten, sel_ldr for NaCl).</summary>
	public static HostedCapabilities Capabilities(CCompiler compiler) => compiler switch
	{
		// Node + MEMFS: files. Wasm uses -pthread. Asm.js uses IL2X thread emulation (IL2X_THREAD_EMULATION; no pthreads).
		CCompiler.Wasm =>
			HostedCapabilities.Stdio | HostedCapabilities.FileIO | HostedCapabilities.Directories | HostedCapabilities.Threads | HostedCapabilities.SecureRandom,
		CCompiler.AsmJs =>
			HostedCapabilities.Stdio | HostedCapabilities.FileIO | HostedCapabilities.Directories | HostedCapabilities.Threads | HostedCapabilities.SecureRandom,

		// sel_ldr (newlib + matched irt_core): stdio, FileIO, directories, pthreads, IRT CSPRNG.
		// No host sockets, devices, process launch, or dynamic P/Invoke.
		CCompiler.PNaCl or CCompiler.NaCl =>
			HostedCapabilities.Stdio | HostedCapabilities.FileIO | HostedCapabilities.Directories
			| HostedCapabilities.Threads | HostedCapabilities.SecureRandom,

		_ => HostedCapabilities.None
	};

	/// <summary>
	/// Platforms where Boehm GC may be selected (internal allow-list, same idea as the PortableGC
	/// platform→root-mode table). Desktop C compilers only: Windows, macOS, and Linux.
	/// Every hosted target (WASM, asm.js, NaCl, PNaCl) and any new C target is PortableGC-only unless this list grows.
	/// </summary>
	public static bool IsBoehmAllowed(CCompiler compiler) => compiler switch
	{
		CCompiler.Msvc or CCompiler.Clang or CCompiler.Gcc => true,
		_ => false
	};

	/// <summary>User-facing list of platforms where <c>--gc boehm</c> is permitted.</summary>
	public const string BoehmAllowedPlatformsText = "Windows, macOS, and Linux";

	/// <summary>Compile-time error when <c>--gc boehm</c> is used outside <see cref="IsBoehmAllowed"/>.</summary>
	public static string BoehmNotAllowedReason(CCompiler compiler) =>
		"Boehm GC is only supported on " + BoehmAllowedPlatformsText
		+ "; not for " + CompilerLabel(compiler) + ". Use --gc portable or --gc none.";

	/// <summary>
	/// Default GC when a publish/test names no <c>--gc</c>. Always PortableGC (hosted targets are not
	/// on the Boehm allow-list; desktop default is PortableGC).
	/// </summary>
	public static CGarbageCollector DefaultGarbageCollectorFor(IEnumerable<CCompiler> compilers) =>
		CGarbageCollector.Portable;

	/// <summary>
	/// Historical flag for “hosted PortableGC suite is green.” Hosted targets always allow PortableGC now
	/// (Boehm is PC-only); this remains for docs / future suite gating announcements.
	/// </summary>
	public static bool PortableGcValidated => false;

	/// <summary>
	/// Rejects Boehm outside <see cref="IsBoehmAllowed"/>. Hosted targets always accept PortableGC / none.
	/// </summary>
	public static bool CanUseGarbageCollector(CCompiler compiler, CGarbageCollector gc, out string reason)
	{
		reason = "";
		if (gc == CGarbageCollector.Boehm && !IsBoehmAllowed(compiler))
		{
			reason = BoehmNotAllowedReason(compiler);
			return false;
		}
		return true;
	}

	static string CompilerLabel(CCompiler compiler) => compiler switch
	{
		CCompiler.Wasm => "wasm",
		CCompiler.AsmJs => "asm.js",
		CCompiler.PNaCl => "pnacl",
		CCompiler.NaCl => "nacl",
		CCompiler.Msvc => "msvc",
		CCompiler.Clang => "clang",
		CCompiler.Gcc => "gcc",
		_ => compiler.ToString().ToLowerInvariant()
	};

	/// <summary>Whether a test project of this name can run on the hosted compiler; <paramref name="reason"/> explains a skip.</summary>
	public static bool CanRunTest(string testName, CCompiler compiler, out string reason) =>
		CanRunTest(testName, compiler, CGarbageCollector.None, PortableGcRootingMode.Baseline, out reason);

	/// <summary>Like <see cref="CanRunTest(string, CCompiler, out string)"/>, with the GC the suite is using.</summary>
	public static bool CanRunTest(string testName, CCompiler compiler, CGarbageCollector gc, out string reason) =>
		CanRunTest(testName, compiler, gc, PortableGcRootingMode.Baseline, out reason);

	/// <summary>Like <see cref="CanRunTest(string, CCompiler, CGarbageCollector, out string)"/>, with PortableGC rooting mode.</summary>
	public static bool CanRunTest(string testName, CCompiler compiler, CGarbageCollector gc, PortableGcRootingMode portableGcRooting, out string reason)
	{
		reason = "";
		// Precise dead-local / live-slot checks are PortableGC-only (Boehm may still see stack slots; none never frees).
		// Baseline rooting keeps every published slot until frame pop, so the dead-local assertion cannot pass there.
		if (testName == "LiveSlots" && gc != CGarbageCollector.Portable)
		{
			reason = "LiveSlots requires PortableGC precise shadow-stack liveness";
			return false;
		}
		if (testName == "LiveSlots" && gc == CGarbageCollector.Portable && portableGcRooting != PortableGcRootingMode.Optimized)
		{
			reason = "LiveSlots requires shadow-stack Optimized live-slot clearing (skipped for Conservative / Baseline)";
			return false;
		}
		// Hazard 2 (one-past-end as sole root) is conservative-scan only; shadow-stack platforms cannot pass it.
		if (testName == "GcConservativeHazards" && gc == CGarbageCollector.Portable
			&& portableGcRooting == PortableGcRootingMode.Optimized)
		{
			reason = "GcConservativeHazards requires conservative stack scan (skipped on shadow-stack platforms)";
			return false;
		}

		if (!IsHosted(compiler)) return true;

		if (!CanUseGarbageCollector(compiler, gc, out reason)) return false;

		HostedCapabilities have = Capabilities(compiler);
		HostedCapabilities need = RequiredCapabilities(testName);
		HostedCapabilities missing = need & ~have;
		// A missing host feature other than threads (AsyncIO's sockets) is the reason on every hosted target.
		// Asm.js has Threads capability via IL2X_THREAD_EMULATION when Thread.Start is reachable, but the
		// resumable-frame runtime is not finished yet — keep pure OS-thread tests skipped until harness unskip.
		// Tests that also need sockets/etc. (e.g. AsyncIO) fall through to their real missing reason.
		if (compiler == CCompiler.AsmJs && StartsOsThreads(testName)
			&& (missing & ~HostedCapabilities.Threads) == HostedCapabilities.None)
		{
			reason = "asm.js thread emulation not ready yet; suite still skips OS-thread tests";
			return false;
		}
		if (missing == HostedCapabilities.None) return true;

		reason = DescribeMissing(missing);
		return false;
	}

	/// <summary>Maps internal test project names to the host features they need beyond portable C.</summary>
	public static HostedCapabilities RequiredCapabilities(string testName) => testName switch
	{
		// SyncWithoutThreads starts no thread: it checks the runtime built without IL2X_THREADS.
		"Threading" or "UnhandledThreadException" or "WaitHandles" or "Monitors" or "Tasks" or "Async"
			or "GcStackReuse" or "GcThreadAttachStress" or "GcRetainDepth"
			=> HostedCapabilities.Threads,

		// AsyncIO exercises Memory/stream async and also TCP AcceptAsync / TcpListener — needs host sockets.
		"AsyncIO"
			=> HostedCapabilities.Threads | HostedCapabilities.Sockets,

		"Udp" or "WebSockets" or "HttpListener" or "HttpServer" or "MinimalApi"
			=> HostedCapabilities.Sockets | HostedCapabilities.HttpServer,

		"NamedPipes" or "SerialPort"
			=> HostedCapabilities.HostDevices,

		"ProgramLauncher" or "ProgramSingleFile"
			=> HostedCapabilities.Processes,

		"PInvoke" or "NativeInterop"
			=> HostedCapabilities.DynamicPInvoke,

		"FileSystem"
			=> HostedCapabilities.Directories,

		"FileIO" or "BinaryIO" or "Xml" or "Json" or "Text" or "TextEncoding" or "TextFormatting"
			=> HostedCapabilities.FileIO,

		"Cryptography"
			=> HostedCapabilities.SecureRandom,

		_ => HostedCapabilities.None
	};

	/// <summary>Tests that create OS threads (need a GC that can see every thread's stack).</summary>
	public static bool StartsOsThreads(string testName) => testName is
		"Threading" or "UnhandledThreadException" or "WaitHandles" or "Monitors" or "Tasks" or "Async" or "AsyncIO"
			or "GcStackReuse" or "GcThreadAttachStress" or "GcRetainDepth";

	/// <summary>File names to try for hosted ExpectedOutput (before the desktop ExpectedOutput.txt).</summary>
	public static IEnumerable<string> ExpectedOutputSuffixes(CCompiler compiler, bool singleFile = false)
	{
		string specific = compiler switch
		{
			CCompiler.Wasm => "wasm",
			CCompiler.AsmJs => "asmjs",
			CCompiler.PNaCl => "pnacl",
			CCompiler.NaCl => "nacl",
			_ => "hosted"
		};
		if (singleFile) yield return specific + "-single";
		yield return specific;
		yield return "hosted";
		yield return "unix";
	}

	private static string DescribeMissing(HostedCapabilities missing)
	{
		var parts = new List<string>();
		if (missing.HasFlag(HostedCapabilities.Threads)) parts.Add("threads");
		if (missing.HasFlag(HostedCapabilities.Sockets) || missing.HasFlag(HostedCapabilities.HttpServer)) parts.Add("sockets/HTTP");
		if (missing.HasFlag(HostedCapabilities.Processes)) parts.Add("process launch");
		if (missing.HasFlag(HostedCapabilities.DynamicPInvoke)) parts.Add("dynamic P/Invoke");
		if (missing.HasFlag(HostedCapabilities.HostDevices)) parts.Add("host devices (pipes/serial)");
		if (missing.HasFlag(HostedCapabilities.Directories)) parts.Add("full directory APIs");
		if (missing.HasFlag(HostedCapabilities.FileIO)) parts.Add("file I/O");
		if (missing.HasFlag(HostedCapabilities.SecureRandom)) parts.Add("CSPRNG");
		return "unsupported on this target: " + string.Join(", ", parts);
	}

	/// <summary>Directory of an activated Emscripten SDK (EMSDK), or null.</summary>
	public static string? FindEmscriptenRoot()
	{
		foreach (string? candidate in new[]
		{
			Environment.GetEnvironmentVariable("EMSDK"),
			Environment.GetEnvironmentVariable("IL2X_EMSDK")
		})
		{
			if (!string.IsNullOrWhiteSpace(candidate) && Directory.Exists(candidate)) return Path.GetFullPath(candidate);
		}
		return null;
	}

	/// <summary>
	/// Root of the fastcomp Emscripten SDK that builds true asm.js (<c>"use asm"</c>), or null. The upstream
	/// (LLVM wasm backend) SDK of the WASM target cannot: its <c>-sWASM=0</c> output is wasm2js, plain JS.
	/// Looks at IL2X_ASMJS_EMSDK, then EMSDK when it is a fastcomp SDK, then E:\SDK\asm.js\emsdk.
	/// </summary>
	public static string? FindAsmJsEmscriptenRoot()
	{
		foreach (string? candidate in new[]
		{
			Environment.GetEnvironmentVariable("IL2X_ASMJS_EMSDK"),
			Environment.GetEnvironmentVariable("EMSDK"),
			@"E:\SDK\asm.js\emsdk"
		})
		{
			if (string.IsNullOrWhiteSpace(candidate)) continue;
			string root = Path.GetFullPath(candidate);
			if (File.Exists(Path.Combine(root, "fastcomp", "emscripten", "emcc.py"))) return root;
		}
		return null;
	}

	/// <summary>A tool of the SDK directory <paramref name="directory"/> (node.exe, python.exe), searched one level of version directories deep.</summary>
	internal static string? FindSdkTool(string root, string directory, string relative)
	{
		string parent = Path.Combine(root, directory);
		if (!Directory.Exists(parent)) return null;
		foreach (string version in Directory.EnumerateDirectories(parent).OrderByDescending(path => path, StringComparer.OrdinalIgnoreCase))
		{
			string candidate = Path.Combine(version, relative);
			if (File.Exists(candidate)) return candidate;
		}
		return null;
	}

	/// <summary>emcc for <paramref name="compiler"/>: the fastcomp SDK's for asm.js, otherwise on PATH or under EMSDK.</summary>
	public static string? FindEmcc(CCompiler compiler)
	{
		if (compiler == CCompiler.AsmJs)
		{
			string? asmRoot = FindAsmJsEmscriptenRoot();
			if (asmRoot == null) return null;
			string emscripten = Path.Combine(asmRoot, "fastcomp", "emscripten");
			string candidate = Path.Combine(emscripten, OperatingSystem.IsWindows() ? "emcc.bat" : "emcc");
			return File.Exists(candidate) ? candidate : null;
		}
		return FindEmcc();
	}

	/// <summary>emcc on PATH or under EMSDK.</summary>
	public static string? FindEmcc()
	{
		string? onPath = CToolchain.FindExecutableOnPath("emcc");
		if (onPath != null) return onPath;

		string? root = FindEmscriptenRoot();
		if (root == null) return null;
		foreach (string relative in new[]
		{
			Path.Combine("upstream", "emscripten", "emcc.bat"),
			Path.Combine("upstream", "emscripten", "emcc"),
			Path.Combine("upstream", "emscripten", "emcc.exe")
		})
		{
			string candidate = Path.Combine(root, relative);
			if (File.Exists(candidate)) return candidate;
		}
		return null;
	}

	/// <summary>Pepper SDK root (…/pepper_63), from NACL_SDK_ROOT / IL2X_NACL_SDK or null.</summary>
	public static string? FindNaClSdkRoot()
	{
		foreach (string? candidate in new[]
		{
			Environment.GetEnvironmentVariable("NACL_SDK_ROOT"),
			Environment.GetEnvironmentVariable("IL2X_NACL_SDK")
		})
		{
			if (string.IsNullOrWhiteSpace(candidate)) continue;
			string path = Path.GetFullPath(candidate);
			if (Directory.Exists(path)) return path;
		}
		return null;
	}

	public static string? FindPnaclClang()
	{
		string? root = FindNaClSdkRoot();
		if (root == null) return null;
		string win = Path.Combine(root, "toolchain", "win_pnacl", "bin", "pnacl-clang.bat");
		if (File.Exists(win)) return win;
		string unix = Path.Combine(root, "toolchain", OperatingSystem.IsMacOS() ? "mac_pnacl" : "linux_pnacl", "bin", "pnacl-clang");
		return File.Exists(unix) ? unix : null;
	}

	public static string? FindNaClClang()
	{
		string? root = FindNaClSdkRoot();
		if (root == null) return null;
		// Prefer win_pnacl's x86_64-nacl-clang + clang-newlib (static nexes load under sel_ldr).
		// glibc nexes from win_x86_glibc fail under sel_ldr with "wrong starting address".
		foreach (string relative in new[]
		{
			Path.Combine("toolchain", "win_pnacl", "bin", "x86_64-nacl-clang.exe"),
			Path.Combine("toolchain", "win_pnacl", "bin", "x86_64-nacl-clang"),
			Path.Combine("toolchain", "linux_pnacl", "bin", "x86_64-nacl-clang"),
			Path.Combine("toolchain", "win_x86_glibc", "bin", "x86_64-nacl-clang.bat"),
			Path.Combine("toolchain", "win_x86_glibc", "bin", "x86_64-nacl-gcc.bat"),
			Path.Combine("toolchain", "win_x86_glibc", "bin", "x86_64-nacl-gcc.exe"),
			Path.Combine("toolchain", "linux_x86_glibc", "bin", "x86_64-nacl-clang"),
			Path.Combine("toolchain", "linux_x86_glibc", "bin", "x86_64-nacl-gcc")
		})
		{
			string candidate = Path.Combine(root, relative);
			if (File.Exists(candidate)) return candidate;
		}
		return null;
	}

	public static string? FindSelLdr(bool x64 = true)
	{
		string name = x64 ? "sel_ldr_x86_64" : "sel_ldr_x86_32";
		string? fromEnv = Environment.GetEnvironmentVariable("IL2X_NACL_SEL_LDR");
		if (!string.IsNullOrWhiteSpace(fromEnv) && File.Exists(fromEnv) && !(OperatingSystem.IsWindows() && LooksLikeElf(fromEnv)))
			return fromEnv;

		// Prefer a Windows PE (.exe). Pepper 63 tools/ often ships Linux ELF only; pepper_37 still has PE.
		foreach (string root in NaClSdkSearchRoots())
		{
			foreach (string candidate in new[]
			{
				Path.Combine(root, "tools", name + ".exe"),
				Path.Combine(root, "tools", name)
			})
			{
				if (!File.Exists(candidate)) continue;
				if (OperatingSystem.IsWindows() && LooksLikeElf(candidate)) continue;
				return candidate;
			}
		}
		return null;
	}

	/// <summary>IRT image passed to sel_ldr as <c>-B</c> (data file; ELF on disk is fine).</summary>
	public static string? FindNaClIrt(bool x64 = true)
	{
		string name = x64 ? "irt_core_x86_64.nexe" : "irt_core_x86_32.nexe";
		// Prefer the IRT next to the sel_ldr we run. Mixing pepper_63 irt_core with pepper_37 sel_ldr
		// makes nacl-irt-random-0.1 return EINVAL even though the interface queries successfully.
		string? sel = FindSelLdr(x64);
		if (sel != null)
		{
			string? tools = Path.GetDirectoryName(sel);
			if (tools != null)
			{
				string alongside = Path.Combine(tools, name);
				if (File.Exists(alongside)) return alongside;
			}
		}
		foreach (string root in NaClSdkSearchRoots())
		{
			string candidate = Path.Combine(root, "tools", name);
			if (File.Exists(candidate)) return candidate;
		}
		return null;
	}

	/// <summary>pepper_* roots to search: configured SDK, then siblings under E:\SDK\NACL (and IL2X_NACL_HOME).</summary>
	private static IEnumerable<string> NaClSdkSearchRoots()
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		var ordered = new List<string>();
		void Add(string? path)
		{
			if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return;
			string full = Path.GetFullPath(path);
			if (!seen.Add(full)) return;
			ordered.Add(full);
		}

		Add(FindNaClSdkRoot());
		foreach (string? home in new[]
		{
			Environment.GetEnvironmentVariable("IL2X_NACL_HOME"),
			@"E:\SDK\NACL"
		})
		{
			if (string.IsNullOrWhiteSpace(home) || !Directory.Exists(home)) continue;
			foreach (string pepper in Directory.EnumerateDirectories(home, "pepper_*", SearchOption.AllDirectories))
				Add(pepper);
		}
		return ordered;
	}

	private static bool LooksLikeElf(string path)
	{
		try
		{
			using var stream = File.OpenRead(path);
			Span<byte> magic = stackalloc byte[4];
			return stream.Read(magic) == 4 && magic[0] == 0x7F && magic[1] == (byte)'E' && magic[2] == (byte)'L' && magic[3] == (byte)'F';
		}
		catch (IOException)
		{
			return false;
		}
	}

	/// <summary>Node to run the output of <paramref name="compiler"/>: asm.js uses the Node of its fastcomp SDK.</summary>
	public static string? FindNode(CCompiler compiler)
	{
		if (compiler == CCompiler.AsmJs)
		{
			string? root = FindAsmJsEmscriptenRoot();
			if (root == null) return null;
			return FindSdkTool(root, "node", Path.Combine("bin", OperatingSystem.IsWindows() ? "node.exe" : "node"))
				?? FindSdkTool(root, "node", OperatingSystem.IsWindows() ? "node.exe" : Path.Combine("bin", "node"))
				?? CToolchain.FindExecutableOnPath("node");
		}
		return FindNode();
	}

	public static string? FindNode()
	{
		string? fromEmsdk = Environment.GetEnvironmentVariable("EMSDK_NODE");
		if (!string.IsNullOrWhiteSpace(fromEmsdk) && File.Exists(fromEmsdk)) return fromEmsdk;
		return CToolchain.FindExecutableOnPath("node");
	}

	/// <summary>
	/// Python 2.7 for the Pepper <c>pnacl-*.bat</c> drivers (they invoke <c>python</c> from PATH and do not
	/// run on Python 3). Looks at <c>IL2X_PYTHON27</c>, then <c>C:\Python27\python.exe</c>, then a PATH entry
	/// whose <c>python -V</c> reports 2.7. Returns the interpreter path, or null.
	/// </summary>
	public static string? FindPython27()
	{
		string? fromEnv = Environment.GetEnvironmentVariable("IL2X_PYTHON27");
		if (!string.IsNullOrWhiteSpace(fromEnv) && File.Exists(fromEnv)) return fromEnv;

		const string wellKnown = @"C:\Python27\python.exe";
		if (File.Exists(wellKnown)) return wellKnown;

		string? onPath = CToolchain.FindExecutableOnPath("python");
		if (onPath != null && LooksLikePython27(onPath)) return onPath;
		return null;
	}

	private static bool LooksLikePython27(string python)
	{
		try
		{
			var info = new ProcessStartInfo(python)
			{
				Arguments = "-V",
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				UseShellExecute = false,
				CreateNoWindow = true
			};
			using var process = Process.Start(info);
			if (process == null) return false;
			string text = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
			process.WaitForExit(5000);
			return text.Contains("Python 2.7", StringComparison.Ordinal);
		}
		catch (Exception)
		{
			return false;
		}
	}

	/// <summary>
	/// Firefox from the user-supplied SDK tree (asm.js browser host; the WASM suite uses Node only), or null.
	/// Looks under IL2X_FIREFOX, then E:\SDK\FirefoxOS\Firefox\...\core\firefox.exe.
	/// </summary>
	public static string? FindFirefox()
	{
		string? fromEnv = Environment.GetEnvironmentVariable("IL2X_FIREFOX");
		if (!string.IsNullOrWhiteSpace(fromEnv) && File.Exists(fromEnv)) return fromEnv;

		foreach (string root in new[]
		{
			@"E:\SDK\FirefoxOS\Firefox",
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Mozilla Firefox")
		})
		{
			if (!Directory.Exists(root)) continue;
			foreach (string candidate in Directory.EnumerateFiles(root, "firefox.exe", SearchOption.AllDirectories))
			{
				// Prefer the Setup ...\core\firefox.exe tree the user pointed at.
				if (candidate.Contains(Path.DirectorySeparatorChar + "core" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
					|| candidate.EndsWith(Path.Combine("Mozilla Firefox", "firefox.exe"), StringComparison.OrdinalIgnoreCase))
					return candidate;
			}
		}
		return CToolchain.FindExecutableOnPath("firefox");
	}

	/// <summary>How the test runner starts a hosted build. Returns null when the desktop default (run the path itself) is fine.</summary>
	public static ProcessStartInfo? CreateStartInfo(CCompiler compiler, string builtPath, IEnumerable<string> arguments)
	{
		if (!IsHosted(compiler)) return null;

		if (compiler is CCompiler.Wasm or CCompiler.AsmJs)
		{
			string? node = FindNode(compiler)
				?? throw new InvalidOperationException("node was not found to run Emscripten output");
			var start = new ProcessStartInfo(node)
			{
				WorkingDirectory = Path.GetDirectoryName(builtPath)!,
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};
			// V8's optimizing wasm tier aborts with "Fatal process out of memory: Zone" on very large functions
			// (Vectors' Vector512 tests are ~1.7 MB each); the baseline tier runs them.
			if (compiler == CCompiler.Wasm) start.ArgumentList.Add("--liftoff-only");
			start.ArgumentList.Add(builtPath);
			foreach (string argument in arguments) start.ArgumentList.Add(argument);
			return start;
		}

		string? sel = FindSelLdr()
			?? throw new InvalidOperationException("sel_ldr was not found to run NaCl output (need a Windows PE, e.g. pepper_37 tools/sel_ldr_x86_64.exe)");
		string program = builtPath;
		if (program.EndsWith(".pexe", StringComparison.OrdinalIgnoreCase))
		{
			string nexe = Path.ChangeExtension(program, ".nexe");
			if (!File.Exists(nexe)) throw new InvalidOperationException("No .nexe next to " + program + " for sel_ldr");
			program = nexe;
		}
		var nacl = new ProcessStartInfo(sel)
		{
			WorkingDirectory = Path.GetDirectoryName(program)!,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true
		};
		string? irt = FindNaClIrt();
		if (irt != null)
		{
			nacl.ArgumentList.Add("-B");
			nacl.ArgumentList.Add(irt);
		}
		nacl.ArgumentList.Add("-a");
		nacl.ArgumentList.Add(program);
		foreach (string argument in arguments) nacl.ArgumentList.Add(argument);
		return nacl;
	}
}
