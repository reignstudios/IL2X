using System.Text;

namespace IL2X.Core.Emitters.C.Toolchains;

/// <summary>The environment of a Visual Studio developer command prompt, captured once per process.</summary>
internal sealed class VisualStudioEnvironment
{
	private static readonly Lazy<VisualStudioEnvironment?> current = new(Capture);

	private VisualStudioEnvironment(string installationPath, Dictionary<string, string> variables)
	{
		InstallationPath = installationPath;
		Variables = variables;
	}

	/// <summary>The newest Visual Studio installation with the C++ tools, or null when there is none.</summary>
	public static VisualStudioEnvironment? Current => current.Value;

	public string InstallationPath { get; }
	public IReadOnlyDictionary<string, string> Variables { get; }

	public string? Path => Variables.TryGetValue("PATH", out string? value) ? value : null;

	private static VisualStudioEnvironment? Capture()
	{
		if (!OperatingSystem.IsWindows()) return null;

		string programFiles = Environment.GetEnvironmentVariable("ProgramFiles(x86)") ?? Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
		string vswhere = System.IO.Path.Combine(programFiles, "Microsoft Visual Studio", "Installer", "vswhere.exe");
		if (!File.Exists(vswhere)) return null;

		string? installationPath = RunAndRead(vswhere,
			"-latest -prerelease -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath")
			?.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
		if (string.IsNullOrEmpty(installationPath)) return null;

		string script = System.IO.Path.Combine(installationPath, "VC", "Auxiliary", "Build", "vcvars64.bat");
		if (!File.Exists(script)) return null;

		// run the setup script and dump the environment it leaves behind
		string? dump = RunAndRead(Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe", "/d /s /c \"\"" + script + "\" >nul 2>&1 && set\"");
		if (dump == null) return null;

		var variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (string line in dump.Split('\n'))
		{
			int separator = line.IndexOf('=');
			if (separator > 0) variables[line[..separator]] = line[(separator + 1)..].TrimEnd('\r');
		}
		return variables.ContainsKey("VCINSTALLDIR") || variables.ContainsKey("VCToolsInstallDir")
			? new VisualStudioEnvironment(installationPath, variables)
			: null;
	}

	private static string? RunAndRead(string fileName, string arguments)
	{
		try
		{
			using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(fileName, arguments)
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true
			});
			if (process == null) return null;
			string output = process.StandardOutput.ReadToEnd();
			process.WaitForExit();
			return process.ExitCode == 0 ? output : null;
		}
		catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or IOException)
		{
			return null;
		}
	}
}

/// <summary>Microsoft Visual C++. MSVC has no strict C89 mode that works with its own headers, so sources are compiled as C (/TC).</summary>
internal sealed class MsvcToolchain : CToolchain
{
	/// <summary>
	/// cl silently compiles a function without any optimization once it is larger than some limit (warning C4883,
	/// which is off by default). Generated functions get that large where the program asks for a lot of inlining,
	/// and unoptimized they are slower by an order of magnitude and need a stack frame of hundreds of kilobytes.
	/// This option of the code generator lifts the limit.
	/// </summary>
	internal const string OptimizeHugeFunctions = "/d2OptimizeHugeFunctions";

	/// <summary>
	/// Every function is a section of its own in an object file (that is what lets the linker drop the unused ones),
	/// and the plain object file format has room for 65279 of them: a large program in a single .c file has more
	/// (error C1128). This option selects the format without that limit, which every linker since Visual C++ 2005 reads.
	/// </summary>
	internal const string BigObjects = "/bigobj";

	public override CCompiler Compiler => CCompiler.Msvc;

	public override bool IsAvailable(out string problem)
	{
		problem = "";
		if (!OperatingSystem.IsWindows())
		{
			problem = "MSVC is only available on Windows";
			return false;
		}

		var environment = VisualStudioEnvironment.Current;
		if (environment == null || FindOnPath("cl", environment.Path) == null)
		{
			problem = "Visual Studio with the 'Desktop development with C++' workload was not found";
			return false;
		}
		return true;
	}

