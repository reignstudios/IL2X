using IL2X.Core;
using IL2X.Core.Toolchains;
using IL2X.Emitter.LLVM.Toolchains;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// The file with the build settings (<see cref="BuildSettingsFile"/>) a run writes that writes code and builds
/// nothing (<c>--output-type exe-source</c>, <c>library-source</c>). It lies with the code, and its file names
/// are relative to the directory of the code.
///
/// What it says of the build is written by the toolchain (<see cref="LlvmToolchain.Describe"/>), from the
/// request a build is made with (<see cref="CreateBuildRequest"/>), with the paths of this machine replaced.
/// </summary>
public sealed partial class LlvmEmitter
{
	private void WriteBuildSettings(EmitContext context, string sourceDirectory, IReadOnlyCollection<string> files, List<(string Source, string RelativePath)> data)
	{
		string Relative(string path) => Path.GetRelativePath(sourceDirectory, Path.GetFullPath(path)).Replace('\\', '/');

		// the request of a build, with every path as someone with only the code has it
		var request = CreateBuildRequest(context, ".", "obj", "bin", files, Relative);
		var file = new BuildSettingsFile();
		string? triple = LlvmCross.TripleOf(target.Platform, target.Architecture);

		// ---- what the code is for ----
		file.Section("Generated for");
		file.Value("Program", request.Name);
		file.Value("Output", (target.Output switch
		{
			OutputKind.DynamicLibrary => "a dynamic library, which a host application loads",
			OutputKind.StaticLibrary => "a static library, which a host application is linked with",
			_ => "a program that starts itself"
		}) + " (--output-type " + target.SourceOutputType + (target.IsLibrary ? " --output-library " + (target.Output == OutputKind.DynamicLibrary ? "dynamic" : "static") : "") + ")");
		file.Value("Platform", target.Platform.Id);
		file.Value("Processor", PlatformDescription.NameOf(target.Architecture));
		file.Value("Compiler", $"llvm: the code is LLVM IR as text, in its newest form, which LLVM {LlvmVersion.NewestFormSince} and newer read. A build of IL2X writes the form of the Clang of its machine, from LLVM {LlvmVersion.Oldest} on.");
		file.Value("Target triple", (triple ?? "none") + ". The modules name none: Clang compiles a module for the target it compiles C for.");
		file.Value("Configuration", target.Configuration == LlvmBuildConfiguration.Release ? "release, optimization level " + target.OptimizationLevel : "debug");
		file.Value("C standard", (request.CStandard == CLanguageStandard.C99 ? "C99" : "C89") + ", of the C files");
		file.Value("SIMD level", context.Simd.FullName);
		file.Value("Collector", target.GarbageCollector switch
		{
			LlvmGarbageCollector.Portable => "PortableGC, roots " + (target.PreciseRoots ? "by frames the code keeps (--gc-roots precise)" : "by a scan of the stacks"),
			_ => "none: memory is never freed"
		});
		file.Value("Threads", request.Threads
			? "yes: the program can start threads, or is a library whose exported methods a host may call from several"
			: "no: nothing of the program can start a thread, and the runtime is built without locks");
		if (target.Platform.IsMacOs && target.Architecture == TargetArchitecture.Arm64)
		{
			file.Line();
			file.Line("The functions of the modules name the processor (apple-m1) and not the list of features the Clang of Xcode gives a function of C, so LLVM copies no function of the runtime into them: this code runs slower than a program IL2X builds on a Mac, which asks its Clang for that list.");
		}

		// ---- the files ----
		var modules = files.Where(name => name.EndsWith(".ll", StringComparison.Ordinal)).ToList();
		var sources = files.Where(name => name.EndsWith(".c", StringComparison.Ordinal)).ToList();
		var additional = target.AdditionalSourceFiles.Select(Relative).ToList();
		file.Section("Files");
		file.Line($"Compile every .ll file of this folder ({modules.Count} modules of LLVM IR: the program) and every .c file ({sources.Count} files: the runtime, {LlvmBridge.FileName} and {LlvmRuntime.LayoutCheckFile}).");
		file.Line(LlvmRuntime.LayoutCheckFile + " holds no code: it does not compile when the C files are built with other options than the modules were written for.");
		if (additional.Count != 0)
		{
			file.Line("And the files the program was published with (--source), with the options of the C files:");
			file.Items(additional);
		}
		file.Line("The include directories of the C files (in the command line below):");
		file.Items(request.IncludeDirectories.Prepend(request.SourceDirectory));
		if (target.IsLibrary) file.Line(LibraryHeader.FileName + " is the header a host application includes.");
		if (data.Count != 0)
		{
			file.Line("Files the program reads when it runs. It looks for each next to its executable, under the name behind the arrow:");
			file.Items(data.Select(entry => Relative(entry.Source) + " -> " + entry.RelativePath.Replace('\\', '/')));
		}

		// ---- the definitions ----
		file.Section("Definitions");
		file.Line("Every C file is compiled with these (they are part of the command line below):");
		file.Items(request.Defines.Concat(target.Platform.IsWindows ? VisualStudioEnvironment.DefinesFor(target.Platform) : []));

		// ---- a library ----
		if (target.IsLibrary)
		{
			file.Section("What the library shows a host application");
			file.Items(ShownNames());
			file.Line(LibraryHeader.FileName + " declares IL2X_Main and IL2X_Shutdown. A host application declares an exported method itself, from the signature of the method.");
			file.Line(target.Output == OutputKind.DynamicLibrary
				? "Nothing in the code marks these names: the linker is given them as a list, and every other name stays inside the library (see the link below)."
				: "A static library hides nothing: every name of the program and the runtime is one the linker of the host application sees.");
		}

		// ---- the build ----
		new LlvmToolchain(describes: true).Describe(request, file);
		File.WriteAllText(Path.Combine(sourceDirectory, BuildSettingsFile.FileName), file.ToString());
	}
}
