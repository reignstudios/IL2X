using System.Globalization;
using System.Text;
using IL2X.Core.Analysis;
using IL2X.Core.Interop;
using IL2X.Core.Toolchains;
using IL2X.Core.TypeSystem;
using IL2X.Emitter.LLVM.Toolchains;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// Generates LLVM IR for a compiled program and builds it: one module of IR (.ll, as text) for each type, the
/// C files of the runtime, and the two C files that connect them (<see cref="LlvmBridge"/> for the calls of
/// native code, <see cref="LlvmRuntime"/> for the check that IR and runtime fit).
///
/// The semantics are those of the C target, and so is the runtime: the same collector, the same exceptions,
/// the same object layout. What differs is who writes the machine code of the program: here LLVM gets it as
/// IR, with nothing of C in between.
/// </summary>
public sealed partial class LlvmEmitter : IEmitter
{
	private const string ArraysModuleName = "il2x_arrays";
	private const string VoidModuleName = "il2x_void";
	private const string GenericsModuleName = "il2x_generics";
	private const string MainModuleName = "il2x_main";

	private LlvmEmitState state = null!;
	private LlvmTargetDescription target = null!;
	private readonly List<LlvmModule> modules = [];

	public EmitResult Emit(EmitContext context)
	{
		target = context.Target as LlvmTargetDescription
			?? throw new ArgumentException($"The LLVM emitter needs a {nameof(LlvmTargetDescription)}", nameof(context));
		state = new LlvmEmitState(context.Program, target, context.Diagnostics);

		var result = new EmitResult { TargetName = target.TargetName, Simd = context.Simd, OutputDirectory = context.OutputDirectory };


		// ---- generate ----
		try
		{
			GenerateModules();

			// precise roots: the functions that wait for the whole program to be known
			foreach (var write in state.DeferredFunctions) write();
		}
		catch (CompilationException exception)
		{
			context.Diagnostics.Error(exception.Message);
		}
		if (context.Diagnostics.HasErrors) return result;

		// ---- write ----
		string sourceDirectory = Path.Combine(context.OutputDirectory, "src");
		Directory.CreateDirectory(sourceDirectory);
		foreach (string stale in Directory.EnumerateFiles(sourceDirectory).Where(file => Path.GetExtension(file) is ".ll" or ".c" or ".h" || Path.GetFileName(file) == BuildSettingsFile.FileName)) File.Delete(stale);

		var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		string processor = LlvmSimd.Processor(context.Simd, target.Architecture, target.Platform.IsMacOs, target.ForWindows, target.ProcessorOfClang);
		string moduleFlags = LlvmSimd.ModuleFlags(target.Architecture);
		foreach (var module in modules)
		{
			if (!files.TryAdd(module.Name + ".ll", module.Write(processor, moduleFlags))) throw new CompilationException($"Internal error: two modules are named '{module.Name}'");
		}
		if (state.Bridge.IsUsed) files.Add(LlvmBridge.FileName, state.Bridge.Generate());
		files.Add(LlvmRuntime.LayoutCheckFile, state.Runtime.GenerateLayoutCheck());
		AddRuntimeFiles(files);
		// the header of a library: what a host calls of it, the same file whichever target wrote the library
		if (target.IsLibrary) files.Add(LibraryHeader.FileName, LibraryHeader.Text(LlvmNames.Sanitize(state.Program.Name), state.Program.Exports.Count != 0));

		foreach (var file in files.OrderBy(file => file.Key, StringComparer.Ordinal))
		{
			File.WriteAllText(Path.Combine(sourceDirectory, file.Key), file.Value);
			result.GeneratedFiles.Add(Path.Combine("src", file.Key));
		}

		// files the program reads at run time; a build copies them next to the executable
		var data = WriteDataFiles(context.OutputDirectory, result);

		result.Success = true;
		if (target.SourceOnly)
		{
			// what a build of IL2X does with this code, for whoever builds it with tools of their own
			WriteBuildSettings(context, sourceDirectory, files.Keys, data);
			result.GeneratedFiles.Add(Path.Combine("src", BuildSettingsFile.FileName));
			return result;
		}

		// ---- build ----
		var toolchain = new LlvmToolchain();
		if (!toolchain.IsAvailable(out string problem))
		{
			context.Diagnostics.Error($"Cannot build with {toolchain.Name}: {problem}");
			result.Success = false;
			return result;
		}

		var request = CreateBuildRequest(context, sourceDirectory, Path.Combine(context.OutputDirectory, "obj"), Path.Combine(context.OutputDirectory, "bin"), files.Keys, Path.GetFullPath);
		foreach (string library in target.NativeLibraries.Select(Path.GetFullPath))
		{
			// the linker would name the file too, among the messages for every function the library was to define
			if (!File.Exists(library))
			{
				context.Diagnostics.Error($"The native library was not found: {library}");
				result.Success = false;
				return result;
			}
		}


		// --jit: the package is made of the object files, and the executable is linked of the loader and what
		// the loader has to know of the program, not of the program
		var package = new List<string>();
		if (target.Jit)
		{
			request.LinkedInstead = objects =>
			{
				try
				{
					var (packageFiles, linkArguments) = LlvmJitPackage.Write(request.Name, request.OutputDirectory, request.ObjectDirectory, objects, request.Libraries, request.OptimizationLevel);
					package.AddRange(packageFiles);
					return (true, linkArguments);
				}
				catch (Exception exception) when (exception is CompilationException or IOException or UnauthorizedAccessException or DllNotFoundException or BadImageFormatException)
				{
					return (false, $"The package of --jit could not be written: {exception.Message}");
				}
			};
		}

		var build = toolchain.Build(request);
		// and the confirmed bugs of the LLVM of the run that this build can meet
		foreach (var issue in target.KnownIssues()) context.Diagnostics.SummaryWarning(issue.Text);
		if (build.Success)
		{
			CopyDataFiles(data, Path.GetDirectoryName(build.ExecutablePath!)!);
			if (target.IsLibrary)
			{
				// the header a host includes lies next to the library it is linked with
				string header = Path.Combine(Path.GetDirectoryName(build.ExecutablePath!)!, LibraryHeader.FileName);
				File.Copy(Path.Combine(sourceDirectory, LibraryHeader.FileName), header, overwrite: true);
				result.Library = new BuiltLibrary(toolchain.Name, build.ExecutablePath!, header, build.HostLibraries)
				{
					Dynamic = target.Output == OutputKind.DynamicLibrary,
					ImportLibrary = build.ImportLibrary
				};
				if (data.Count != 0)
				{
					context.Diagnostics.Info("The data files of the program were written next to the library. The program looks for them next to the executable it runs in, which is the host application.");
				}
			}
			else result.Executable = new BuiltExecutable(toolchain.Name, build.ExecutablePath!);
			result.PackageFiles.AddRange(package);
			string warnings = build.Output.Trim();
			if (warnings.Length != 0) context.Diagnostics.Warning($"{toolchain.Name} reported:\n{warnings}");
		}
		else
		{
			string output = build.Output.Trim();
			context.Diagnostics.Error($"Building with {toolchain.Name} failed:\n{output}");
			foreach (string missing in DirectImportErrors.DescribeMissing(state.DirectImports, output)) context.Diagnostics.Error(missing);
			result.Success = false;
		}
		return result;
	}

