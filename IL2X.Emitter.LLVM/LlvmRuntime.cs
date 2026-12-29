using System.Globalization;
using System.Text;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// The functions and data of the runtime that generated IR refers to directly: allocation, the checks and
/// arithmetic with managed semantics, the entry and exit of the program.
///
/// The C emitter includes il2x_runtime.h and lets the C compiler check every use. IR has no headers: a module
/// declares what it uses, and nothing compares that declaration with the runtime. So the declarations are
/// written down once, here, each with the same thing said in C, and every program carries a C file with the
/// C half of the ones it uses (<see cref="GenerateLayoutCheck"/>). A runtime that no longer fits what the IR
/// declares fails to compile there.
///
/// Everything else of the runtime is reached through the bridge (<see cref="LlvmBridge"/>).
/// </summary>
internal sealed class LlvmRuntime
{
	public const string LayoutCheckFile = "il2x_layout_check.c";

	/// <param name="Declaration">The line that declares the symbol in a module.</param>
	/// <param name="ReturnType">Functions: the type of the result.</param>
	/// <param name="CDeclarator">A C declaration of a variable that the symbol initializes, with {0} for its name; null for what C has no name for.</param>
	/// <param name="Header">The header of the runtime that declares the symbol, when it is not il2x_runtime.h or one that header includes.</param>
	/// <param name="ThreadLocal">A variable every thread has its own copy of, in a program with threads (IL2X_THREAD_LOCAL).</param>
	private sealed record Symbol(string Name, string Declaration, string ReturnType, string? CDeclarator, bool IsFunction, string? Header = null, bool ThreadLocal = false);

	public const string MultiDimArrayHeader = "il2x_mdarray.h";

	/// <summary>Header of the request a host application makes with IL2X_Shutdown; part of every library and of no executable.</summary>
	public const string ShutdownHeader = "il2x_shutdown.h";

	/// <summary>The variable of <see cref="ShutdownHeader"/>: not 0 once the host has asked.</summary>
	public const string ShutdownRequest = "il2x_shutdown_request";

	/// <summary>Header of the exceptions of this target, which the unwinder of the system carries (il2x_unwind.h of IL2X.CoreLib.LLVM).</summary>
	public const string UnwindHeader = "il2x_unwind.h";

	/// <summary>The function a function with handlers names as its personality on Windows: the one that reads its tables when an exception passes.</summary>
	public const string Personality = "__C_specific_handler";

	/// <summary>The same on every other system: a function of the runtime (il2x_unwind.c).</summary>
	public const string LandingPersonality = "il2x_unwind_personality";

	private static readonly Dictionary<string, Symbol> symbols = CreateSymbols();

	private readonly SortedSet<string> used = new(StringComparer.Ordinal);
	private readonly SortedSet<int> multiDimRanks = [];
	private readonly List<string> tableHeaders = [];
	private readonly List<(string Name, string Condition)> tableChecks = [];
	private readonly bool threads;
	private readonly SimdDescription simd;
	private readonly LlvmVersion llvm;
	private readonly bool riscV;

	/// <param name="threads">The program is built with the runtime for threads (IL2X_THREADS).</param>
	/// <param name="simd">The SIMD level the program was compiled for.</param>
	/// <param name="llvm">The LLVM the IR is written for.</param>
	/// <param name="riscV">The program is for RISC-V, where the functions of C rely on an 'int' they are passed being widened (<see cref="LlvmCallRules.RiscDeclaration"/>).</param>
	public LlvmRuntime(bool threads, SimdDescription simd, LlvmVersion llvm, bool riscV)
	{
		this.threads = threads;
		this.simd = simd;
		this.llvm = llvm;
		this.riscV = riscV;
	}

	/// <summary>
	/// The headers of the parts of the runtime the IR uses directly, beyond its core. The files of those parts
	/// belong to the program like the ones the bridge names.
	/// </summary>
	public IEnumerable<string> Headers => used.Select(name => symbols[name].Header).Where(header => header != null).Select(header => header!).Concat(tableHeaders).Distinct();

	/// <summary>The program has a table that a part of the runtime reads: the files of that part belong to the program.</summary>
	public void UseHeader(string header)
	{
		if (!tableHeaders.Contains(header)) tableHeaders.Add(header);
	}

