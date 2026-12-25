using IL2X.Core.TypeSystem;
using IL2X.Emitter.Java.ClassFile;

namespace IL2X.Emitter.Java;

/// <summary>
/// Writes a compiled program as class files of the JVM, packed into one jar that <c>java -jar</c> runs:
/// a class for each type (<see cref="JavaTypeEmitter"/>), with the code of its methods
/// (<see cref="JavaMethodEmitter"/>), and one class with the <c>main</c> Java starts.
/// </summary>
public sealed class JavaEmitter : IEmitter
{
	public EmitResult Emit(EmitContext context)
	{
		var target = (JavaTargetDescription)context.Target;
		var program = context.Program;
		var diagnostics = context.Diagnostics;
		var result = new EmitResult { TargetName = target.TargetName, Simd = context.Simd, OutputDirectory = context.OutputDirectory };
		var state = new JavaEmitState(program, target.Version, diagnostics, context.Compiler.TreatUnsupportedCodeAsError);

		try
		{
			// an object of the JVM is of the interfaces its class names and of no other
			if (program.DynamicCastStarter != null)
			{
				throw new CompilationException("The program creates objects of a class that implements IDynamicInterfaceCastable, "
					+ "which the Java target does not have: an object of the JVM is of the interfaces its class names and of no other");
			}

			// ---- the classes: every type the program uses, and every type a method of the program is in
			var withClass = new List<ResolvedType>();
			var seen = new HashSet<ResolvedType>();
			void Add(ResolvedType type)
			{
				// a type that has no class now can get one later, when the code names its box
				if (seen.Contains(type) || !JavaTypeEmitter.HasClass(state, type)) return;
				seen.Add(type);

				// a base class is written before the classes derived from it, so the names do not depend on who is used first
				if (type.BaseType is { } baseType) Add(baseType);
				withClass.Add(type);
			}
			foreach (var type in program.UsedTypes) Add(type);
			foreach (var method in program.Methods) Add(method.DeclaringType);

			foreach (var type in withClass) state.AddClass(type, JavaTypeEmitter.Create(state, type));
			foreach (var type in withClass) JavaTypeEmitter.Emit(state, type, state.ClassOf(type)!);

			// a class the code names that was not on the list (a struct only a field has, the base of a box)
			for (;;)
			{
				withClass.Clear();
				foreach (var type in state.Names.NamedTypes) Add(type);
				if (withClass.Count == 0) break;
				var added = withClass.ToArray();
				foreach (var type in added) state.AddClass(type, JavaTypeEmitter.Create(state, type));
				foreach (var type in added) JavaTypeEmitter.Emit(state, type, state.ClassOf(type)!);
			}

			// what the program asks about its members at run time; the code it calls can name more types
			if (state.UsesReflectionClass)
			{
				state.AddHelper(JavaReflection.Emit(state));
				for (;;)
				{
					withClass.Clear();
					foreach (var type in state.Names.NamedTypes) Add(type);
					if (withClass.Count == 0) break;
					var added = withClass.ToArray();
					foreach (var type in added) state.AddClass(type, JavaTypeEmitter.Create(state, type));
					foreach (var type in added) JavaTypeEmitter.Emit(state, type, state.ClassOf(type)!);
				}
			}

			var main = EmitMain(state);

			// the classes behind finalizers, also in a program that only calls what handles them
			_ = state.Finalizers;
			if (diagnostics.HasErrors) return result;

			if (state.NotCompiled != 0)
			{
				diagnostics.SummaryWarning($"{state.NotCompiled} method(s) use something the Java target does not have yet and throw when they are called");
			}

			// ---- the jar
			var jar = new JarWriter { MainClass = main.Name };
			foreach (var writer in state.Classes) AddClass(jar, writer, diagnostics);
			foreach (var writer in state.Helpers) AddClass(jar, writer, diagnostics);
			if (state.ClassOf(state.Types.Delegate) != null) AddClass(jar, JavaMethodEmitter.EmitFunctionClass(state), diagnostics);
			if (state.ClassOf(state.Types.TypeObjectFactory.DeclaringType) != null) AddClass(jar, JavaTypeTable.Emit(state), diagnostics);
			AddClass(jar, main, diagnostics);
			if (diagnostics.HasErrors) return result;

			string directory = Path.Combine(context.OutputDirectory, "bin");
			Directory.CreateDirectory(directory);
			string file = Path.Combine(directory, program.Name + ".jar");
			jar.Write(file);

			result.GeneratedFiles.Add(Path.GetRelativePath(context.OutputDirectory, file));
			result.Executable = new BuiltExecutable("java", file);
			result.Success = true;
		}
		catch (CompilationException exception)
		{
			diagnostics.Error(exception.Message);
		}
		return result;
	}

	private static void AddClass(JarWriter jar, ClassWriter writer, DiagnosticBag diagnostics)
	{
		try
		{
			jar.AddClass(writer);
		}
		catch (ClassFileLimitException exception)
		{
			diagnostics.Error($"A class file of the JVM has no room for the class {writer.Name}: {exception.Message}");
		}
		catch (InvalidOperationException exception)
		{
			diagnostics.Error($"Internal error of the Java emitter in the class {writer.Name}: {exception.Message}");
		}
	}

