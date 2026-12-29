using System.Runtime.InteropServices;

namespace IL2X.Emitter.LLVM.Toolchains;

/// <summary>
/// LLVM as a library: the <c>LLVM-C.dll</c> of the LLVM toolset of Visual Studio, which lies next to its
/// Clang. It is the LLVM that compiled the program, and the one a package of <c>--jit</c> carries.
///
/// Visual Studio ships no headers for it, so the functions that are used are declared here, with the types
/// the C interface of LLVM gives them.
/// </summary>
internal sealed class LlvmLibrary : IDisposable
{
	public const string FileName = "LLVM-C.dll";

	/// <summary>What to say when <see cref="Find"/> finds nothing.</summary>
	public const string NotFound = FileName + " was not found next to the Clang of Visual Studio";

	/// <summary>The file of the library, or null when the toolset has none.</summary>
	public static string? Find()
	{
		string? clang = LlvmTargetDescription.FindClang();
		if (clang == null) return null;
		string file = Path.Combine(Path.GetDirectoryName(clang)!, FileName);
		return File.Exists(file) ? file : null;
	}

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void GetVersionFunction(out uint major, out uint minor, out uint patch);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr CreateFunction();
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void DisposeFunction(IntPtr value);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void DiagnosticHandler(IntPtr diagnostic, IntPtr context);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void SetDiagnosticHandlerFunction(IntPtr context, IntPtr handler, IntPtr handlerContext);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int GetSeverityFunction(IntPtr diagnostic);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr GetPointerFunction(IntPtr value);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nuint GetSizeFunction(IntPtr value);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr CreateBufferFunction(byte[] data, nuint length, [MarshalAs(UnmanagedType.LPUTF8Str)] string name);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int ParseBitcodeFunction(IntPtr context, IntPtr buffer, out IntPtr module);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int LinkModulesFunction(IntPtr destination, IntPtr source);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void SetIdentifierFunction(IntPtr module, byte[] name, nuint length);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr GetNameFunction(IntPtr value, out nuint length);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr CreateStringAttributeFunction(IntPtr context, byte[] kind, uint kindLength, byte[] value, uint valueLength);
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void AddAttributeFunction(IntPtr function, uint index, IntPtr attribute);

	private readonly IntPtr library;
	private readonly GetVersionFunction getVersion;
	private readonly CreateFunction contextCreate;
	private readonly DisposeFunction contextDispose, disposeModule, disposeMemoryBuffer, disposeMessage;
	private readonly SetDiagnosticHandlerFunction setDiagnosticHandler;
	private readonly GetSeverityFunction getDiagnosticSeverity;
	private readonly GetPointerFunction getDiagnosticDescription, writeBitcodeToMemoryBuffer, getBufferStart;
	private readonly GetSizeFunction getBufferSize;
	private readonly CreateBufferFunction createMemoryBuffer;
	private readonly ParseBitcodeFunction parseBitcode;
	private readonly LinkModulesFunction linkModules;
	private readonly SetIdentifierFunction setModuleIdentifier, setSourceFileName;
	private readonly GetPointerFunction getFirstFunction, getNextFunction, getFirstGlobal, getNextGlobal, getFirstUse;
	private readonly GetSeverityFunction isDeclaration, getDllStorageClass, getLinkage;
	private readonly CreateStringAttributeFunction createStringAttribute;
	private readonly AddAttributeFunction addAttribute;
	private readonly GetNameFunction getValueName, getModuleInlineAsm;

	// the handler LLVM reports problems to, kept so that it is not collected while LLVM holds its address
	private readonly DiagnosticHandler diagnosticHandler;
	private readonly List<string> errors = [];

