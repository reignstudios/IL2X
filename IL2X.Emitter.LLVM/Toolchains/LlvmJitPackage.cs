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
/// The executable is the one a build without the option makes. What loads the result of the compile step is
/// not part of it yet.
/// </summary>
internal static class LlvmJitPackage
{
	public const string ProgramExtension = ".il2x-ir";

	/// <summary>The number of the file format; a change of the header or of what the bitcode means to its reader raises it.</summary>
	public const uint FormatVersion = 1;

	/// <summary>Bytes in front of the bitcode.</summary>
	public const int HeaderSize = 80;

	private static readonly byte[] magic = "IL2X-IR\0"u8.ToArray();

	/// <summary>
	/// Writes the package into the directory of the executable and returns its files. <paramref name="objects"/>
	/// are the bitcode files of the build, in the order the linker got them.
	/// </summary>
	public static List<string> Write(string name, string outputDirectory, string objectDirectory, IReadOnlyList<string> objects)
	{
		string libraryFile = LlvmLibrary.Find() ?? throw new CompilationException("--jit needs the LLVM of the toolset as a library: " + LlvmLibrary.NotFound);

		byte[] bitcode;
		(uint Major, uint Minor, uint Patch) version;
		using (var llvm = new LlvmLibrary(libraryFile))
		{
			version = llvm.Version;
			bitcode = llvm.Merge(objects, name);
		}

		// ---- the program: header, then bitcode ----
		// All numbers little-endian:
		//    0  8 bytes  "IL2X-IR", then a zero byte
		//    8  4 bytes  the number of the format (FormatVersion)
		//   12  4 bytes  the size of this header, where the bitcode begins
		//   16  8 bytes  the length of the bitcode
		//   24 32 bytes  SHA-256 of the bitcode
		//   56 12 bytes  the version of the LLVM that wrote the bitcode: major, minor, patch
		//   68 12 bytes  zero
		byte[] header = new byte[HeaderSize];
		magic.CopyTo(header, 0);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8), FormatVersion);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(12), HeaderSize);
		BinaryPrimitives.WriteUInt64LittleEndian(header.AsSpan(16), (ulong)bitcode.Length);
		SHA256.HashData(bitcode).CopyTo(header, 24);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(56), version.Major);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(60), version.Minor);
		BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(64), version.Patch);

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

		return [programFile, libraryCopy, BuildCompileStep(outputDirectory, objectDirectory)];
	}

	public const string CompileStepFileName = "il2x-jit.exe";
	private const string CompileStepSource = "il2x_jit.c";

	/// <summary>
	/// Builds the compile step and puts it next to the executable. It is the same program for every package of
	/// one compiler, so it is only compiled when the output directory has none of this source yet.
	/// </summary>
	private static string BuildCompileStep(string outputDirectory, string objectDirectory)
	{
		string source;
		using (var stream = typeof(LlvmJitPackage).Assembly.GetManifestResourceStream("IL2X.Jit." + CompileStepSource)
			?? throw new CompilationException("Internal error: the source of the compile step of --jit is not part of the compiler"))
		using (var reader = new StreamReader(stream))
		{
			source = reader.ReadToEnd();
		}

		string directory = Path.Combine(objectDirectory, "jit");
		Directory.CreateDirectory(directory);
		string sourceFile = Path.Combine(directory, CompileStepSource);
		string built = Path.Combine(directory, CompileStepFileName);
		if (!File.Exists(built) || !File.Exists(sourceFile) || File.ReadAllText(sourceFile) != source)
		{
			if (File.Exists(built)) File.Delete(built);
			File.WriteAllText(sourceFile, source);
			string clang = LlvmTargetDescription.FindClang() ?? throw new CompilationException("Cannot build the compile step of --jit with " + LlvmTargetDescription.ClangNotFound);
			// bcrypt: the hashes of the two file formats
			var (exitCode, text) = ToolRunner.Run(clang, "-O2 -Wall \"" + sourceFile.Replace('\\', '/') + "\" -o \"" + built.Replace('\\', '/') + "\" -lbcrypt",
				directory, VisualStudioEnvironment.Current?.Variables);
			if (exitCode != 0 || !File.Exists(built)) throw new CompilationException("The compile step of --jit (" + CompileStepSource + ") could not be built:\n" + text.Trim());
		}

		string copy = Path.Combine(outputDirectory, CompileStepFileName);
		File.Copy(built, copy, overwrite: true);
		return copy;
	}
}
