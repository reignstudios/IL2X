using System.Diagnostics;

namespace IL2X.Emitter.C.Toolchains;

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
	SecureRandom = 1 << 9,
	/// <summary>
	/// Program arguments with characters outside ASCII. sel_ldr is a program of Windows that reads its own
	/// arguments in the code page of the system, so they are lost before a Native Client program gets them.
	/// </summary>
	UnicodeArguments = 1 << 10
}

/// <summary>
/// Shared facts about the four hosted C compilers (Wasm, Asm.js, PNaCl, NaCl): capabilities, how to find
/// their SDKs, and how the test runner starts a built program. Toolchain build logic lives in
/// <see cref="HostedToolchain"/>.
/// </summary>
public static class HostedPlatform
{
	public static bool IsHosted(CCompiler compiler) => compiler is CCompiler.Wasm or CCompiler.AsmJs or CCompiler.PNaCl or CCompiler.NaCl;

	/// <summary>
	/// The compiler of a hosted platform (<c>--platform wasm</c>): each has one, which the platform brings
	/// with it. Null for a platform that is a system of a machine, whose compilers are msvc, clang and gcc.
	/// </summary>
	public static CCompiler? CompilerOf(PlatformDescription platform) => platform.System switch
	{
		PlatformSystem.Wasm => CCompiler.Wasm,
		PlatformSystem.AsmJs => CCompiler.AsmJs,
		PlatformSystem.NaCl => CCompiler.NaCl,
		PlatformSystem.PNaCl => CCompiler.PNaCl,
		_ => null
	};

	/// <summary>The platform a hosted compiler builds for.</summary>
	public static PlatformDescription PlatformOf(CCompiler compiler) => compiler switch
	{
		CCompiler.Wasm => PlatformDescription.Wasm,
		CCompiler.AsmJs => PlatformDescription.AsmJs,
		CCompiler.NaCl => PlatformDescription.NaCl,
		CCompiler.PNaCl => PlatformDescription.PNaCl,
		_ => throw new ArgumentOutOfRangeException(nameof(compiler))
	};

	/// <summary>
	/// The name <c>--compiler</c> has for a compiler: msvc, clang and gcc, and for a hosted platform the
	/// program its SDK calls the compiler (emcc, the emcc of the fastcomp SDK, nacl-clang, pnacl-clang).
	/// </summary>
	public static string CompilerName(CCompiler compiler) => compiler switch
	{
		CCompiler.Wasm => "emcc",
		CCompiler.AsmJs => "emcc-fastcomp",
		CCompiler.NaCl => "nacl-clang",
		CCompiler.PNaCl => "pnacl-clang",
		_ => compiler.ToString().ToLowerInvariant()
	};