	public LlvmLibrary(string file)
	{
		library = NativeLibrary.Load(file);
		getVersion = Function<GetVersionFunction>("LLVMGetVersion");
		contextCreate = Function<CreateFunction>("LLVMContextCreate");
		contextDispose = Function<DisposeFunction>("LLVMContextDispose");
		disposeModule = Function<DisposeFunction>("LLVMDisposeModule");
		disposeMemoryBuffer = Function<DisposeFunction>("LLVMDisposeMemoryBuffer");
		disposeMessage = Function<DisposeFunction>("LLVMDisposeMessage");
		setDiagnosticHandler = Function<SetDiagnosticHandlerFunction>("LLVMContextSetDiagnosticHandler");
		getDiagnosticSeverity = Function<GetSeverityFunction>("LLVMGetDiagInfoSeverity");
		getDiagnosticDescription = Function<GetPointerFunction>("LLVMGetDiagInfoDescription");
		writeBitcodeToMemoryBuffer = Function<GetPointerFunction>("LLVMWriteBitcodeToMemoryBuffer");
		getBufferStart = Function<GetPointerFunction>("LLVMGetBufferStart");
		getBufferSize = Function<GetSizeFunction>("LLVMGetBufferSize");
		createMemoryBuffer = Function<CreateBufferFunction>("LLVMCreateMemoryBufferWithMemoryRangeCopy");
		parseBitcode = Function<ParseBitcodeFunction>("LLVMParseBitcodeInContext2");
		linkModules = Function<LinkModulesFunction>("LLVMLinkModules2");
		setModuleIdentifier = Function<SetIdentifierFunction>("LLVMSetModuleIdentifier");
		setSourceFileName = Function<SetIdentifierFunction>("LLVMSetSourceFileName");
		getFirstFunction = Function<GetPointerFunction>("LLVMGetFirstFunction");
		getNextFunction = Function<GetPointerFunction>("LLVMGetNextFunction");
		getFirstGlobal = Function<GetPointerFunction>("LLVMGetFirstGlobal");
		getNextGlobal = Function<GetPointerFunction>("LLVMGetNextGlobal");
		getFirstUse = Function<GetPointerFunction>("LLVMGetFirstUse");
		isDeclaration = Function<GetSeverityFunction>("LLVMIsDeclaration");
		getDllStorageClass = Function<GetSeverityFunction>("LLVMGetDLLStorageClass");
		getValueName = Function<GetNameFunction>("LLVMGetValueName2");
		getModuleInlineAsm = Function<GetNameFunction>("LLVMGetModuleInlineAsm");
		getLinkage = Function<GetSeverityFunction>("LLVMGetLinkage");
		createStringAttribute = Function<CreateStringAttributeFunction>("LLVMCreateStringAttribute");
		addAttribute = Function<AddAttributeFunction>("LLVMAddAttributeAtIndex");
		diagnosticHandler = OnDiagnostic;
	}

	private T Function<T>(string name) where T : Delegate
	{
		if (!NativeLibrary.TryGetExport(library, name, out IntPtr address)) throw new CompilationException($"{FileName} has no function {name}: it is not the LLVM this compiler was written for");
		return Marshal.GetDelegateForFunctionPointer<T>(address);
	}

	/// <summary>The version of LLVM, as "22.1.3".</summary>
	public (uint Major, uint Minor, uint Patch) Version
	{
		get
		{
			getVersion(out uint major, out uint minor, out uint patch);
			return (major, minor, patch);
		}
	}

	// Without a handler of its own LLVM prints an error and ends the process
	private void OnDiagnostic(IntPtr diagnostic, IntPtr context)
	{
		if (getDiagnosticSeverity(diagnostic) != 0) return;   // 0: an error
		IntPtr text = getDiagnosticDescription(diagnostic);
		errors.Add(Marshal.PtrToStringUTF8(text) ?? "");
		disposeMessage(text);
	}