	/// <summary>
	/// The request a build is made with: what the toolchain compiles and links, and with which settings.
	/// <paramref name="path"/> makes the path of a file the user named (--source, --include-dir,
	/// --native-library) what the request holds: the full path in a build, and one relative to the code in
	/// the file with the build settings (<see cref="WriteBuildSettings"/>), which describes this request.
	/// </summary>
	private LlvmBuildRequest CreateBuildRequest(EmitContext context, string sourceDirectory, string objectDirectory, string outputDirectory, IEnumerable<string> files, Func<string, string> path)
	{
		var request = new LlvmBuildRequest
		{
			Name = LlvmNames.Sanitize(state.Program.Name),
			SourceDirectory = sourceDirectory,
			ObjectDirectory = objectDirectory,
			OutputDirectory = outputDirectory,
			DebugInformation = target.DebugInformation,
			CStandard = target.Platform.CStandard,
			SimdOptions = LlvmSimd.ClangOptions(context.Simd, target.Platform.IsMacOs),
			Architecture = target.Architecture,
			Platform = target.Platform,
			OptimizationLevel = target.OptimizationLevel,
			Threads = state.Threads,
			Output = target.Output
		};
		if (target.Output == OutputKind.DynamicLibrary) request.Shown.AddRange(ShownNames());
		request.Modules.AddRange(files.Where(file => file.EndsWith(".ll", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(file => Path.Combine(sourceDirectory, file)));
		request.Sources.AddRange(files.Where(file => file.EndsWith(".c", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Select(file => Path.Combine(sourceDirectory, file)));
		request.Sources.AddRange(target.AdditionalSourceFiles.Select(path));
		request.IncludeDirectories.AddRange(target.IncludeDirectories.Select(path));
		request.Defines.AddRange(Defines());
		request.Libraries.AddRange(target.Libraries);
		request.Libraries.AddRange(target.NativeLibraries.Select(path));
		return request;
	}

	private void GenerateModules()
	{
		var program = state.Program;
		var diagnostics = state.Diagnostics;

		var typeEmitter = new LlvmTypeEmitter(state);
		foreach (var type in program.UsedTypes)
		{
			if (type.Definition == null || type.Kind == ResolvedTypeKind.Void) continue;
			var module = typeEmitter.Emit(type);
			if (!module.IsEmpty) modules.Add(module);
		}

		// ---- runtime descriptions of array types ----
		var arrayTypes = program.UsedTypes.Where(type => type.IsArray && type.RequiresRuntimeType).ToList();
		if (arrayTypes.Count != 0)
		{
			var arrays = new LlvmModule(ArraysModuleName);
			foreach (var arrayType in arrayTypes) EmitRuntimeType(typeEmitter, arrays, arrayType);
			modules.Add(arrays);
		}

		// ---- typeof(void): the one type without values a program can have a runtime description of ----
		var voidType = state.Types.Void;
		if (voidType.RequiresRuntimeType)
		{
			var module = new LlvmModule(VoidModuleName);
			EmitRuntimeType(typeEmitter, module, voidType);
			modules.Add(module);
		}

		// ---- the generic types without type arguments the program names (typeof(List<>)) ----
		var definitions = program.UsedTypes.Where(type => type.IsGenericDefinition && type.RequiresRuntimeType).ToList();
		if (definitions.Count != 0 || state.DescribesGenerics)
		{
			var generics = new LlvmModule(GenericsModuleName);
			foreach (var definition in definitions) EmitRuntimeType(typeEmitter, generics, definition);
			if (state.DescribesGenerics) GenerateGenericTable(generics);
			modules.Add(generics);
		}

		GenerateTables();
		modules.Add(GenerateMain());

		// ---- string table: last, when every literal is known ----
		if (state.Strings.IsUsed) modules.Add(state.Strings.Emit());
	}

	private void EmitRuntimeType(LlvmTypeEmitter typeEmitter, LlvmModule module, ResolvedType type)
	{
		try
		{
			typeEmitter.EmitRuntimeType(module, type);
		}
		catch (CompilationException exception)
		{
			state.Diagnostics.Error(exception.Message, type.FullName);
		}
	}

	// ---- the entry point ----

	/// <summary>
	/// The entry point of the executable: starts the runtime, registers static fields as GC roots and calls the managed Main.
	/// In a library (<c>--output-type library</c>) it is not main: the same code is what IL2X_Main and, on
	/// Windows, IL2X_MainW run, which a host application calls (<see cref="LibraryHeader"/>).
	/// </summary>
	private LlvmModule GenerateMain()
	{
		var program = state.Program;
		var names = state.Names;
		var runtime = state.Runtime;
		var entryPoint = program.EntryPoint;
		var module = new LlvmModule(MainModuleName);
		var code = new StringBuilder();
		int nextValue = 0, nextLabel = 0;

		string NewValue() => "%v" + (nextValue++).ToString(CultureInfo.InvariantCulture);
		void Line(string text) => code.Append("  ").Append(text).Append('\n');

		bool returnsValue = entryPoint.ReturnType.Kind != ResolvedTypeKind.Void;
		bool takesArguments = entryPoint.ParameterTypes.Count != 0;

		// Which form the texts of the arguments have: the system says in an executable (UTF-16 on Windows), and
		// the host of a library says with the function it calls, on every system.
		bool library = target.IsLibrary;
		string utf16Type = state.ValueType(state.Types.Boolean);
		string utf16 = library ? "%utf16" : target.ForWindows ? "1" : "0";

		Line("call void " + runtime.Function(module, "il2x_runtime_init") + "()");

		// where each thread static field lies in the block of a thread: fixed before any code of the program runs
		foreach (var field in ThreadStaticFields())
		{
			string offset = NewValue();
			Line(offset + " = call i64 " + runtime.Function(module, "il2x_thread_static_add") + "(i64 "
				+ state.Layout.SizeOf(field.FieldType).ToString(CultureInfo.InvariantCulture) + ")");
			Line("store i64 " + offset + ", ptr " + state.ThreadStaticOffset(module, field) + ", align 8");
		}

		// Environment.GetCommandLineArgs reads the arguments later: kept in a program that calls it.
		// The arguments are texts of UTF-16 on Windows (wmain); IL2X.Runtime.Startup converts either form.
		var startupType = state.Types.GetCoreType("IL2X.Runtime", "Startup");
		if (startupType.FindField("s_arguments") is { IsUsed: true } argumentsField
			&& startupType.FindField("s_argumentCount") is { } argumentCountField
			&& startupType.FindField("s_argumentsUtf16") is { } argumentsUtf16Field)
		{
			StoreStatic(argumentCountField, "%argc", "i32");
			StoreStatic(argumentsField, "%argv", "ptr");
			StoreStatic(argumentsUtf16Field, utf16, state.ValueType(argumentsUtf16Field.FieldType));
		}

		// Thread.GetApartmentState of the main thread reads what Main declares
		if (startupType.FindField("s_mainSingleThreaded") is { IsUsed: true } singleThreadedField
			&& entryPoint.Definition.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "System.STAThreadAttribute"))
		{
			StoreStatic(singleThreadedField, "1", state.ValueType(singleThreadedField.FieldType));
		}

		// a collector that collects on every allocation also checks what it took for the end of this stack
		// (IL2X_GC_ENTRY_FRAME_CHECK of il2x_gc.h): a local of this function has to lie below it
		if (state.PortableGc && target.GcStress && !state.PreciseRoots)
		{
			Line("%entrylocal = alloca i8, align 1");
			Line("store volatile i8 0, ptr %entrylocal, align 1");
			Line("call void " + runtime.Function(module, "il2x_gc_stress_check_entry_frame") + "(ptr %entrylocal)");
		}

		// The message of an exception for the report of an unhandled one: read from the fields, no managed code runs.
		var exceptionType = state.Types.Exception;
		var stringType = state.Types.String;
		if (exceptionType.IsUsed && stringType.IsUsed
			&& exceptionType.FindField("_message") is { IsStatic: false } messageField && messageField.FieldType == stringType
			&& stringType.FindField("_length") is { } lengthField && stringType.FindField("_firstChar") is { } firstCharField)
		{
			string function = EmitExceptionMessage(module, messageField, lengthField, firstCharField);
			Line("store ptr " + function + ", ptr " + runtime.Global(module, "il2x_exception_message") + ", align 8");
		}

		// Constant data of static fields of primitive types: copied as the bytes are in the assembly, which is
		// the memory of the value on a little endian machine.
		foreach (var type in program.UsedTypes)
		{
			if (type.Definition == null) continue;
			foreach (var field in type.StaticFields)
			{
				// a field of a struct type starts with its data (LlvmTypeEmitter)
				if (!field.IsUsed || field.IsThreadStatic || field.InitialValue is not { } data || field.FieldType.Kind == ResolvedTypeKind.Struct) continue;
				string constant = module.NewPrivateName("data");
				module.Globals.Append(constant).Append(" = private unnamed_addr constant ").Append(LlvmMethodEmitter.ByteArray(data)).Append(", align 8\n");
				int size = Math.Min(state.Layout.SizeOf(field.FieldType), data.Length);
				Line("call void " + runtime.Function(module, "llvm.memcpy.p0.p0.i64") + "(ptr " + state.StaticField(module, field) + ", ptr " + constant
					+ ", i64 " + size.ToString(CultureInfo.InvariantCulture) + ", i1 false)");
			}
		}

		// collectors that do not scan the data segment on their own learn about static fields here
		foreach (var type in program.UsedTypes)
		{
			if (type.Definition == null) continue;
			foreach (var field in type.StaticFields)
			{
				if (!field.IsUsed || !field.FieldType.ContainsReferences || field.IsThreadStatic) continue;
				string variable = state.StaticField(module, field);
				Line("call void " + runtime.Function(module, "il2x_gc_add_roots") + "(ptr " + variable + ", ptr getelementptr (i8, ptr " + variable + ", i64 "
					+ state.Layout.SizeOf(field.FieldType).ToString(CultureInfo.InvariantCulture) + "))");
			}
		}

		// module initializers run before any other code of their assembly
		foreach (var initialized in program.ModuleInitializers) EnsureStaticInit(initialized);

		// who runs finalizers is set before the program can create an object with one
		if (program.FinalizerStarter is { } finalizerStarter) EnsureStaticInit(finalizerStarter);

		// how an object is asked which interfaces it can be used through is set before the program can create one
		if (program.DynamicCastStarter is { } dynamicCastStarter) EnsureStaticInit(dynamicCastStarter);

		// what is done for a thread native code started when it ends is set before native code can call the program
		if (program.NativeThreadStarter is { } nativeThreadStarter) EnsureStaticInit(nativeThreadStarter);

		// nothing calls into the type of Main first, so its static constructor is triggered here
		var entryType = entryPoint.DeclaringType;
		if (entryType.StaticConstructor is { IsReachable: true } && !entryType.IsBeforeFieldInit) EnsureStaticInit(entryType);

		string arguments = "";
		if (takesArguments)
		{
			var create = program.CreateArguments!;
			string created = NewValue();
			Line(created + " = call ptr " + state.Function(module, create) + "(i32 %argc, ptr %argv, " + state.ValueType(create.ParameterTypes[2])
				+ state.Calls.Extension(create.ParameterTypes[2]) + " " + utf16 + ")");
			arguments = "ptr " + created;
		}

		string result = "0";
		if (returnsValue)
		{
			if (state.ValueType(entryPoint.ReturnType) != "i32") throw new CompilationException($"The entry point must return int or nothing: {entryPoint.FullName}");
			result = NewValue();
			Line(result + " = call i32 " + state.Function(module, entryPoint) + "(" + arguments + ")");
		}
		else
		{
			Line("call void " + state.Function(module, entryPoint) + "(" + arguments + ")");
		}
		Line("call void " + runtime.Function(module, "il2x_runtime_shutdown") + "()");

		// A Main that returns nothing ends the program with Environment.ExitCode, in a program that uses it
		if (!returnsValue && state.Types.GetCoreType("System", "Environment").FindField("s_exitCode") is { IsUsed: true } exitCodeField)
		{
			if (state.ValueType(exitCodeField.FieldType) != "i32") throw new CompilationException("System.Environment.s_exitCode must be an int");
			result = NewValue();
			Line(result + " = load i32, ptr " + state.StaticField(module, exitCodeField) + ", align 4");
		}
		Line("ret i32 " + result);

		const string run = "il2x_main_run";
		module.Define(run);
		module.Functions.Append("\n; What the entry point does: starts the runtime and calls Main.\n");
		module.Functions.Append("define internal ").Append(state.Calls.Int32Result).Append(" @").Append(run).Append("(i32 %argc, ptr %argv")
			.Append(library ? ", " + utf16Type + " %utf16" : "").Append(") #0 {\nentry:\n").Append(code).Append("}\n");

		if (library)
		{
			if (state.ValueType(startupType.FindField("s_argumentsUtf16")?.FieldType ?? state.Types.Boolean) != utf16Type
				|| (takesArguments && state.ValueType(program.CreateArguments!.ParameterTypes[2]) != utf16Type))
			{
				throw new CompilationException("Internal error: what says that the arguments are texts of UTF-16 is not a bool in IL2X.Runtime.Startup");
			}

			// A library has no main. Its host says with the function it calls which form its texts have, and
			// Startup converts either form on every system, so the function of UTF-8 is there on Windows too.
			Entry("IL2X_Main", "What a host application calls to run the program (" + LibraryHeader.FileName + "). The arguments are texts of UTF-8.", utf16Type + " 0");
			if (target.ForWindows) Entry("IL2X_MainW", "The same with texts of UTF-16.", utf16Type + " 1");

			// It writes one number and nothing else: no lock, no code of the program, no call of the runtime.
			// So it is right from any thread at any time, before the runtime has started and after it has ended.
			// The store is volatile as the variable is in C (il2x_shutdown.h): it is never left out or moved.
			const string shutdown = "IL2X_Shutdown";
			module.Define(shutdown);
			module.Functions.Append("\n; What a host application calls to ask the program to end: Environment.HasShutdownStarted reads the request.\n");
			module.Functions.Append("define void @").Append(shutdown).Append("() #0 {\nentry:\n");
			module.Functions.Append("  store volatile i32 1, ptr ").Append(runtime.Global(module, LlvmRuntime.ShutdownRequest)).Append(", align 4\n  ret void\n}\n");
			return module;
		}

		Entry(target.ForWindows ? "wmain" : "main", "The entry point of the executable. The arguments are texts of " + (target.ForWindows ? "UTF-16" : "UTF-8") + ".", null);
		return module;

		// an exception that nothing of the program catches arrives here, when its finally blocks have run
		void Entry(string entryName, string comment, string? form)
		{
			module.Define(entryName);
			module.Functions.Append("\n; ").Append(comment).Append('\n');
			module.Functions.Append("define ").Append(state.Calls.Int32Result).Append(" @").Append(entryName).Append("(i32 %argc, ptr %argv) #0 ").Append(state.Personality(module)).Append(" {\nentry:\n");
			module.Functions.Append("  %result = invoke i32 @").Append(run).Append("(i32 %argc, ptr %argv").Append(form != null ? ", " + form : "").Append(")\n          to label %done unwind label %unhandled\n");
			module.Functions.Append("done:\n  ret i32 %result\n");
			module.Functions.Append(state.CatchAll(module, "unhandled"));
			module.Functions.Append("  call void ").Append(runtime.Function(module, "il2x_unwind_unhandled")).Append("() #1\n  unreachable\n}\n");
		}

		void StoreStatic(ResolvedField field, string value, string valueType)
		{
			string fieldType = state.ValueType(field.FieldType);
			if (fieldType != valueType) throw new CompilationException($"{field.FullName} must be of the type the entry point gives it ({valueType})");
			Line("store " + valueType + " " + value + ", ptr " + state.StaticField(module, field) + ", align " + state.Layout.AlignOf(field.FieldType).ToString(CultureInfo.InvariantCulture));
		}

		void EnsureStaticInit(ResolvedType type)
		{
			string id = (nextLabel++).ToString(CultureInfo.InvariantCulture);
			string flag = NewValue(), ran = NewValue();
			string address = state.StaticInitFlag(module, type);
			Line(flag + (state.Threads ? " = load atomic i8, ptr " + address + " acquire, align 1" : " = load i8, ptr " + address + ", align 1"));
			Line(ran + " = icmp ne i8 " + flag + ", 0");
			Line("br i1 " + ran + ", label %done" + id + ", label %run" + id);
			code.Append("run").Append(id).Append(":\n");
			Line("call void " + state.StaticInitFunction(module, type) + "()");
			Line("br label %done" + id);
			code.Append("done").Append(id).Append(":\n");
		}
	}

	/// <summary>
	/// The function the runtime asks for the message of an exception nobody caught. Returns its name as the
	/// operand of a store.
	/// </summary>
	private string EmitExceptionMessage(LlvmModule module, ResolvedField messageField, ResolvedField lengthField, ResolvedField firstCharField)
	{
		const string name = "il2x_main_exception_message";
		static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

		var code = module.Functions;
		module.Define(name);
		code.Append("\n; The message of an exception, for the report of one that nobody caught.\n");
		code.Append("define internal ptr @").Append(name).Append("(ptr %exception, ptr %length) #0 {\n");
		code.Append("entry:\n");
		// IL can throw objects of any class
		code.Append("  %instance = call ptr ").Append(state.Runtime.Function(module, "il2x_is_instance_of_class")).Append("(ptr %exception, ptr ")
			.Append(state.TypeInfo(module, state.Types.Exception)).Append(")\n");
		code.Append("  %isException = icmp ne ptr %instance, null\n");
		code.Append("  br i1 %isException, label %read, label %none\n");
		code.Append("read:\n");
		code.Append("  %message.address = getelementptr i8, ptr %exception, i64 ").Append(Number(state.Layout.FieldOffset(messageField))).Append('\n');
		code.Append("  %message = load ptr, ptr %message.address, align 8\n");
		code.Append("  %hasMessage = icmp ne ptr %message, null\n");
		code.Append("  br i1 %hasMessage, label %found, label %none\n");
		code.Append("found:\n");
		code.Append("  %count.address = getelementptr i8, ptr %message, i64 ").Append(Number(state.Layout.FieldOffset(lengthField))).Append('\n');
		code.Append("  %count = load i32, ptr %count.address, align 4\n");
		code.Append("  store i32 %count, ptr %length, align 4\n");
		code.Append("  %characters = getelementptr i8, ptr %message, i64 ").Append(Number(state.Layout.FieldOffset(firstCharField))).Append('\n');
		code.Append("  ret ptr %characters\n");
		code.Append("none:\n");
		code.Append("  ret ptr null\n");
		code.Append("}\n");
		return "@" + name;
	}

	// ---- the runtime ----

	/// <summary>
	/// The files of the runtime the program is built with: the core of it, the collector, and the parts the
	/// native functions the program calls are declared in.
	/// </summary>
	private void AddRuntimeFiles(Dictionary<string, string> files)
	{
		var needed = new List<string>
		{
			LlvmRuntimeFiles.PlatformHeader, LlvmRuntimeFiles.GCHeader, LlvmRuntimeFiles.RuntimeHeader, LlvmRuntimeFiles.RuntimeSource,
			LlvmRuntimeFiles.GCSource(target.GarbageCollector)
		};
		if (state.PortableGc) needed.Add(LlvmRuntimeFiles.PortableGCHeader);

		var headers = state.Bridge.Headers.Concat(state.Runtime.Headers).Distinct().ToList();

		// Native code that started a thread and called the program on it can say when that thread ends
		// (il2x_thread_detach). Native code that is linked into the program may refer to that function
		// whether the program can be called or not.
		if (!headers.Contains(LlvmRuntimeFiles.NativeThreadHeader)
			&& (target.NativeLibraries.Count != 0 || target.AdditionalSourceFiles.Count != 0 || target.Libraries.Count != 0
				|| state.Program.Methods.Any(method => method.GetNativeExtern(NativeTarget.C)?.Name == LlvmRuntimeFiles.CallbackEnterNativeName)))
		{
			headers.Add(LlvmRuntimeFiles.NativeThreadHeader);
		}

		foreach (string header in headers)
		{
			if (!LlvmRuntimeFiles.Exists(header)) continue;
			needed.Add(header);
			string source = Path.ChangeExtension(header, ".c");
			if (LlvmRuntimeFiles.Exists(source)) needed.Add(source);
		}

		// A runtime file can include headers of other parts of the runtime for their types. Those headers come
		// along; the code behind them only when the program itself uses it. The header of the PortableGC is
		// named by il2x_runtime.h behind #if IL2X_PORTABLE_GC, and only belongs to programs with that collector.
		for (int i = 0; i < needed.Count; i++)
		{
			foreach (string included in LlvmRuntimeFiles.RuntimeIncludes(needed[i]))
			{
				if (included == LlvmRuntimeFiles.PortableGCHeader && !state.PortableGc) continue;
				// named behind #if IL2X_THREADS (il2x_finalizer.c): no part of a program that is built without threads
				if (included == LlvmRuntimeFiles.ThreadHeader && !state.Threads) continue;
				if (!needed.Contains(included) && LlvmRuntimeFiles.Exists(included)) needed.Add(included);
			}
		}

		foreach (string file in needed.Distinct()) files[file] = LlvmRuntimeFiles.Read(file);
	}

	/// <summary>
	/// The names a dynamic library shows its host, and nothing else of it is visible: the entry points every
	/// library has, the exported methods, and with those il2x_thread_detach of the runtime, which a thread of
	/// the host that has called the program says with that it ends (il2x_native_thread.h). The linker is given
	/// the list (<see cref="LlvmToolchain"/>), so no symbol of the IR or of the runtime carries a mark for it.
	/// </summary>
	private List<string> ShownNames()
	{
		var names = new List<string> { "IL2X_Main" };
		if (target.ForWindows) names.Add("IL2X_MainW");
		names.Add("IL2X_Shutdown");
		names.AddRange(state.Program.Exports.Select(export => export.Name));
		if (state.Program.Exports.Count != 0) names.Add("il2x_thread_detach");
		return names;
	}

	/// <summary>The thread static fields of the program, in the order of its types.</summary>
	private IEnumerable<ResolvedField> ThreadStaticFields()
	{
		return state.Program.UsedTypes.Where(type => type.Definition != null)
			.SelectMany(type => type.StaticFields.Where(field => field.IsUsed && field.IsThreadStatic));
	}

	/// <summary>The preprocessor definitions the C files of the program are compiled with: what the program uses of the runtime.</summary>
	private List<string> Defines()
	{
		var program = state.Program;
		var defines = new List<string>(target.Defines);
		void Add(string define)
		{
			if (!defines.Contains(define)) defines.Add(define);
		}

		foreach (string define in target.Platform.DefinesFor(target.Architecture)) Add(define);
		Add(target.Architecture switch
		{
			TargetArchitecture.Arm64 => "IL2X_TARGET_ARCH_ARM64",
			TargetArchitecture.RiscV64 => "IL2X_TARGET_ARCH_RISCV64",
			_ => "IL2X_TARGET_ARCH_X64"
		});

		// the thread safe runtime when the program can start a thread, the same question the analysis asks
		if (state.Threads) Add(LlvmRuntimeFiles.ThreadsDefine);
		if (program.Methods.Any(method => method.GetNativeExtern(NativeTarget.C) is { } native && LlvmRuntimeFiles.IsWeakSlotFunction(native.Name)))
		{
			Add(LlvmRuntimeFiles.WeakReferencesDefine);
		}
		if (program.FinalizerStarter != null
			|| program.Methods.Any(method => method.GetNativeExtern(NativeTarget.C) is { } native && LlvmRuntimeFiles.IsFinalizerFunction(native.Name)))
		{
			Add(LlvmRuntimeFiles.FinalizersDefine);
		}

		if (program.DynamicCastStarter != null) Add(LlvmRuntimeFiles.DynamicCastsDefine);
		if (ThreadStaticFields().Any()) Add(LlvmRuntimeFiles.ThreadStaticsDefine);

		if (state.PortableGc)
		{
			Add("IL2X_PORTABLE_GC");

			// The collector finds the references of running methods by scanning their stacks: the IR keeps no
			// list of them. With --gc-roots precise it does, and the collector reads the frames of the methods
			// instead (the way of the runtime without this definition).
			if (!state.PreciseRoots) Add("IL2X_GC_CONSERVATIVE");
			if (target.GcStress) Add("IL2X_GC_STRESS");
		}
		return defines;
	}
}