	/// <summary>Something the IR of the program assumes about what a header of the runtime declares, as a condition in C the layout check holds the runtime to.</summary>
	public void Check(string header, string name, string condition)
	{
		UseHeader(header);
		tableChecks.Add((name, condition));
	}

	/// <summary>
	/// The program has rows of a struct of the runtime, which the IR writes member by member as LLVM lays a
	/// struct of those members out: the layout check holds the runtime to the size and to where each member lies.
	/// </summary>
	public void CheckStruct(string header, string type, int size, params (string Member, int Offset)[] members)
	{
		string name = type.StartsWith("il2x_", StringComparison.Ordinal) ? type[5..] : type;
		Check(header, name, "sizeof(" + type + ") == " + Number(size));
		foreach (var (member, offset) in members) Check(header, name + "_" + member, "offsetof(" + type + ", " + member + ") == " + Number(offset));
	}

	/// <summary>The header of the collector of IL2X, which declares the frames of the methods.</summary>
	public const string PortableGcHeader = "il2x_gc_portable.h";

	/// <summary>Size of il2x_gc_frame, and where its members lie.</summary>
	public const int RootFrameSize = 48, RootFrameCount = 8, RootFrameSlots = 16, RootFrameTypedCount = 24, RootFrameTyped = 32, RootFrameRetainBase = 40;

	/// <summary>Size of il2x_gc_typed_root, and where its members lie.</summary>
	public const int TypedRootSize = 32, TypedRootAddress = 0, TypedRootType = 8, TypedRootOffsets = 16, TypedRootOffsetCount = 24;

	private bool rootFrames;

	/// <summary>
	/// The methods of the program keep frames with their references (--gc-roots precise), which the IR writes
	/// member by member: the layout check holds the runtime to where the members lie, and to being the one
	/// that reads frames and not the stacks.
	/// </summary>
	public void UseRootFrames()
	{
		if (rootFrames) return;
		rootFrames = true;
		CheckStruct(PortableGcHeader, "il2x_gc_frame", RootFrameSize, ("previous", 0), ("count", RootFrameCount), ("slots", RootFrameSlots),
			("typed_count", RootFrameTypedCount), ("typed", RootFrameTyped), ("retain_base", RootFrameRetainBase));
		CheckStruct(PortableGcHeader, "il2x_gc_typed_root", TypedRootSize, ("address", TypedRootAddress), ("type", TypedRootType),
			("ref_offsets", TypedRootOffsets), ("ref_count", TypedRootOffsetCount));
		Check(PortableGcHeader, "gc_frame_members", "sizeof(((il2x_gc_frame*)0)->count) == 4 && sizeof(((il2x_gc_frame*)0)->retain_base) == 4 && sizeof(((il2x_gc_typed_root*)0)->ref_count) == 4");
		Check(PortableGcHeader, "gc_reads_frames", "IL2X_GC_READS_FRAMES");
	}

	/// <summary>The program has code for arrays of this many dimensions, which reaches the elements at an offset the layout check holds the runtime to.</summary>
	public void UseMultiDimRank(int rank)
	{
		multiDimRanks.Add(rank);

		// a program can have such an array without creating one itself, when only the runtime creates them (Array.CreateInstance)
		UseHeader(MultiDimArrayHeader);
	}


	/// <summary>
	/// Whether a variable of the runtime is one every thread has its own copy of. Such a variable is an
	/// ordinary one in a program without threads, as in the runtime (IL2X_THREAD_LOCAL).
	/// </summary>
	public bool IsThreadLocal(string name) => threads && Find(name).ThreadLocal;

	/// <summary>
	/// The address of a variable of the runtime: the variable itself, or, for one every thread has its own
	/// copy of, what llvm.threadlocal.address gives for it, where the LLVM of the run has that intrinsic
	/// (<see cref="LlvmVersion.HasThreadLocalAddress"/>). The instruction that asks is in
	/// <paramref name="instruction"/> then, and has to stand in front of the use.
	/// </summary>
	public string AddressOf(LlvmModule module, string name, string value, out string? instruction)
	{
		string global = Global(module, name);
		instruction = null;
		if (!IsThreadLocal(name) || !llvm.HasThreadLocalAddress) return global;

		instruction = value + " = call ptr " + Function(module, "llvm.threadlocal.address.p0") + "(ptr " + global + ")";
		return value;
	}