	/// <summary>Capabilities of a hosted compiler when the program is run the way IL2X drives it (Node for WASM, a page in Firefox for asm.js, sel_ldr for NaCl).</summary>
	public static HostedCapabilities Capabilities(CCompiler compiler) => compiler switch
	{
		// MEMFS: files. Wasm uses -pthread. Asm.js uses IL2X thread emulation (IL2X_THREAD_EMULATION; no pthreads).
		CCompiler.Wasm =>
			HostedCapabilities.Stdio | HostedCapabilities.FileIO | HostedCapabilities.Directories | HostedCapabilities.Threads | HostedCapabilities.SecureRandom
			| HostedCapabilities.UnicodeArguments,
		CCompiler.AsmJs =>
			HostedCapabilities.Stdio | HostedCapabilities.FileIO | HostedCapabilities.Directories | HostedCapabilities.Threads | HostedCapabilities.SecureRandom
			| HostedCapabilities.UnicodeArguments,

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
	/// Historical flag for “hosted PortableGC suite is green.” Hosted targets always allow PortableGC now
	/// (Boehm is PC-only); this remains for docs / future suite gating announcements.
	/// </summary>
	public static bool PortableGcValidated => false;

	/// <summary>
	/// The error for GCC as the compiler of a Windows program. Microsoft's Windows toolchains have no GCC, and
	/// a program built by one behaves differently from an MSVC or Clang build: BoehmGC built by GCC for
	/// Windows can deadlock during a collection, because it has no __try there and calls signal() while every
	/// other thread is suspended.
	/// </summary>
	public const string GccOnWindowsError = "gcc is not supported on Windows. Use --compiler msvc or --compiler clang.";

	/// <summary>
	/// Whether this machine can build with the compiler at all; <paramref name="reason"/> is the error when not.
	/// The desktop compilers build for the OS they run on, so GCC on Windows is GCC for Windows. The hosted
	/// compilers are not affected, whatever their own compiler is based on.
	/// </summary>
	public static bool CanUseCompiler(CCompiler compiler, out string reason)
	{
		reason = compiler == CCompiler.Gcc && OperatingSystem.IsWindows() ? GccOnWindowsError : "";
		return reason.Length == 0;
	}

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
		// One-past-end as sole root is conservative-scan only; shadow-stack platforms cannot pass it.
		if (testName == "GcConservativeHazards" && gc == CGarbageCollector.Portable
			&& portableGcRooting == PortableGcRootingMode.Optimized)
		{
			reason = "GcConservativeHazards requires conservative stack scan (skipped on shadow-stack platforms)";
			return false;
		}
		// The other half of what GcConservativeHazards was (an object that lives only as a parameter). It
		// was skipped with it on these platforms and has not been run there: nothing in it needs the scan.
		if (testName == "GcParameterRoots" && gc == CGarbageCollector.Portable
			&& portableGcRooting == PortableGcRootingMode.Optimized)
		{
			reason = "GcParameterRoots was part of GcConservativeHazards, which is skipped on shadow-stack platforms; not yet run there";
			return false;
		}
		// The program is built with a define of il2x_gc_portable.c and calls what that define adds.
		if ((testName == "GcDirectoryOutOfMemory" || testName == "GcPageTableGrowth" || testName == "GcCells" || testName == "GcThreadPools") && gc != CGarbageCollector.Portable)
		{
			reason = testName + " tests the page directory and the blocks of cells of PortableGC";
			return false;
		}

		if (!IsHosted(compiler)) return true;

		if (!CanUseGarbageCollector(compiler, gc, out reason)) return false;

		HostedCapabilities have = Capabilities(compiler);
		HostedCapabilities need = RequiredCapabilities(testName);
		HostedCapabilities missing = need & ~have;
		// Asm.js covers Threads via IL2X_THREAD_EMULATION + resumable emit (gate alone). AsyncIO still
		// needs sockets — falls through to DescribeMissing.
		if (missing == HostedCapabilities.None) return true;

		reason = DescribeMissing(missing);
		return false;
	}

	/// <summary>
	/// Null, or why the application that hosts a library test cannot do on a hosted platform what the test is
	/// about. The hosts of the shutdown tests ask the program to end from a second thread while Main runs,
	/// and an asm.js program has one thread.
	/// </summary>
	public static string? LibraryHostProblem(string testName, CCompiler compiler)
	{
		if (compiler == CCompiler.AsmJs && testName.StartsWith("LibraryShutdown", StringComparison.Ordinal))
		{
			return "an asm.js program has one thread, so the host has none to call IL2X_Shutdown on while Main of the program runs";
		}
		return null;
	}

	/// <summary>Maps internal test project names to the host features they need beyond portable C.</summary>
	public static HostedCapabilities RequiredCapabilities(string testName) => testName switch
	{
		// SyncWithoutThreads starts no thread: it checks the runtime built without IL2X_THREADS.
		"Threading" or "UnhandledThreadException" or "WaitHandles" or "Monitors" or "Tasks" or "Async"
			or "GcStackReuse" or "GcThreadAttachStress" or "GcRetainDepth" or "GcThreadPools"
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

		// DllImportResolvers: its resolver hands out the C library, loaded by name when the program runs.
		"PInvoke" or "NativeInterop" or "LibraryImport" or "DllImportResolvers"
			=> HostedCapabilities.DynamicPInvoke,

		"FileSystem"
			=> HostedCapabilities.Directories,

		"FileIO" or "BinaryIO" or "Xml" or "Json" or "Text" or "TextEncoding" or "TextFormatting"
			=> HostedCapabilities.FileIO,

		"Cryptography"
			=> HostedCapabilities.SecureRandom,

		"CommandLineUnicode"
			=> HostedCapabilities.UnicodeArguments,

		_ => HostedCapabilities.None
	};