	public override CBuildResult Build(CBuildRequest request)
	{
		if (!IsAvailable(out string problem)) return new CBuildResult(false, null, problem);

		var environment = VisualStudioEnvironment.Current!;
		string compiler = FindOnPath("cl", environment.Path)!;
		var output = new StringBuilder();
		var objects = new List<string>();

		string optimization = request.Configuration == CBuildConfiguration.Release ? "/O2 /DNDEBUG" : "/Od /Zi /FS";
		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);

		// ---- third party ----
		foreach (var thirdParty in request.ThirdParty)
		{
			string? directory = GetThirdPartyObjects(thirdParty, optimization, ".obj", out string thirdPartyOutput, cache =>
			{
				string responseFile = WriteResponseFile(Path.Combine(cache, "sources.rsp"), thirdParty.Sources);
				string arguments = "/nologo /c /MP /W0 " + optimization + Options(thirdParty.IncludeDirectoriesFor(Compiler), thirdParty.DefinesFor(Compiler))
					+ " /Fo\"" + cache + "\\\\\" /Fd\"" + Path.Combine(cache, "thirdparty.pdb") + "\" @\"" + responseFile + "\"";
				var (exitCode, text) = Run(compiler, arguments, cache, environment.Variables);
				return new CBuildResult(exitCode == 0, null, text);
			});
			output.Append(FilterCompilerOutput(thirdPartyOutput, thirdParty.Sources));
			if (directory == null) return new CBuildResult(false, null, output.ToString());
			objects.AddRange(thirdParty.Sources.Select(source => Path.Combine(directory, Path.GetFileNameWithoutExtension(source) + ".obj")));
		}

