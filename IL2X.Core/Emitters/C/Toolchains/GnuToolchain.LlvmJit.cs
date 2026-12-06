using System.Security.Cryptography;
using System.Text;

namespace IL2X.Core.Emitters.C.Toolchains;

/// <summary>Settings of the LLVM JIT packages Clang can build instead of executables (see CTargetDescription.LlvmJit).</summary>
/// <param name="LibraryPath">The LLVM shared library to use, or null for the one of the Clang installation.</param>
/// <param name="ShipLibrary">Whether the library is copied into the package.</param>
internal sealed record LlvmJitOptions(string? LibraryPath, bool ShipLibrary);

/// <summary>
/// Clang, building a package that runs the program in the JIT of LLVM:
///
///   NAME(.exe)       the launcher: native code that loads the LLVM library and gives it the program
///   NAME.bc          the whole program as one LLVM bitcode file: generated code, IL2X runtime, garbage collector
///   LLVM library     LLVM-C.dll, libLLVM.so or libLLVM.dylib, as shipped with Clang
///
/// Clang installations have no tool to merge bitcode files (llvm-link is part of full LLVM installations
/// only), so the files are merged by a small tool of IL2X that uses the same LLVM library. That tool and the
/// launcher are both built from il2x_jit_host.c, which describes what they do.
/// </summary>
internal sealed partial class GnuToolchain
{
	/// <summary>Name of the toolchain when it builds JIT packages; the directory of the package is named after it.</summary>
	internal const string JitName = "clang-jit";

	private static readonly object jitToolsLock = new();
	private string? llvmLibrary;
	private bool llvmLibraryLocated;

	/// <summary>
	/// The LLVM shared library with the C API. On Windows that is LLVM-C.dll in the directory of clang.exe;
	/// elsewhere libLLVM, which Clang itself is usually linked against.
	/// </summary>
	private string? LocateLlvmLibrary()
	{
		if (llvmLibraryLocated) return llvmLibrary;
		llvmLibraryLocated = true;

		if (jit?.LibraryPath != null)
		{
			llvmLibrary = File.Exists(jit.LibraryPath) ? Path.GetFullPath(jit.LibraryPath) : null;
			return llvmLibrary;
		}

		string? clang = Locate();
		if (clang == null) return null;
		clang = ResolveLink(clang);
		string binDirectory = Path.GetDirectoryName(clang)!;

		if (OperatingSystem.IsWindows())
		{
			string candidate = Path.Combine(binDirectory, "LLVM-C.dll");
			if (File.Exists(candidate)) llvmLibrary = candidate;
			return llvmLibrary;
		}

		// what the driver finds in its library directories
		string name = OperatingSystem.IsMacOS() ? "libLLVM.dylib" : "libLLVM.so";
		var (exitCode, text) = Run(clang, "-print-file-name=" + name, binDirectory);
		string found = text.Trim();
		if (exitCode == 0 && Path.IsPathRooted(found) && File.Exists(found))
		{
			llvmLibrary = ResolveLink(found);
			return llvmLibrary;
		}

		// next to the compiler: lib/libLLVM.so, lib/libLLVM-18.so, lib/libLLVM.so.18.1, ...
		string libDirectory = Path.GetFullPath(Path.Combine(binDirectory, "..", "lib"));
		if (Directory.Exists(libDirectory))
		{
			string? candidate = Directory.EnumerateFiles(libDirectory, "libLLVM*")
				.Where(file => Path.GetFileName(file) is var fileName && (fileName.Contains(".so", StringComparison.Ordinal) || fileName.EndsWith(".dylib", StringComparison.Ordinal)))
				.Order(StringComparer.Ordinal)
				.FirstOrDefault();
			if (candidate != null) llvmLibrary = ResolveLink(candidate);
		}
		return llvmLibrary;
	}

	private string LlvmLibraryProblem()
	{
		if (jit?.LibraryPath != null) return $"the LLVM library '{jit.LibraryPath}' was not found";
		string name = OperatingSystem.IsWindows() ? "LLVM-C.dll" : OperatingSystem.IsMacOS() ? "libLLVM.dylib" : "libLLVM.so";
		return $"the LLVM JIT needs the LLVM shared library ({name}), which was not found in the Clang installation ('{Locate()}'). "
			+ "Install an LLVM that has it (the Clang of Xcode does not) or name the library explicitly";
	}

	/// <summary>The file a chain of symbolic links ends at; package managers install the compiler and its libraries as links.</summary>
	private static string ResolveLink(string path)
	{
		try
		{
			return new FileInfo(path).ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? path;
		}
		catch (IOException)
		{
			return path;
		}
	}

