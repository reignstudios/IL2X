using System.Buffers.Binary;
using IL2X.Core.Toolchains;
using System.Security.Cryptography;

namespace IL2X.Emitter.LLVM.Toolchains;

/// <summary>
/// What <c>--jit</c> adds next to the executable of a release build (<see cref="LlvmTargetDescription.Jit"/>):
///
/// - <c>NAME.il2x-ir</c>: the program as one module of LLVM bitcode, made of the files the linker was given
///   (the modules of the program, the runtime and the bridge), before the link optimized anything: the form
///   LLVM can still optimize for another processor. A header in front of it carries its hash.
/// - <c>LLVM-C.dll</c>: the LLVM of the toolset that built the program, which is the one that compiles the
///   bitcode on the machine the program runs on.
///
/// - <c>il2x-jit.exe</c>: the compile step (Jit\il2x_jit.c, carried inside this library and built by the Clang of
///   the toolset): it reads the first file, compiles it for the processor of its machine with the second, and
///   writes the code with the names it needs from outside.
///
/// The executable is not made of the program. It is linked of two files that are compiled to code and are not
/// part of the bitcode, and of the libraries: the loader (Jit\il2x_jit_loader.c), which has the compile step
/// run when the cache has no result of it and then runs that result, and a generated file with what the loader
/// has to know of the program (<see cref="ProgramFacts"/>). That file names everything the program uses from
/// outside itself, which is what makes the linker put the C library and the imports of Windows into the
/// executable. The object files of the program are still built as without the option: the bitcode is made of them.
/// </summary>
internal static class LlvmJitPackage
{
	public const string ProgramExtension = ".il2x-ir";

	/// <summary>The number of the file format; a change of the header or of what the bitcode means to its reader raises it.</summary>
	public const uint FormatVersion = 2;

	/// <summary>Bytes in front of the bitcode.</summary>
	public const int HeaderSize = 80;

	private static readonly byte[] magic = "IL2X-IR\0"u8.ToArray();