		// ---- generated code ----
		{
			string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, "sources.rsp"), request.Sources);
			// C4723 (potential divide by 0) is switched off: managed floating point division by zero is well defined
			var includeDirectories = request.IncludeDirectories.Concat(request.ThirdParty.SelectMany(thirdParty => thirdParty.PublicIncludeDirectories));
			// MSVC has no C89 or C99 switch: C89 is its default C, and /std:c11 is the first that includes C99.
			string standard = request.CStandard == CLanguageStandard.C99 ? " /std:c11" : "";
			string arguments = "/nologo /c /TC /MP /W3 /wd4723 /D_CRT_SECURE_NO_WARNINGS" + standard + " " + BigObjects + " " + optimization
				+ (request.Configuration == CBuildConfiguration.Release ? " " + OptimizeHugeFunctions : "")
				+ SimdOptions(request.Simd) + Options(includeDirectories, request.Defines)
				+ " /Fo\"" + request.ObjectDirectory + "\\\\\" /Fd\"" + Path.Combine(request.ObjectDirectory, request.Name + ".pdb") + "\" @\"" + responseFile + "\"";
			var (exitCode, text) = Run(compiler, arguments, request.ObjectDirectory, environment.Variables);
			output.Append(FilterCompilerOutput(text, request.Sources));
			if (exitCode != 0) return new CBuildResult(false, null, output.ToString());
			objects.AddRange(request.Sources.Select(source => Path.Combine(request.ObjectDirectory, Path.GetFileNameWithoutExtension(source) + ".obj")));
		}

		// ---- link ----
		{
			string executable = Path.Combine(request.OutputDirectory, request.Name + ".exe");
			string responseFile = WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"), objects);
			string arguments = "/nologo " + (request.Configuration == CBuildConfiguration.Release ? "" : "/Zi ") + "/Fe\"" + executable + "\" @\"" + responseFile + "\""
				+ string.Concat(request.Libraries.Select(library => " \"" + library + "\""))
				+ " /link /INCREMENTAL:NO" + (request.Configuration == CBuildConfiguration.Release ? " /OPT:REF /OPT:ICF" : " /DEBUG");
			var (exitCode, text) = Run(compiler, arguments, request.ObjectDirectory, environment.Variables);
			output.Append(text);
			return new CBuildResult(exitCode == 0, exitCode == 0 ? executable : null, output.ToString());
		}
	}

	public override CBuildResult BuildStaticLibrary(CStaticLibraryRequest request)
	{
		if (!IsAvailable(out string problem)) return new CBuildResult(false, null, problem);

		var environment = VisualStudioEnvironment.Current!;
		string compiler = FindOnPath("cl", environment.Path)!;
		string? librarian = FindOnPath("lib", environment.Path);
		if (librarian == null) return new CBuildResult(false, null, "lib.exe of Visual Studio was not found");

		Directory.CreateDirectory(request.ObjectDirectory);
		Directory.CreateDirectory(request.OutputDirectory);
		var output = new StringBuilder();

		// the C runtime library is the one programs are linked with: the default of cl, as for generated code
		string sources = WriteResponseFile(Path.Combine(request.ObjectDirectory, "sources.rsp"), request.Sources);
		var (compileExit, compileText) = Run(compiler, "/nologo /c /TC /MP /W3 /O2 /DNDEBUG" + Options([], request.Defines)
			+ " /Fo\"" + request.ObjectDirectory + "\\\\\" @\"" + sources + "\"", request.ObjectDirectory, environment.Variables);
		output.Append(FilterCompilerOutput(compileText, request.Sources));
		if (compileExit != 0) return new CBuildResult(false, null, output.ToString());

		string library = Path.Combine(request.OutputDirectory, request.Name + ".lib");
		string objects = WriteResponseFile(Path.Combine(request.ObjectDirectory, "objects.rsp"),
			request.Sources.Select(source => Path.Combine(request.ObjectDirectory, Path.GetFileNameWithoutExtension(source) + ".obj")));
		var (exitCode, text) = Run(librarian, "/NOLOGO /OUT:\"" + library + "\" @\"" + objects + "\"", request.ObjectDirectory, environment.Variables);
		output.Append(text);
		return new CBuildResult(exitCode == 0, exitCode == 0 ? library : null, output.ToString());
	}

	/// <summary>
	/// cl compiles every intrinsic regardless of options. /arch only decides what ordinary code may use, and with
	/// AVX it makes the 128 bit intrinsics use the VEX encoding too, which avoids the cost of mixing encodings.
	/// </summary>
	private static string SimdOptions(SimdDescription simd)
	{
		if (simd.IsSupported(InstructionSet.Avx512F)) return " /arch:AVX512";
		if (simd.IsSupported(InstructionSet.Avx2)) return " /arch:AVX2";
		if (simd.IsSupported(InstructionSet.Avx)) return " /arch:AVX";
		return "";
	}

	private static string Options(IEnumerable<string> includeDirectories, IEnumerable<string> defines)
	{
		var builder = new StringBuilder();
		foreach (string directory in includeDirectories) builder.Append(" /I\"").Append(directory.TrimEnd('\\', '/')).Append('"');
		foreach (string define in defines) builder.Append(" /D").Append(define);
		return builder.ToString();
	}

	/// <summary>cl prints the name of every file it compiles; drop those lines so only diagnostics remain.</summary>
	private static string FilterCompilerOutput(string text, IEnumerable<string> sources)
	{
		var fileNames = new HashSet<string>(sources.Select(Path.GetFileName)!, StringComparer.OrdinalIgnoreCase);
		var builder = new StringBuilder();
		foreach (string line in text.Split('\n'))
		{
			string trimmed = line.Trim();
			if (trimmed.Length == 0 || fileNames.Contains(trimmed) || trimmed == "Generating Code..." || trimmed == "Compiling...") continue;
			builder.AppendLine(trimmed);
		}
		return builder.ToString();
	}
}