	/// <summary>The intrinsic that gives the number a landing pad has for a type, under the name the LLVM of the run knows.</summary>
	public string TypeIdFor(LlvmModule module) => Function(module, llvm.TypeIdFor);

	/// <summary>A function of the runtime as the operand of a call ('@name'), declared in the module.</summary>
	public string Function(LlvmModule module, string name)
	{
		var symbol = Find(name);
		if (!symbol.IsFunction) throw new CompilationException($"Internal error: '{name}' of the runtime is not a function");
		module.Declare(name, riscV && symbol.CDeclarator != null ? LlvmCallRules.RiscDeclaration(symbol.Declaration) : symbol.Declaration);
		used.Add(name);
		return "@" + name;
	}

	/// <summary>The type of the result of a function of the runtime.</summary>
	public string ReturnType(string name) => Find(name).ReturnType;

	/// <summary>A variable of the runtime as an address ('@name'), declared in the module.</summary>
	public string Global(LlvmModule module, string name)
	{
		var symbol = Find(name);
		if (symbol.IsFunction) throw new CompilationException($"Internal error: '{name}' of the runtime is not a variable");
		module.Declare(name, symbol.ThreadLocal && threads ? symbol.Declaration.Replace(" external global ", " external thread_local global ") : symbol.Declaration);
		used.Add(name);
		return "@" + name;
	}

	private static Symbol Find(string name)
	{
		return symbols.TryGetValue(name, out var symbol) ? symbol
			: throw new CompilationException($"Internal error: the LLVM emitter has no declaration of '{name}' of the runtime");
	}