	/// <summary>Merges the bitcode files of a program and puts the package together.</summary>
	private CBuildResult BuildJitPackage(CBuildRequest request, string tool, IReadOnlyDictionary<string, string>? environment, List<string> modules, StringBuilder output)
	{
		if (request.Libraries.Count != 0)
		{
			// Deviation from the other toolchains, documented at CTargetDescription.LlvmJit
			output.AppendLine("Libraries to link are not supported by the LLVM JIT (" + string.Join(", ", request.Libraries) + "): "
				+ "there is no linker that could add them to the bitcode of the program. Libraries that are loaded at run time (P/Invoke) work.");
			return new CBuildResult(false, null, output.ToString());
		}

		string library = LocateLlvmLibrary()!;
		string libraryName = Path.GetFileName(library);
		string programName = request.Name + ".bc";
		string programPath = Path.Combine(request.OutputDirectory, programName);
		string launcherPath = Path.Combine(request.OutputDirectory, request.Name + ExecutableExtension);

		// ---- the bitcode linker: built once per version of its source and of the compiler ----
		string hostSource = CRuntimeFiles.Read(CRuntimeFiles.JitHostSource);
		string? linker = GetJitLinker(tool, environment, hostSource, output);
		if (linker == null) return new CBuildResult(false, null, output.ToString());

		// ---- one bitcode file for the whole program ----
		{
			string list = Path.Combine(request.ObjectDirectory, "modules.txt");
			File.WriteAllLines(list, modules);
			File.Delete(programPath);
			var (exitCode, text) = Run(linker, $"\"{library}\" \"{programPath}\" \"{list}\"", request.ObjectDirectory, environment);
			output.Append(text);
			if (exitCode != 0 || !File.Exists(programPath))
			{
				if (text.Trim().Length == 0) output.AppendLine($"The bitcode linker ended with code {exitCode}.");
				return new CBuildResult(false, null, output.ToString());
			}
		}

		// ---- the launcher ----
		{
			string hostPath = Path.Combine(request.ObjectDirectory, CRuntimeFiles.JitHostSource);
			File.WriteAllText(hostPath, hostSource);

			var source = new StringBuilder();
			source.Append("/* Launcher of ").Append(request.Name).Append(": see ").Append(CRuntimeFiles.JitHostSource).Append(" */\n");
			source.Append("#define IL2X_JIT_PROGRAM ").Append(CString(programName)).Append('\n');
			source.Append("#define IL2X_JIT_LLVM_LIBRARY ").Append(CString(libraryName)).Append('\n');
			if (!jit!.ShipLibrary) source.Append("#define IL2X_JIT_LLVM_FALLBACK ").Append(CString(library.Replace('\\', '/'))).Append('\n');
			source.Append("#include \"").Append(CRuntimeFiles.JitHostSource).Append("\"\n");
			string sourcePath = Path.Combine(request.ObjectDirectory, "il2x_jit_launcher.c");
			File.WriteAllText(sourcePath, source.ToString());

			var (exitCode, text) = Run(tool, $"-O2 -Wall \"{sourcePath}\" -o \"{launcherPath}\"" + JitHostLibraries, request.ObjectDirectory, environment);
			output.Append(text);
			if (exitCode != 0) return new CBuildResult(false, null, output.ToString());
		}

		// ---- the LLVM library ----
		string shippedLibrary = Path.Combine(request.OutputDirectory, libraryName);
		if (jit.ShipLibrary)
		{
			var from = new FileInfo(library);
			var to = new FileInfo(shippedLibrary);
			try
			{
				if (!to.Exists || to.Length != from.Length || to.LastWriteTimeUtc != from.LastWriteTimeUtc) File.Copy(library, shippedLibrary, overwrite: true);
			}
			catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
			{
				output.AppendLine($"Cannot copy the LLVM library to '{shippedLibrary}': {exception.Message}");
				return new CBuildResult(false, null, output.ToString());
			}
		}
		else
		{
			File.Delete(shippedLibrary);
		}

		// what an earlier build of the program compiled when it ran
		try
		{
			File.Delete(programPath + ".jitcache");
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			// in use by the program, which is still running: the launcher replaces it, the bitcode has changed
		}

		string note = $"LLVM JIT package '{request.OutputDirectory}': {Path.GetFileName(launcherPath)} (launcher), "
			+ $"{programName} (the program as LLVM bitcode, {new FileInfo(programPath).Length / 1024} KiB)"
			+ (jit.ShipLibrary
				? $", {libraryName} (LLVM, {new FileInfo(shippedLibrary).Length / (1024 * 1024)} MiB). These files are shipped together."
				: $". The LLVM library is not part of it: the launcher uses '{library}'.");
		return new CBuildResult(true, launcherPath, output.ToString()) { Note = note };
	}

	/// <summary>
	/// Libraries of the launcher. It needs none itself: it makes sure the ones a C program is linked against
	/// are loaded, which is where the JIT finds the functions of the C library the program calls.
	/// </summary>
	private static string JitHostLibraries =>
		OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? "" : " -pthread -Wl,--no-as-needed -lm -ldl -lpthread -Wl,--as-needed";

	/// <summary>Builds the bitcode linker, or finds it in the cache. Returns null with the compiler output on failure.</summary>
	private string? GetJitLinker(string tool, IReadOnlyDictionary<string, string>? environment, string hostSource, StringBuilder output)
	{
		string key = hostSource + "|" + tool + "|" + File.GetLastWriteTimeUtc(tool).Ticks;
		string hash = System.Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))[..16];
		string directory = Path.Combine(Path.GetTempPath(), "IL2X", "cache", JitName + "-tools-" + hash);
		string linker = Path.Combine(directory, "il2x_jit_link" + ExecutableExtension);

		lock (jitToolsLock)
		{
			if (File.Exists(linker)) return linker;

			Directory.CreateDirectory(directory);
			string sourcePath = Path.Combine(directory, CRuntimeFiles.JitHostSource);
			File.WriteAllText(sourcePath, hostSource);

			// under another name first: a linker that is there is complete
			string temporary = Path.Combine(directory, "il2x_jit_link_new" + ExecutableExtension);
			var (exitCode, text) = Run(tool, $"-O1 -Wall -DIL2X_JIT_LINKER \"{sourcePath}\" -o \"{temporary}\"" + (OperatingSystem.IsLinux() ? " -ldl" : ""), directory, environment);
			output.Append(text);
			if (exitCode != 0) return null;
			File.Move(temporary, linker, overwrite: true);
			return linker;
		}
	}

	/// <summary>A C string literal for a file name or path.</summary>
	private static string CString(string text)
	{
		var builder = new StringBuilder("\"");
		foreach (char c in text)
		{
			if (c is '"' or '\\') builder.Append('\\');
			builder.Append(c);
		}
		return builder.Append('"').ToString();
	}
}