	/// <summary>
	/// The class Java starts: its <c>main</c> runs the module initializers, calls the entry point of the
	/// program with the arguments Java was given, and ends the JVM with the number an entry point returns.
	/// </summary>
	private static ClassWriter EmitMain(JavaEmitState state)
	{
		var program = state.Program;
		var names = state.Names;
		var entry = program.EntryPoint;

		var writer = new ClassWriter(state.Version, Access.Public | Access.Final | Access.Super, JavaNames.MainClass, "java/lang/Object");
		var code = writer.AddMethod(Access.Public | Access.Static, "main", "([Ljava/lang/String;)V");
		Label start = code.NewLabel(), end = code.NewLabel(), unhandled = code.NewLabel();
		code.Mark(start);

		// what Java was given, for Environment.GetCommandLineArgs, in a program that reads it
		if (state.Types.GetCoreType("IL2X.Runtime", "Startup").FindField("s_arguments") is { IsUsed: true } argumentsField)
		{
			code.Load(code.Parameter(0));
			code.PutStatic(names.HomeClass(argumentsField.DeclaringType), names.FieldName(argumentsField), names.FieldDescriptor(argumentsField.FieldType));
		}

		// the thread that runs main, for Thread.CurrentThread, in a program that asks
		if (state.Types.GetCoreType("IL2X.Runtime", "Startup").FindField("s_mainThread") is { IsUsed: true } mainThreadField)
		{
			code.InvokeStatic("java/lang/Thread", "currentThread", "()Ljava/lang/Thread;");
			code.PutStatic(names.HomeClass(mainThreadField.DeclaringType), names.FieldName(mainThreadField), names.FieldDescriptor(mainThreadField.FieldType));
		}

		// Thread.GetApartmentState of the main thread reads what Main declares
		if (state.Types.GetCoreType("IL2X.Runtime", "Startup").FindField("s_mainSingleThreaded") is { IsUsed: true } singleThreadedField
			&& entry.Definition.CustomAttributes.Any(attribute => attribute.AttributeType.FullName == "System.STAThreadAttribute"))
		{
			code.PushInt(1);
			code.PutStatic(names.HomeClass(singleThreadedField.DeclaringType), names.FieldName(singleThreadedField), names.FieldDescriptor(singleThreadedField.FieldType));
		}

		// the thread that runs finalizers, in a program with objects that have one
		if (program.FinalizerStarter != null)
		{
			var finalizers = program.MethodsOf(state.Types.GetCoreType("IL2X.Runtime", "FinalizerNative")).FirstOrDefault(method => method.Name == "Start" && method.IsStatic && method.ParameterTypes.Count == 0)
				?? throw new CompilationException("The core library has no IL2X.Runtime.FinalizerNative.Start, which a program with finalizers begins with");
			code.InvokeStatic(names.HomeClass(finalizers.DeclaringType), names.MethodName(finalizers), names.MethodDescriptor(finalizers));
		}

		// module initializers run before any other code of their assembly
		foreach (var initialized in program.ModuleInitializers)
		{
			if (state.ClassOf(initialized) != null) code.InvokeStatic(names.HomeClass(initialized), JavaTypeEmitter.InitMethod, "()V");
		}

		if (entry.ParameterTypes.Count != 0)
		{
			// Java passes the arguments without the name of the program, as .NET does
			code.Load(code.Parameter(0));
			if (program.CreateArguments is { } create)
			{
				if (names.MethodDescriptor(create) != "([Ljava/lang/String;)[Ljava/lang/String;")
				{
					throw new CompilationException($"{create.FullName} of the core library has to take the arguments of Java, a string[], and return the string[] the entry point gets");
				}
				code.InvokeStatic(names.HomeClass(create.DeclaringType), names.MethodName(create), names.MethodDescriptor(create));
			}
		}
		code.InvokeStatic(names.HomeClass(entry.DeclaringType), names.MethodName(entry), names.MethodDescriptor(entry));

		// System.exit ends the threads that still run, and .NET waits for those that are no background threads
		void WaitForThreads()
		{
			var wait = state.Export("threads.wait");
			code.InvokeStatic(names.HomeClass(wait.DeclaringType), names.MethodName(wait), names.MethodDescriptor(wait));
		}

		if (entry.ReturnType.Kind != ResolvedTypeKind.Void)
		{
			int result = code.DeclareLocal("I");
			code.Store(result);
			WaitForThreads();
			code.Load(result);
			code.InvokeStatic("java/lang/System", "exit", "(I)V");
		}
		else if (state.Types.GetCoreType("System", "Environment").FindField("s_exitCode") is { IsUsed: true } exitCodeField)
		{
			// a Main that returns nothing ends the program with Environment.ExitCode, in a program that sets it
			WaitForThreads();
			code.GetStatic(names.HomeClass(exitCodeField.DeclaringType), names.FieldName(exitCodeField), names.FieldDescriptor(exitCodeField.FieldType));
			code.InvokeStatic("java/lang/System", "exit", "(I)V");
		}
		code.Return();
		code.Mark(end);

		// an exception nothing took: the core library reports it and ends the JVM with the exit code of the other targets
		var report = state.Export("exception.unhandled");
		if (names.MethodDescriptor(report) != "(Ljava/lang/Object;)V")
		{
			throw new CompilationException($"{report.FullName} of the core library has to take what was thrown as an object and return nothing");
		}
		code.MarkHandler(unhandled, null);
		code.InvokeStatic(names.HomeClass(report.DeclaringType), names.MethodName(report), names.MethodDescriptor(report));
		code.Return();
		code.AddHandler(start, end, unhandled, null);
		return writer;
	}
}
