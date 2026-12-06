using System.Reflection;

namespace IL2X.Core.Emitters.C;

/// <summary>
/// The hand written C runtime (IL2X.CoreLib/Native/C), embedded into this assembly so the compiler can copy it
/// next to the generated code.
/// </summary>
internal static class CRuntimeFiles
{
	private const string ResourcePrefix = "IL2X.Native.C.";

	public const string PlatformHeader = "il2x_platform.h";
	public const string GCHeader = "il2x_gc.h";
	public const string RuntimeHeader = "il2x_runtime.h";
	public const string RuntimeSource = "il2x_runtime.c";

	/// <summary>Header of the functions that start threads. A program that uses it is built with <see cref="ThreadsDefine"/>.</summary>
	public const string ThreadHeader = "il2x_thread.h";

	/// <summary>Preprocessor definition that selects the thread safe variant of the runtime and of the generated code.</summary>
	public const string ThreadsDefine = "IL2X_THREADS";

	/// <summary>Header with the vector types and intrinsics of the C compiler, and the conversions of vector structs to them.</summary>
	public const string SimdHeader = "il2x_simd.h";

	public static string GCSource(CGarbageCollector collector) => collector switch
	{
		CGarbageCollector.Boehm => "il2x_gc_boehm.c",
		CGarbageCollector.None => "il2x_gc_none.c",
		_ => throw new ArgumentOutOfRangeException(nameof(collector))
	};

	public static bool Exists(string fileName)
	{
		return typeof(CRuntimeFiles).Assembly.GetManifestResourceInfo(ResourcePrefix + fileName) != null;
	}

	public static string Read(string fileName)
	{
		Assembly assembly = typeof(CRuntimeFiles).Assembly;
		using var stream = assembly.GetManifestResourceStream(ResourcePrefix + fileName)
			?? throw new FileNotFoundException($"Runtime file '{fileName}' is not embedded in {assembly.GetName().Name}");
		using var reader = new StreamReader(stream);
		return reader.ReadToEnd().Replace("\r\n", "\n");
	}

	/// <summary>The file without its includes of other runtime files, for merging everything into one file.</summary>
	public static string ReadForMerging(string fileName)
	{
		var lines = Read(fileName).Split('\n').Where(line => !line.TrimStart().StartsWith("#include \"il2x_", StringComparison.Ordinal));
		return string.Join('\n', lines);
	}
}