	/// <summary>
	/// The C file that holds the runtime to what the IR of the program assumes about it: the sizes and offsets
	/// of its structs, and the types of the functions and variables the program declared.
	/// </summary>
	public string GenerateLayoutCheck()
	{
		var output = new StringBuilder();
		output.Append("/* Generated by IL2X. Do not edit: changes are overwritten when the program is published again. */\n");
		output.Append("#include \"").Append(LlvmRuntimeFiles.RuntimeHeader).Append("\"\n");
		foreach (string header in Headers.Order(StringComparer.Ordinal)) output.Append("#include \"").Append(header).Append("\"\n");
		output.Append("\n/*\n");
		output.Append(" * The code of the program is LLVM IR. It reaches the members of the structs of the runtime at offsets it\n");
		output.Append(" * works out itself, and it declares the functions and variables of the runtime it uses itself: no compiler\n");
		output.Append(" * compares either with the headers of the runtime. This file says the same in C. When the runtime and the\n");
		output.Append(" * IR do not fit, it does not compile.\n");
		output.Append(" */\n");
		output.Append("#define IL2X_LAYOUT_CHECK(name, condition) typedef char il2x_layout_check_##name[(condition) ? 1 : -1]\n\n");

		// the functions of the IR name the CPU features of the SIMD level: the C files are compiled for the same ones
		foreach (var (condition, message) in LlvmSimd.LayoutChecks(simd))
		{
			output.Append("#if ").Append(condition).Append("\n#error \"IL2X: ").Append(message).Append("\"\n#endif\n");
		}

		void Check(string name, string condition) => output.Append("IL2X_LAYOUT_CHECK(").Append(name).Append(", ").Append(condition).Append(");\n");

		Check("pointer", "sizeof(void*) == " + Number(LlvmLayout.PointerSize));
		Check("function_pointer", "sizeof(il2x_fnptr) == " + Number(LlvmLayout.PointerSize));
		Check("native_int", "sizeof(il2x_native_int) == " + Number(LlvmLayout.PointerSize));
		Check("size", "sizeof(size_t) == 8");
		Check("int", "sizeof(int) == 4");
		Check("bool", "sizeof(il2x_bool) == 1");
		Check("char", "sizeof(il2x_char) == 2");
		Check("object", "sizeof(il2x_object) == " + Number(LlvmLayout.ObjectSize));
		Check("array", "sizeof(il2x_array) == " + Number(LlvmLayout.ArrayHeaderSize));
		Check("array_header", "sizeof(il2x_array_header) == " + Number(LlvmLayout.ArrayHeaderSize));
		Check("array_length", "offsetof(il2x_array, length) == " + Number(LlvmLayout.ArrayLengthOffset));
		Check("interface_map", "sizeof(il2x_interface_map) == 16");
		Check("interface_map_methods", "offsetof(il2x_interface_map, methods) == 8");

		// the members of %il2x_type (LlvmModule.TypeDescription), in their order
		string[] members =
		[
			"baseType", "elementType", "name", "size", "elementSize", "flags", "interfaceCount", "interfaces", "vtable", "info",
			"gc_ref_count", "gc_ref_offsets", "gc_box_offset"
		];
		int[] offsets = [0, 8, 16, 24, 28, 32, 36, 40, 48, 56, 64, 72, 80];
		for (int i = 0; i != members.Length; ++i)
		{
			Check("type_" + members[i], "offsetof(il2x_type, " + members[i] + ") == " + Number(offsets[i]));
		}
		Check("type", "sizeof(il2x_type) == 88");
		if (LlvmLayout.TypeSizeOffset != 24 || LlvmLayout.TypeVTableOffset != 48) throw new CompilationException("Internal error: the offsets of the members of il2x_type do not fit its layout");

		// the flags of a type, which the emitter writes as numbers (LlvmTypeEmitter.EmitRuntimeType)
		Check("type_flags", "IL2X_TYPE_NO_REFERENCES == 0x1 && IL2X_TYPE_VALUE_TYPE == 0x2 && IL2X_TYPE_INTERFACE == 0x4 && IL2X_TYPE_ARRAY == 0x8 && IL2X_TYPE_ENUM == 0x10"
			+ " && IL2X_TYPE_ABSTRACT == 0x20 && IL2X_TYPE_GENERIC == 0x40 && IL2X_TYPE_PRIMITIVE == 0x80 && IL2X_TYPE_NULLABLE == 0x100 && IL2X_TYPE_REFLECTABLE == 0x200"
			+ " && IL2X_TYPE_SEALED == 0x400 && IL2X_TYPE_GENERIC_DEFINITION == 0x800 && IL2X_TYPE_CREATED == 0x1000 && IL2X_TYPE_FINALIZABLE == 0x2000"
			+ " && IL2X_TYPE_DYNAMIC == 0x4000 && IL2X_TYPE_DYNAMIC_IMPLEMENTATION == 0x8000 && IL2X_TYPE_ASSEMBLY_SHIFT == 16 && IL2X_TYPE_RANK_SHIFT == 24");

		// what System.Type reads of a type (LlvmTypeEmitter.EmitTypeInfo), as the structs of LLVM lay their members out
		string[] infoMembers = ["valueSize", "valueOffset", "enumCount", "enumNames", "enumValues", "enumFlags", "guid", "delegateFactory", "fieldCount", "fields", "initializer"];
		int[] infoOffsets = [0, 4, 8, 16, 24, 32, 40, 48, 56, 64, 72];
		for (int i = 0; i != infoMembers.Length; ++i)
		{
			Check("type_info_" + infoMembers[i], "offsetof(il2x_type_info, " + infoMembers[i] + ") == " + Number(infoOffsets[i]));
		}
		Check("type_info", "sizeof(il2x_type_info) == 80");
		Check("type_reflection_activator", "offsetof(il2x_type_reflection, activator) == 80");
		Check("field_type", "offsetof(il2x_field, type) == 8");
		Check("field_flags", "offsetof(il2x_field, flags) == 16");
		Check("field", "sizeof(il2x_field) == 24");

		foreach (int rank in multiDimRanks)
		{
			Check("mdarray_" + Number(rank), "IL2X_MDARRAY_DATA_OFFSET(" + Number(rank) + ") == " + Number(LlvmLayout.MultiDimDataOffset(rank)));
		}
		if (multiDimRanks.Count != 0) Check("mdarray_lengths", "sizeof(il2x_array_header) == " + Number(LlvmLayout.ArrayHeaderSize) + " && sizeof(il2x_i32) == 4");

		// the IR keeps frames for a collector that reads them: one that scans the stacks would never look
		if (rootFrames)
		{
			output.Append("#if defined(IL2X_GC_CONSERVATIVE)\n#define IL2X_GC_READS_FRAMES 0\n#else\n#define IL2X_GC_READS_FRAMES 1\n#endif\n");
		}

		// the rows of the tables the program has for the runtime (LlvmEmitter.GenerateTables)
		foreach (var (name, condition) in tableChecks) Check(name, condition);


		if (used.Any(name => symbols[name].ThreadLocal))
		{
			// the IR declares these variables as the runtime defines them: one for each thread, or one
			output.Append(threads ? "\n#if !defined(IL2X_THREADS)\n" : "\n#if defined(IL2X_THREADS)\n");
			output.Append("#error \"IL2X: the program was generated ").Append(threads ? "for" : "without").Append(" the runtime for threads, and the runtime is built ")
				.Append(threads ? "without" : "with").Append(" it\"\n#endif\n");
		}

		var checkedSymbols = used.Select(name => symbols[name]).Where(symbol => symbol.CDeclarator != null).ToList();
		output.Append("\n/* What the program declared of the runtime. Nothing calls this function. */\n");
		output.Append("void il2x_layout_check(void);\n");
		output.Append("void il2x_layout_check(void)\n{\n");
		for (int i = 0; i != checkedSymbols.Count; ++i)
		{
			var symbol = checkedSymbols[i];
			output.Append('\t').Append(string.Format(CultureInfo.InvariantCulture, symbol.CDeclarator!, "s" + Number(i)))
				.Append(" = ").Append(symbol.IsFunction ? "" : "&").Append(symbol.Name).Append(";\n");
		}
		for (int i = 0; i != checkedSymbols.Count; ++i) output.Append("\t(void)s").Append(Number(i)).Append(";\n");
		output.Append("}\n");
		return output.ToString();
	}