	/// <summary>
	/// Writes the package into the directory of the executable and returns its files. <paramref name="objects"/>
	/// are the bitcode files of the build, in the order the linker got them, and <paramref name="libraries"/>
	/// what the executable is linked with besides, as the linker is given it.
	/// </summary>
	public static (List<string> Files, string LinkArguments) Write(string name, string outputDirectory, string objectDirectory, IReadOnlyList<string> objects, IReadOnlyList<string> libraries, int optimizationLevel = 2)
	{
		string libraryFile = LlvmLibrary.Find() ?? throw new CompilationException("--jit needs the LLVM of the toolset as a library: " + LlvmLibrary.NotFound);

		byte[] bitcode;
		(uint Major, uint Minor, uint Patch) version;
		var outside = new List<(string Name, bool IsFunction)>();
		var inside = new List<string>();
		var wantedInside = LibraryNeeds(libraries);
		using (var llvm = new LlvmLibrary(libraryFile))
		{
			version = llvm.Version;
			bitcode = llvm.Merge(objects, name, outside, wantedInside, inside);
		}
		byte[] hash = SHA256.HashData(bitcode);

		// ---- the program: header, then bitcode ----
		// All numbers little-endian:
		//    0  8 bytes  "IL2X-IR", then a zero byte
		//    8  4 bytes  the number of the format (FormatVersion)
		//   12  4 bytes  the size of this header, where the bitcode begins
		//   16  8 bytes  the length of the bitcode
		//   24 32 bytes  SHA-256 of the bitcode
		//   56 12 bytes  the version of the LLVM that wrote the bitcode: major, minor, patch
		//   68  4 bytes  the level the compile step optimizes at: 2 or 3 (--optimization-level)
		//   72  8 bytes  zero
		byte[] header = new byte[HeaderSize];
		magic.CopyTo(header, 0);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8), FormatVersion);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(12), HeaderSize);
		BinaryPrimitives.WriteUInt64LittleEndian(header.AsSpan(16), (ulong)bitcode.Length);
		hash.CopyTo(header, 24);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(56), version.Major);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(60), version.Minor);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(64), version.Patch);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(68), (uint)optimizationLevel);

		// under another name first: a file with the final name is always a whole one
		string programFile = Path.Combine(outputDirectory, name + ProgramExtension);
		string temporary = programFile + ".tmp";
		using (var stream = File.Create(temporary))
		{
			stream.Write(header);
			stream.Write(bitcode);
		}
		File.Move(temporary, programFile, overwrite: true);

		// ---- LLVM ----
		string libraryCopy = Path.Combine(outputDirectory, LlvmLibrary.FileName);
		var source = new FileInfo(libraryFile);
		var existing = new FileInfo(libraryCopy);
		if (!existing.Exists || existing.Length != source.Length || existing.LastWriteTimeUtc != source.LastWriteTimeUtc)
		{
			File.Copy(libraryFile, libraryCopy, overwrite: true);
		}

		string compileStep = BuildCompileStep(outputDirectory, objectDirectory);

		// ---- the executable: the loader, and what it has to know of this program ----
		// The executable is linked of these two files and the libraries, not of the program: the code of the
		// program comes from the cache. The second file names every function and variable the compiled program
		// takes from outside itself, which is what brings them into the executable: the parts of the C library
		// it uses, the functions of Windows, and what it uses of the libraries of --lib.
		string directory = Path.Combine(objectDirectory, "jit");
		string loader = BuildObject(directory, LoaderSource, Resource(LoaderSource), "-Wall");
		string facts = BuildObject(directory, FactsSource, ProgramFacts(name, hash, version, optimizationLevel, outside, inside), "-w");
		string linkArguments = "\"" + loader.Replace('\\', '/') + "\" \"" + facts.Replace('\\', '/') + "\"";

		return ([programFile, libraryCopy, compileStep], linkArguments);
	}

	/// <summary>
	/// The names the static libraries of the program use and do not define. Such a library is code of the
	/// executable, so a function of the program among these names is one the executable has to reach in the
	/// compiled code: a native function that calls back into the runtime by name (il2x_thread_detach). Asked of
	/// llvm-nm of the toolset. A library it does not read (one that is given by name and found by the linker,
	/// or not a library of object files) is left out; when it does call the program, the link says which
	/// function is missing.
	/// </summary>
	private static HashSet<string> LibraryNeeds(IReadOnlyList<string> libraries)
	{
		var names = new HashSet<string>(StringComparer.Ordinal);
		var files = libraries.Where(library => !library.StartsWith('-') && File.Exists(library)).ToList();
		if (files.Count == 0) return names;
		string tool = VisualStudioEnvironment.Current?.FindLlvmTool("llvm-nm")
			?? throw new CompilationException("--jit with a static library needs llvm-nm of the LLVM toolset of Visual Studio, which was not found next to its Clang");
		foreach (string file in files)
		{
			var (exitCode, text) = ToolRunner.Run(tool, "--undefined-only \"" + file + "\"", Path.GetDirectoryName(file)!, VisualStudioEnvironment.Current?.Variables);
			if (exitCode != 0) continue;
			foreach (string line in text.Split('\n'))
			{
				// "                 U name"
				string trimmed = line.Trim();
				if (trimmed.StartsWith("U ", StringComparison.Ordinal)) names.Add(trimmed.Substring(2).Trim());
			}
		}
		return names;
	}

	public const string CompileStepFileName = "il2x-jit.exe";
	private const string CompileStepSource = "il2x_jit.c";
	private const string LoaderSource = "il2x_jit_loader.c";
	private const string FactsSource = "il2x_jit_program.c";

	private static string Resource(string file)
	{
		using var stream = typeof(LlvmJitPackage).Assembly.GetManifestResourceStream("IL2X.Jit." + file)
			?? throw new CompilationException($"Internal error: {file} of --jit is not part of the compiler");
		using var reader = new StreamReader(stream);
		return reader.ReadToEnd();
	}

	private static string Clang() => LlvmTargetDescription.FindClang() ?? throw new CompilationException("Cannot build the files of --jit with " + LlvmTargetDescription.ClangNotFound);

	/// <summary>
	/// Builds the compile step and puts it next to the executable. It is the same program for every package of
	/// one compiler, so it is only compiled when the output directory has none of this source yet.
	/// </summary>
	private static string BuildCompileStep(string outputDirectory, string objectDirectory)
	{
		string source = Resource(CompileStepSource);
		string directory = Path.Combine(objectDirectory, "jit");
		Directory.CreateDirectory(directory);
		string sourceFile = Path.Combine(directory, CompileStepSource);
		string built = Path.Combine(directory, CompileStepFileName);
		if (!File.Exists(built) || !File.Exists(sourceFile) || File.ReadAllText(sourceFile) != source)
		{
			if (File.Exists(built)) File.Delete(built);
			File.WriteAllText(sourceFile, source);
			// bcrypt: the hashes of the two file formats
			var (exitCode, text) = ToolRunner.Run(Clang(), "-O2 -Wall \"" + sourceFile.Replace('\\', '/') + "\" -o \"" + built.Replace('\\', '/') + "\" -lbcrypt",
				directory, VisualStudioEnvironment.Current?.Variables);
			if (exitCode != 0 || !File.Exists(built)) throw new CompilationException("The compile step of --jit (" + CompileStepSource + ") could not be built:\n" + text.Trim());
		}

		string copy = Path.Combine(outputDirectory, CompileStepFileName);
		File.Copy(built, copy, overwrite: true);
		return copy;
	}

	/// <summary>Compiles a C file of the executable to code (never to IR: it is not part of the program), when its text has changed.</summary>
	private static string BuildObject(string directory, string file, string source, string warnings)
	{
		Directory.CreateDirectory(directory);
		string sourceFile = Path.Combine(directory, file);
		string built = Path.ChangeExtension(sourceFile, ".obj");
		if (!File.Exists(built) || !File.Exists(sourceFile) || File.ReadAllText(sourceFile) != source)
		{
			if (File.Exists(built)) File.Delete(built);
			File.WriteAllText(sourceFile, source);
			// for size: the loader runs once, and what it copies and hashes is done by Windows and the C library
			var (exitCode, text) = ToolRunner.Run(Clang(), "-c -Os " + warnings + " \"" + sourceFile.Replace('\\', '/') + "\" -o \"" + built.Replace('\\', '/') + "\"",
				directory, VisualStudioEnvironment.Current?.Variables);
			if (exitCode != 0 || !File.Exists(built)) throw new CompilationException($"{file} of --jit could not be compiled:\n" + text.Trim());
		}
		return built;
	}

	// What the code generator of LLVM calls in the C library without the program naming it: for copies and
	// comparisons it writes itself, for a loop it recognizes, for a large frame. (The emitter writes no frem,
	// so no fmod: a remainder of floating-point numbers is a call the runtime names.)
	private static readonly string[] alwaysNeeded = ["memcpy", "memmove", "memset", "memcmp", "strlen", "wcslen", "__chkstk"];

	// An intrinsic of LLVM that becomes a call of the C library on a processor without an instruction for it
	private static readonly Dictionary<string, string> intrinsicCalls = new(StringComparer.Ordinal)
	{
		["sqrt"] = "sqrt", ["floor"] = "floor", ["ceil"] = "ceil", ["trunc"] = "trunc", ["round"] = "round", ["rint"] = "rint",
		["nearbyint"] = "nearbyint", ["fma"] = "fma", ["fmuladd"] = "fma", ["pow"] = "pow", ["exp"] = "exp", ["exp2"] = "exp2",
		["log"] = "log", ["log2"] = "log2", ["log10"] = "log10", ["sin"] = "sin", ["cos"] = "cos", ["tan"] = "tan",
		["minnum"] = "fmin", ["maxnum"] = "fmax", ["memcpy"] = "memcpy", ["memmove"] = "memmove", ["memset"] = "memset"
	};

	/// <summary>
	/// The C file that tells the loader about the program: the hash of its bitcode and the LLVM that wrote it
	/// (which an entry of the cache must name), its name, and the address in this executable of every name the
	/// compiled program can need from outside itself, sorted by name. A name is declared with a label, as bytes:
	/// only its address is used, and no header has to agree with it.
	/// </summary>
	/// <paramref name="inside"/> are the functions of the program the libraries of the executable call by name:
	/// the executable gets a function of that name which jumps to where the loader says the function is.
	private static string ProgramFacts(string name, byte[] hash, (uint Major, uint Minor, uint Patch) version, int optimizationLevel, List<(string Name, bool IsFunction)> outside, List<string> inside)
	{
		var names = new SortedDictionary<string, bool>(StringComparer.Ordinal);
		foreach (var (outsideName, isFunction) in outside)
		{
			if (outsideName is "_tls_index" or "_fltused") continue;   // the loader's own
			if (!outsideName.StartsWith("llvm.", StringComparison.Ordinal))
			{
				names[outsideName] = isFunction;
				continue;
			}
			string[] parts = outsideName.Split('.');
			if (parts.Length < 2 || !intrinsicCalls.TryGetValue(parts[1], out string? call)) continue;
			names[call] = true;
			if (!call.StartsWith("mem", StringComparison.Ordinal)) names[call + "f"] = true;
		}
		foreach (string needed in alwaysNeeded) names[needed] = true;

		var text = new System.Text.StringBuilder();
		text.Append("/* Generated by IL2X for --jit: what the loader of this executable knows of the program. */\n");
		text.Append("#include <stddef.h>\n");
		text.Append("typedef struct { const char* name; void* address; unsigned char kind; } il2x_jit_name;\n\n");
		int index = 0;
		foreach (string outsideName in names.Keys)
		{
			text.Append("extern char n").Append(index++).Append(" __asm__(\"").Append(outsideName.Replace("\\", "\\\\").Replace("\"", "\\\"")).Append("\");\n");
		}
		text.Append("\nconst unsigned char il2x_jit_program_hash[32] = { ").Append(string.Join(", ", hash)).Append(" };\n");
		text.Append("const unsigned il2x_jit_llvm_version[3] = { ").Append(version.Major).Append(", ").Append(version.Minor).Append(", ").Append(version.Patch).Append(" };\n");
		text.Append("const unsigned il2x_jit_optimization_level = ").Append(optimizationLevel).Append(";\n");
		text.Append("const wchar_t il2x_jit_program_name[] = { ").Append(string.Concat(name.Select(character => (int)character + ", "))).Append("0 };\n");
		text.Append("const unsigned il2x_jit_name_count = ").Append(names.Count).Append(";\n");
		text.Append("const il2x_jit_name il2x_jit_names[] =\n{\n");
		index = 0;
		foreach (var (outsideName, isFunction) in names)
		{
			text.Append("\t{ \"").Append(outsideName.Replace("\\", "\\\\").Replace("\"", "\\\"")).Append("\", &n").Append(index++).Append(", ").Append(isFunction ? 1 : 2).Append(" },\n");
		}
		text.Append("};\n");

		// A function of the program that a library calls: a jump through a place the loader fills. No frame and
		// no unwind entry, so the unwinder of Windows takes it for a function that has not moved the stack,
		// which is right for a jump.
		static string Quoted(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
		inside.Sort(StringComparer.Ordinal);
		text.Append("\ntypedef struct { const char* name; void** place; } il2x_jit_inside_name;\n");
		for (index = 0; index < inside.Count; index++)
		{
			text.Append("void* il2x_jit_place").Append(index).Append(" __asm__(\"il2x_jit_place").Append(index).Append("\") = 0;\n");
			text.Append("__attribute__((naked)) void il2x_jit_jump").Append(index).Append("(void) __asm__(\"").Append(Quoted(inside[index])).Append("\");\n");
			text.Append("__attribute__((naked)) void il2x_jit_jump").Append(index).Append("(void) { __asm__(\"jmpq *il2x_jit_place").Append(index).Append("(%rip)\"); }\n");
		}
		text.Append("const unsigned il2x_jit_inside_count = ").Append(inside.Count).Append(";\n");
		text.Append("const il2x_jit_inside_name il2x_jit_inside[] =\n{\n");
		for (index = 0; index < inside.Count; index++)
		{
			text.Append("\t{ \"").Append(Quoted(inside[index])).Append("\", &il2x_jit_place").Append(index).Append(" },\n");
		}
		text.Append("\t{ 0, 0 }\n};\n");
		return text.ToString();
	}
}