	/// <summary>
	/// Makes one module of bitcode files and returns it as bitcode: what the linker would make of them, before
	/// anything is optimized. <paramref name="files"/> are read in their order; <paramref name="name"/> is the
	/// name the module is known by. Throws with what LLVM said when a file is no bitcode or the modules do not
	/// fit together. <paramref name="outside"/> gets every name the module uses and does not define: what the
	/// program takes from the C library, Windows and other libraries, and the intrinsics of LLVM ("llvm.").
	/// A variable of a DLL is left out: nothing has an address for it that code could use directly.
	/// <paramref name="wantedInside"/> are names code outside the module may call (what the libraries of the
	/// program use and do not define): each function of the module among them is marked to stay visible when
	/// the program is compiled (<see cref="KeepAttribute"/>) and added to <paramref name="inside"/>.
	/// </summary>
	public byte[] Merge(IReadOnlyList<string> files, string name, List<(string Name, bool IsFunction)> outside, IReadOnlySet<string> wantedInside, List<string> inside)
	{
		IntPtr context = contextCreate();
		IntPtr program = IntPtr.Zero;
		errors.Clear();
		try
		{
			setDiagnosticHandler(context, Marshal.GetFunctionPointerForDelegate(diagnosticHandler), IntPtr.Zero);
			foreach (string file in files)
			{
				byte[] content = File.ReadAllBytes(file);
				// LLVM copies the bytes; the name is only what messages call the buffer
				IntPtr buffer = createMemoryBuffer(content, (nuint)content.Length, Path.GetFileName(file));
				bool failed = parseBitcode(context, buffer, out IntPtr module) != 0;
				disposeMemoryBuffer(buffer);
				if (failed) throw new CompilationException($"{file} could not be read as LLVM bitcode{Said()}");

				if (program == IntPtr.Zero) program = module;
				else if (linkModules(program, module) != 0) throw new CompilationException($"{file} could not be added to the program as one module{Said()}");   // LLVM has released the module
			}
			if (program == IntPtr.Zero) throw new CompilationException("Internal error: a program without bitcode files");

			// what the first file was called, a path of this machine, says nothing about the whole
			byte[] identifier = System.Text.Encoding.UTF8.GetBytes(name);
			setModuleIdentifier(program, identifier, (nuint)identifier.Length);
			setSourceFileName(program, identifier, (nuint)identifier.Length);

			if (wantedInside.Count != 0)
			{
				byte[] kind = System.Text.Encoding.ASCII.GetBytes(KeepAttribute);
				for (IntPtr function = getFirstFunction(program); function != IntPtr.Zero; function = getNextFunction(function))
				{
					if (isDeclaration(function) != 0 || getLinkage(function) != 0) continue;   // 0: visible to other files
					IntPtr text = getValueName(function, out nuint length);
					string functionName = Marshal.PtrToStringUTF8(text, checked((int)length));
					if (!wantedInside.Contains(functionName)) continue;
					addAttribute(function, 0xFFFFFFFF, createStringAttribute(context, kind, (uint)kind.Length, [], 0));   // the index of the function itself
					inside.Add(functionName);
				}
				for (IntPtr global = getFirstGlobal(program); global != IntPtr.Zero; global = getNextGlobal(global))
				{
					if (isDeclaration(global) != 0 || getLinkage(global) != 0) continue;
					IntPtr text = getValueName(global, out nuint length);
					string globalName = Marshal.PtrToStringUTF8(text, checked((int)length));
					if (wantedInside.Contains(globalName))
						throw new CompilationException($"A library of the program uses the variable '{globalName}' of the program by name, which is not supported with --jit yet: only functions of the program can be called from a library");
				}
			}

			// A function the runtime writes as assembly (il2x_gc_native_capture) is only declared to the IR, and
			// the assembly of the module is what defines it: it is part of the compiled program, not of the
			// executable. Such a function says its name with .globl.
			var assembled = new HashSet<string>(StringComparer.Ordinal);
			IntPtr assembly = getModuleInlineAsm(program, out nuint assemblyLength);
			if (assembly != IntPtr.Zero && assemblyLength != 0)
			{
				foreach (string line in Marshal.PtrToStringUTF8(assembly, checked((int)assemblyLength)).Split('\n'))
				{
					string trimmed = line.Trim();
					if (trimmed.StartsWith(".globl", StringComparison.Ordinal) && trimmed.Length > 6 && char.IsWhiteSpace(trimmed[6])) assembled.Add(trimmed.Substring(7).Trim());
				}
			}

			for (IntPtr function = getFirstFunction(program); function != IntPtr.Zero; function = getNextFunction(function)) AddOutside(function, true);
			for (IntPtr global = getFirstGlobal(program); global != IntPtr.Zero; global = getNextGlobal(global)) AddOutside(global, false);

			void AddOutside(IntPtr value, bool isFunction)
			{
				if (isDeclaration(value) == 0 || getFirstUse(value) == IntPtr.Zero) return;
				if (!isFunction && getDllStorageClass(value) == 1) return;   // 1: dllimport
				IntPtr text = getValueName(value, out nuint length);
				string valueName = Marshal.PtrToStringUTF8(text, checked((int)length));
				if (assembled.Contains(valueName)) return;
				outside.Add((valueName, isFunction));
			}

			IntPtr written = writeBitcodeToMemoryBuffer(program);
			try
			{
				byte[] bitcode = new byte[checked((int)getBufferSize(written))];
				Marshal.Copy(getBufferStart(written), bitcode, 0, bitcode.Length);
				return bitcode;
			}
			finally
			{
				disposeMemoryBuffer(written);
			}
		}
		finally
		{
			if (program != IntPtr.Zero) disposeModule(program);
			contextDispose(context);
		}
	}

	/// <summary>
	/// The attribute of a function that code outside the program calls by name: the compile step of --jit
	/// (il2x_jit.c) leaves such a function visible, and the loader gives its address to the executable.
	/// </summary>
	public const string KeepAttribute = "il2x-jit-keep";

	private string Said() => errors.Count == 0 ? "" : ": " + string.Join("; ", errors);

	public void Dispose() => NativeLibrary.Free(library);
}