	/// <summary>Tests that create OS threads (need a GC that can see every thread's stack).</summary>
	public static bool StartsOsThreads(string testName) => testName is
		"Threading" or "UnhandledThreadException" or "WaitHandles" or "Monitors" or "Tasks" or "Async" or "AsyncIO"
			or "GcStackReuse" or "GcThreadAttachStress" or "GcRetainDepth" or "GcThreadPools";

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
		if (missing.HasFlag(HostedCapabilities.UnicodeArguments)) parts.Add("program arguments outside ASCII (sel_ldr)");
		return "unsupported on this target: " + string.Join(", ", parts);
	}

	/// <summary>Directory of the upstream Emscripten SDK: --emsdk, then an activated one (EMSDK / IL2X_EMSDK), or null.</summary>
	public static string? FindEmscriptenRoot(CToolLocations? tools = null)
	{
		if (tools?.EmscriptenSdk is string given) return Directory.Exists(given) ? Path.GetFullPath(given) : null;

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
	/// Looks at --asmjs-emsdk, otherwise at IL2X_ASMJS_EMSDK, then EMSDK when it is a fastcomp SDK.
	/// </summary>
	public static string? FindAsmJsEmscriptenRoot(CToolLocations? tools = null)
	{
		string?[] candidates = tools?.AsmJsEmscriptenSdk is string given
			? [given]
			: [Environment.GetEnvironmentVariable("IL2X_ASMJS_EMSDK"), Environment.GetEnvironmentVariable("EMSDK")];
		foreach (string? candidate in candidates)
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

	/// <summary>emcc for <paramref name="compiler"/>: the fastcomp SDK's for asm.js, otherwise the upstream SDK's or the one on PATH.</summary>
	public static string? FindEmcc(CCompiler compiler, CToolLocations? tools = null)
	{
		if (compiler == CCompiler.AsmJs)
		{
			string? asmRoot = FindAsmJsEmscriptenRoot(tools);
			if (asmRoot == null) return null;
			string emscripten = Path.Combine(asmRoot, "fastcomp", "emscripten");
			string candidate = Path.Combine(emscripten, OperatingSystem.IsWindows() ? "emcc.bat" : "emcc");
			return File.Exists(candidate) ? candidate : null;
		}
		return FindEmcc(tools);
	}

	/// <summary>emcc of the upstream SDK (--emsdk, then EMSDK / IL2X_EMSDK), then on PATH. An SDK named with --emsdk is the only place tried.</summary>
	public static string? FindEmcc(CToolLocations? tools = null)
	{
		string? root = FindEmscriptenRoot(tools);
		if (root != null)
		{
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
		}
		return tools?.EmscriptenSdk == null ? CToolchain.FindExecutableOnPath("emcc") : null;
	}

	/// <summary>Pepper SDK root (…/pepper_63): --nacl-sdk, then NACL_SDK_ROOT / IL2X_NACL_SDK, or null.</summary>
	public static string? FindNaClSdkRoot(CToolLocations? tools = null)
	{
		if (tools?.NaClSdk is string given) return Directory.Exists(given) ? Path.GetFullPath(given) : null;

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

	public static string? FindPnaclClang(CToolLocations? tools = null)
	{
		string? root = FindNaClSdkRoot(tools);
		if (root == null) return null;
		string win = Path.Combine(root, "toolchain", "win_pnacl", "bin", "pnacl-clang.bat");
		if (File.Exists(win)) return win;
		string unix = Path.Combine(root, "toolchain", OperatingSystem.IsMacOS() ? "mac_pnacl" : "linux_pnacl", "bin", "pnacl-clang");
		return File.Exists(unix) ? unix : null;
	}

	public static string? FindNaClClang(CToolLocations? tools = null)
	{
		string? root = FindNaClSdkRoot(tools);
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

	/// <summary>sel_ldr: --nacl-sel-ldr, otherwise IL2X_NACL_SEL_LDR, then tools/ of the SDK root and of the pepper_* trees under IL2X_NACL_HOME.</summary>
	public static string? FindSelLdr(CToolLocations? tools = null, bool x64 = true)
	{
		string name = x64 ? "sel_ldr_x86_64" : "sel_ldr_x86_32";
		if (tools?.NaClSelLdr is string given)
			return File.Exists(given) && !(OperatingSystem.IsWindows() && LooksLikeElf(given)) ? Path.GetFullPath(given) : null;

		string? fromEnv = Environment.GetEnvironmentVariable("IL2X_NACL_SEL_LDR");
		if (!string.IsNullOrWhiteSpace(fromEnv) && File.Exists(fromEnv) && !(OperatingSystem.IsWindows() && LooksLikeElf(fromEnv)))
			return fromEnv;

		// Prefer a Windows PE (.exe). Pepper 63 tools/ often ships Linux ELF only; pepper_37 still has PE.
		foreach (string root in NaClSdkSearchRoots(tools))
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
	public static string? FindNaClIrt(CToolLocations? tools = null, bool x64 = true)
	{
		string name = x64 ? "irt_core_x86_64.nexe" : "irt_core_x86_32.nexe";
		// Prefer the IRT next to the sel_ldr we run. Mixing pepper_63 irt_core with pepper_37 sel_ldr
		// makes nacl-irt-random-0.1 return EINVAL even though the interface queries successfully.
		string? sel = FindSelLdr(tools, x64);
		if (sel != null)
		{
			string? directory = Path.GetDirectoryName(sel);
			if (directory != null)
			{
				string alongside = Path.Combine(directory, name);
				if (File.Exists(alongside)) return alongside;
			}
		}
		foreach (string root in NaClSdkSearchRoots(tools))
		{
			string candidate = Path.Combine(root, "tools", name);
			if (File.Exists(candidate)) return candidate;
		}
		return null;
	}

	/// <summary>pepper_* roots to search: the configured SDK, then the pepper_* trees under IL2X_NACL_HOME.</summary>
	private static IEnumerable<string> NaClSdkSearchRoots(CToolLocations? tools)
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

		Add(FindNaClSdkRoot(tools));
		string? home = Environment.GetEnvironmentVariable("IL2X_NACL_HOME");
		if (!string.IsNullOrWhiteSpace(home) && Directory.Exists(home))
		{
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

	/// <summary>
	/// Node the build of <paramref name="compiler"/> needs: asm.js is built with the Node of its fastcomp SDK and no
	/// other, since emcc of that SDK runs on it. No Node runs an asm.js program: those run in Firefox
	/// (<see cref="HostedBrowserRunner"/>). For WASM it is the Node that runs the program as well.
	/// </summary>
	public static string? FindNode(CCompiler compiler, CToolLocations? tools = null)
	{
		if (compiler == CCompiler.AsmJs)
		{
			string? root = FindAsmJsEmscriptenRoot(tools);
			if (root == null) return null;
			return FindSdkTool(root, "node", Path.Combine("bin", OperatingSystem.IsWindows() ? "node.exe" : "node"))
				?? FindSdkTool(root, "node", OperatingSystem.IsWindows() ? "node.exe" : Path.Combine("bin", "node"))
				?? CToolchain.FindExecutableOnPath("node");
		}
		return FindNode(tools);
	}

	/// <summary>Node for WASM output: --emsdk-node, otherwise EMSDK_NODE, then node on PATH.</summary>
	public static string? FindNode(CToolLocations? tools = null)
	{
		if (tools?.EmscriptenNode is string given) return File.Exists(given) ? Path.GetFullPath(given) : null;

		string? fromEmsdk = Environment.GetEnvironmentVariable("EMSDK_NODE");
		if (!string.IsNullOrWhiteSpace(fromEmsdk) && File.Exists(fromEmsdk)) return fromEmsdk;
		return CToolchain.FindExecutableOnPath("node");
	}

	/// <summary>
	/// Python 2.7 for the Pepper <c>pnacl-*.bat</c> drivers (they invoke <c>python</c> from PATH and do not
	/// run on Python 3). Looks at --python27, otherwise at <c>IL2X_PYTHON27</c>, then at a PATH entry
	/// whose <c>python -V</c> reports 2.7, and last at the default install location of Python 2.7 on
	/// Windows, <c>C:\Python27\python.exe</c>. Returns the interpreter path, or null.
	/// </summary>
	public static string? FindPython27(CToolLocations? tools = null)
	{
		if (tools?.Python27 is string given) return File.Exists(given) ? Path.GetFullPath(given) : null;

		string? fromEnv = Environment.GetEnvironmentVariable("IL2X_PYTHON27");
		if (!string.IsNullOrWhiteSpace(fromEnv) && File.Exists(fromEnv)) return fromEnv;

		string? onPath = CToolchain.FindExecutableOnPath("python");
		if (onPath != null && LooksLikePython27(onPath)) return onPath;

		const string defaultInstall = @"C:\Python27\python.exe";
		return OperatingSystem.IsWindows() && File.Exists(defaultInstall) ? defaultInstall : null;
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
	/// The Firefox that runs asm.js programs, or null and why. Looks at --firefox, otherwise at IL2X_FIREFOX, and
	/// nowhere else: the Firefox that is installed as the browser of the system is never taken, since the one
	/// to test with is a particular version and the installed one belongs to the user.
	/// </summary>
	public static string? FindFirefox(CToolLocations? tools, out string problem)
	{
		problem = "";
		if (tools?.Firefox is string given)
		{
			if (File.Exists(given)) return Path.GetFullPath(given);
			problem = "The Firefox named with --firefox was not found: " + given;
			return null;
		}

		string? fromEnv = Environment.GetEnvironmentVariable("IL2X_FIREFOX");
		if (!string.IsNullOrWhiteSpace(fromEnv))
		{
			if (File.Exists(fromEnv)) return Path.GetFullPath(fromEnv);
			problem = "The Firefox named by IL2X_FIREFOX was not found: " + fromEnv;
			return null;
		}

		problem = "asm.js programs run in Firefox, and none was named: pass --firefox <file> with its firefox.exe or set IL2X_FIREFOX";
		return null;
	}

	/// <summary>
	/// The version of a Firefox as the files next to it state it, "147.0.4 (build 20260212191108)", or null
	/// when they do not. Firefox is not started for it.
	/// </summary>
	public static string? FirefoxVersion(string firefox)
	{
		string directory = Path.GetDirectoryName(Path.GetFullPath(firefox))!;
		// application.ini has Version, platform.ini Milestone; on macOS they are in Resources next to MacOS
		foreach (string file in new[]
		{
			Path.Combine(directory, "application.ini"),
			Path.Combine(directory, "platform.ini"),
			Path.Combine(directory, "..", "Resources", "application.ini")
		})
		{
			string? version = null, build = null;
			try
			{
				if (!File.Exists(file)) continue;
				foreach (string line in File.ReadLines(file))
				{
					if (line.StartsWith("Version=", StringComparison.Ordinal) || line.StartsWith("Milestone=", StringComparison.Ordinal))
						version ??= line[(line.IndexOf('=') + 1)..].Trim();
					else if (line.StartsWith("BuildID=", StringComparison.Ordinal))
						build ??= line["BuildID=".Length..].Trim();
				}
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
				continue;
			}
			if (!string.IsNullOrEmpty(version)) return string.IsNullOrEmpty(build) ? version : version + " (build " + build + ")";
		}

		try
		{
			string? product = FileVersionInfo.GetVersionInfo(firefox).ProductVersion;
			return string.IsNullOrWhiteSpace(product) ? null : product.Trim();
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return null;
		}
	}

	/// <summary>
	/// The Chrome that runs NaCl and PNaCl in a page, or null. Looks at --chrome, otherwise at IL2X_CHROME, and nowhere
	/// else: a Chrome that is installed as the browser of the system has no Native Client any more.
	/// </summary>
	public static string? FindChrome(CToolLocations? tools = null)
	{
		if (tools?.Chrome is string given) return File.Exists(given) ? Path.GetFullPath(given) : null;

		string? fromEnv = Environment.GetEnvironmentVariable("IL2X_CHROME");
		return !string.IsNullOrWhiteSpace(fromEnv) && File.Exists(fromEnv) ? fromEnv : null;
	}

	/// <summary>
	/// How the test runner starts a hosted build as a process. Returns null when the desktop default (run the
	/// path itself) is fine. asm.js has no such start: its programs run in a page of Firefox
	/// (<see cref="HostedBrowserRunner.RunInFirefox"/>).
	/// </summary>
	public static ProcessStartInfo? CreateStartInfo(CCompiler compiler, string builtPath, IEnumerable<string> arguments, CToolLocations? tools = null)
	{
		if (!IsHosted(compiler)) return null;
		if (compiler == CCompiler.AsmJs) throw new InvalidOperationException("asm.js programs run in Firefox, not as a process");

		if (compiler == CCompiler.Wasm)
		{
			string? node = FindNode(compiler, tools)
				?? throw new InvalidOperationException("node was not found to run Emscripten output (pass --emsdk-node <file>)");
			var start = new ProcessStartInfo(node)
			{
				WorkingDirectory = Path.GetDirectoryName(builtPath)!,
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};
			// Node as a user starts it, with both compilers of V8. Until the tests had no function of more than a
			// megabyte, they were run with --liftoff-only (the optimizing compiler ends the process with "Fatal
			// process out of memory: Zone" on such a function), which made a test that computes for long take
			// two and a half times as long (GcMutatorBench: 101 seconds against 39).
			start.ArgumentList.Add(builtPath);
			foreach (string argument in arguments) start.ArgumentList.Add(argument);
			return start;
		}

		string? sel = FindSelLdr(tools)
			?? throw new InvalidOperationException("sel_ldr was not found to run NaCl output (pass --nacl-sel-ldr <file>; on Windows it has to be a PE, e.g. pepper_37 tools/sel_ldr_x86_64.exe)");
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
		string? irt = FindNaClIrt(tools);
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
