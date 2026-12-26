using System.Text;
using IL2X.Core.Toolchains;

namespace IL2X.Emitter.LLVM.Toolchains;

/// <summary>
/// C sources to build a static library from: native code in the form that is linked into a program of the
/// LLVM target (<see cref="LlvmTargetDescription.NativeLibraries"/>). The sources are code of the user,
/// compiled as Clang reads C by default.
/// </summary>
public sealed class LlvmStaticLibraryRequest
{
	/// <summary>Name of the library without its extension.</summary>
	public required string Name { get; init; }

	public List<string> Sources { get; } = [];
	public List<string> Defines { get; } = [];

	public required string ObjectDirectory { get; init; }
	public required string OutputDirectory { get; init; }

	/// <summary>The processor the library is for (see <see cref="LlvmBuildRequest.Architecture"/>).</summary>
	public TargetArchitecture Architecture { get; init; } = SimdDescription.HostArchitecture;

	/// <summary>The platform the library is for (see <see cref="LlvmBuildRequest.Platform"/>).</summary>
	public PlatformDescription Platform { get; init; } = PlatformDescription.HostDefault;
}

/// <summary>The library that was built, or what the tools said when it was not.</summary>
public sealed record LlvmStaticLibraryResult(bool Success, string? LibraryPath, string Output);

/// <summary>Builds static libraries with the tools the LLVM target builds programs with.</summary>
public static class LlvmStaticLibrary
{
	/// <summary>
	/// Compiles the sources with the Clang the target builds with and collects the object files with its
	/// archiver (on Linux the one of the system when LLVM's is not installed). The object files hold code,
	/// not IR, so the library can be linked by any linker.
	/// </summary>
	public static LlvmStaticLibraryResult Build(LlvmStaticLibraryRequest request)
	{
		string? clang = LlvmTargetDescription.FindClang();
		if (clang == null) return new LlvmStaticLibraryResult(false, null, "Cannot build with " + LlvmTargetDescription.ClangNotFound);
		string? archiver = LlvmTargetDescription.FindLlvmTool("llvm-ar") ?? (OperatingSystem.IsWindows() ? null : LlvmTargetDescription.FindLlvmTool("ar"));
		if (archiver == null)
		{
			return new LlvmStaticLibraryResult(false, null, OperatingSystem.IsWindows()
				? $"No archiver was found (llvm-ar next to {Path.GetFileName(clang)})"
				: "No archiver was found (llvm-ar or ar on the PATH)");
		}

		var visualStudio = LlvmTargetDescription.VisualStudioFor(request.Platform, out _);
		var environment = visualStudio?.Variables;
		string macVersion = OperatingSystem.IsMacOS() && request.Platform.IsMacOs ? " -mmacosx-version-min=" + request.Platform.MacDeploymentTarget : "";
		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);
		var output = new StringBuilder();

		var cross = LlvmCross.For(request.Architecture);
		if (cross.Problem != null) return new LlvmStaticLibraryResult(false, null, cross.Problem);
		var options = new StringBuilder("-c -Wall -O2 -DNDEBUG" + macVersion + cross.Compile);
		foreach (string define in request.Defines.Concat(request.Platform.DefinesFor(request.Architecture)).Concat(visualStudio?.Defines ?? [])) options.Append(" -D").Append(define);
		string sources = ToolRunner.WriteResponseFile(Path.Combine(request.ObjectDirectory, "sources.rsp"), request.Sources);
		var (compileExit, compileText) = ToolRunner.Run(clang, options + " @\"" + sources + "\"", request.ObjectDirectory, environment);
		output.Append(compileText);
		if (compileExit != 0) return new LlvmStaticLibraryResult(false, null, output.ToString());

		// the archiver adds to a library that exists
		string library = Path.Combine(request.OutputDirectory, OperatingSystem.IsWindows() ? request.Name + ".lib" : "lib" + request.Name + ".a");
		if (File.Exists(library)) File.Delete(library);
		var objects = request.Sources.Select(source => Path.Combine(request.ObjectDirectory, Path.GetFileNameWithoutExtension(source) + ".o"));
		string arguments = "rcs \"" + library.Replace('\\', '/') + "\"" + string.Concat(objects.Select(file => " \"" + file.Replace('\\', '/') + "\""));
		var (exitCode, text) = ToolRunner.Run(archiver, arguments, request.ObjectDirectory, environment);
		output.Append(text);
		return new LlvmStaticLibraryResult(exitCode == 0, exitCode == 0 ? library : null, output.ToString());
	}
}