	private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

	private static Dictionary<string, Symbol> CreateSymbols()
	{
		var result = new Dictionary<string, Symbol>(StringComparer.Ordinal);

		void Function(string name, string returnType, string parameters, string? cDeclarator, bool noReturn = false, string? header = null)
		{
			string declaration = "declare " + returnType + " @" + name + "(" + parameters + ")" + (noReturn ? " noreturn" : "");
			result.Add(name, new Symbol(name, declaration, returnType, cDeclarator, IsFunction: true, header));
		}

		void Global(string name, string type, string cDeclarator, bool threadLocal = false, string? header = null)
		{
			result.Add(name, new Symbol(name, "@" + name + " = external global " + type, type, cDeclarator, IsFunction: false, header, ThreadLocal: threadLocal));
		}

		// ---- startup ----
		Function("il2x_runtime_init", "void", "", "void (*{0})(void)");
		Function("il2x_runtime_shutdown", "void", "", "void (*{0})(void)");
		Global("il2x_exception_message", "ptr", "il2x_exception_message_function* {0}");

		// ---- a library: what IL2X_Shutdown writes and Environment.HasShutdownStarted reads (il2x_shutdown.h) ----
		Global(ShutdownRequest, "i32", "volatile int* {0}", header: ShutdownHeader);

		// ---- exceptions: through the unwinder of the system (il2x_unwind.h) ----
		foreach (string helper in new[] { "null_reference", "index_out_of_range", "invalid_cast", "divide_by_zero", "overflow", "out_of_memory" })
		{
			Function("il2x_throw_" + helper, "void", "", "void (*{0})(void)", noReturn: true);
		}
		Function("il2x_unwind_throw", "void", "ptr", "void (*{0})(il2x_object*)", noReturn: true, header: UnwindHeader);
		Function("il2x_unwind_catch_all", "i32", "ptr, ptr", "int (*{0})(void*, void*)", header: UnwindHeader);
		Function("il2x_unwind_catch_class", "i32", "ptr, ptr", "int (*{0})(void*, const il2x_type*)", header: UnwindHeader);
		Function("il2x_unwind_catch_interface", "i32", "ptr, ptr", "int (*{0})(void*, const il2x_type*)", header: UnwindHeader);
		Function("il2x_unwind_thrown", "ptr", "ptr", "il2x_object* (*{0})(void*)", header: UnwindHeader);
		Function("il2x_unwind_take", "void", "ptr", "void (*{0})(il2x_object*)", header: UnwindHeader);
		Function("il2x_unwind_caught", "ptr", "", "il2x_object* (*{0})(void)", header: UnwindHeader);
		Function("il2x_unwind_unhandled", "void", "", "void (*{0})(void)", noReturn: true, header: UnwindHeader);
		Global("il2x_exception_current", "ptr", "il2x_object** {0}", threadLocal: true);
		Global("il2x_unwind_handlers_run", "i8", "volatile il2x_bool* {0}", header: UnwindHeader);

		// What the tables of a function with handlers name as the one who reads them: the handler of the C
		// library for __try of C. Nothing calls it by name, so nothing checks it.
		result.Add(Personality, new Symbol(Personality, "declare i32 @" + Personality + "(...)", "i32", null, IsFunction: true));

		// ---- exceptions on the systems with the unwinder of the Itanium C++ ABI (the second half of il2x_unwind.h) ----
		result.Add(LandingPersonality, new Symbol(LandingPersonality, "declare i32 @" + LandingPersonality + "(...)", "i32",
			"int (*{0})(int, int, il2x_u64, void*, void*)", IsFunction: true, UnwindHeader));
		Function("il2x_unwind_landed", "void", "ptr", "void (*{0})(void*)", header: UnwindHeader);
		Function("il2x_unwind_frame_push", "void", "ptr", "void (*{0})(void**)", header: UnwindHeader);
		Function("il2x_unwind_frame_pop", "void", "ptr", "void (*{0})(void**)", header: UnwindHeader);

		// ---- allocation and the collector ----
		Function("il2x_allocate", "ptr", "i64, i32", "void* (*{0})(size_t, int)");
		Function("il2x_new_object", "ptr", "ptr", "il2x_object* (*{0})(const il2x_type*)");
		Function("il2x_new_array", "ptr", "ptr, i64", "il2x_array* (*{0})(const il2x_type*, il2x_native_int)");
		Function("il2x_gc_add_roots", "void", "ptr, ptr", "void (*{0})(void*, void*)");
		Function("il2x_gc_safepoint_slow", "void", "", "void (*{0})(void)");
		// only in a runtime that collects on every allocation (--gc-stress)
		Function("il2x_gc_stress_check_entry_frame", "void", "ptr", "void (*{0})(const volatile void*)");

		// functions of a runtime with threads and the portable collector only; macros that do nothing otherwise
		// il2x_gc_native_enter is one function where the collector reads the frames of the methods, and the
		// two calls it is a macro of where the collector reads the stacks (LlvmEmitState.NativeCapture)
		Function("il2x_gc_native_enter", "void", "", "void (*{0})(void)");
		Function("il2x_gc_native_begin", "ptr", "", "void** (*{0})(void)");
		Function("il2x_gc_native_capture", "void", "ptr", "void (*{0})(void**)");
		Function("il2x_gc_native_leave", "void", "", "void (*{0})(void)");
		Global("il2x_gc_stop_requested", "i32", "volatile int* {0}");

		// ---- the frames of the methods (--gc-roots precise): only in a runtime that reads them, built without IL2X_GC_CONSERVATIVE ----
		Function("il2x_gc_frame_push", "void", "ptr", "void (*{0})(il2x_gc_frame*)");
		Function("il2x_gc_frame_pop", "void", "ptr", "void (*{0})(il2x_gc_frame*)");
		Function("il2x_gc_retain_reset", "void", "ptr", "void (*{0})(il2x_gc_frame*)");
		Function("il2x_gc_shadow_checkpoint", "ptr", "", "void* (*{0})(void)");
		Function("il2x_gc_unwind_shadow", "void", "ptr", "void (*{0})(void*)");
		Function("il2x_gc_set_thrown", "void", "ptr", "void (*{0})(void*)");
		Global("il2x_gc_tls_retain_count", "i32", "unsigned* {0}", threadLocal: true);

		// ---- thread static fields: only in a runtime built for a program that has them ----
		Global("il2x_thread_statics", "ptr", "char** {0}", threadLocal: true);
		Function("il2x_thread_static_add", "i64", "i64", "size_t (*{0})(size_t)");
		Function("il2x_thread_statics_create", "ptr", "", "char* (*{0})(void)");

		// ---- static constructors and types ----
		Function("il2x_static_init", "ptr", "ptr, ptr, ptr, ptr", "il2x_object* (*{0})(il2x_bool*, il2x_object**, void (*)(void), const char*)");
		Function("il2x_static_init_failed", "void", "ptr", "void (*{0})(il2x_object*)");
		Function("il2x_static_init_failure", "ptr", "ptr, ptr", "il2x_object* (*{0})(void*, il2x_object*)");
		foreach (string kind in new[] { "class", "interface", "exact", "array" })
		{
			Function("il2x_is_instance_of_" + kind, "ptr", "ptr, ptr", "il2x_object* (*{0})(il2x_object*, const il2x_type*)");
			Function("il2x_cast_" + kind, "ptr", "ptr, ptr", "il2x_object* (*{0})(il2x_object*, const il2x_type*)");
		}
		Function("il2x_unbox", "ptr", "ptr, ptr", "il2x_object* (*{0})(il2x_object*, const il2x_type*)");
		Function("il2x_interface_methods", "ptr", "ptr, ptr", "const il2x_fnptr* (*{0})(il2x_object*, const il2x_type*)");
		// only in a runtime for a program with objects that say which interfaces they implement (IL2X_DYNAMIC_CASTS)
		Function("il2x_dynamic_cast_method", "ptr", "ptr, ptr, i32", "il2x_fnptr (*{0})(il2x_object*, const il2x_type*, il2x_u32)");
		Function("il2x_new_mdarray", "ptr", "ptr, ptr", "il2x_array* (*{0})(const il2x_type*, const il2x_i32*)", header: MultiDimArrayHeader);

		// ---- arithmetic with managed semantics ----
		(string Suffix, string Type, string CType)[] integers = [("i32", "i32", "il2x_i32"), ("u32", "i32", "il2x_u32"), ("i64", "i64", "il2x_i64"), ("u64", "i64", "il2x_u64")];
		foreach (var (suffix, type, cType) in integers)
		{
			string cDeclarator = cType + " (*{0})(" + cType + ", " + cType + ")";
			Function("il2x_div_" + suffix, type, type + ", " + type, cDeclarator);
			Function("il2x_rem_" + suffix, type, type + ", " + type, cDeclarator);
		}
		Function("il2x_conv_ovf_i64", "i64", "i64, i32", "il2x_i64 (*{0})(il2x_i64, int)");
		Function("il2x_conv_ovf_u64", "i64", "i64, i32", "il2x_u64 (*{0})(il2x_u64, int)");
		Function("il2x_conv_ovf_f64", "double", "double, i32", "il2x_f64 (*{0})(il2x_f64, int)");
		Function("il2x_rem_f64", "double", "double, double", "il2x_f64 (*{0})(il2x_f64, il2x_f64)");

		// ---- intrinsics of LLVM: nothing of the runtime, and nothing C could check ----
		Function("llvm.memset.p0.i64", "void", "ptr, i8, i64, i1", null);
		Function("llvm.memcpy.p0.p0.i64", "void", "ptr, ptr, i64, i1", null);

		Function("llvm.threadlocal.address.p0", "ptr", "ptr", null);
		Function("llvm.sideeffect", "void", "", null);
		Function("llvm.localescape", "void", "...", null);
		Function("llvm.localrecover", "ptr", "ptr, ptr, i32", null);
		Function("llvm.eh.recoverfp", "ptr", "ptr, ptr", null);
		Function("llvm.eh.typeid.for.p0", "i32", "ptr", null);
		Function("llvm.eh.typeid.for", "i32", "ptr", null);
		foreach (string integer in new[] { "i32", "i64" })
		{
			foreach (string operation in new[] { "sadd", "uadd", "ssub", "usub", "smul", "umul" })
			{
				Function("llvm." + operation + ".with.overflow." + integer, "{ " + integer + ", i1 }", integer + ", " + integer, null);
			}
			Function("llvm.fptosi.sat." + integer + ".f32", integer, "float", null);
			Function("llvm.fptosi.sat." + integer + ".f64", integer, "double", null);
			Function("llvm.fptoui.sat." + integer + ".f32", integer, "float", null);
			Function("llvm.fptoui.sat." + integer + ".f64", integer, "double", null);
		}
		return result;
	}
}
