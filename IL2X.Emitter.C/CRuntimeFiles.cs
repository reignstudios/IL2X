using System.Reflection;
using IL2X.Core.Analysis;

namespace IL2X.Emitter.C;

/// <summary>
/// The hand written C runtime (Native/C of IL2X.CoreLib.Common and of IL2X.CoreLib.C), embedded into this assembly so the compiler can copy it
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

	/// <summary>A program that has thread static fields is built with this: the runtime then has the block of fields every thread gets.</summary>
	public const string ThreadStaticsDefine = "IL2X_THREAD_STATICS";

	/// <summary>
	/// A program that can create a weak reference (it can reach one of the weak slot functions of il2x_gc.h)
	/// is built with this: the collector then has the pass that empties weak slots.
	/// </summary>
	public const string WeakReferencesDefine = "IL2X_WEAK_REFERENCES";

	/// <summary>
	/// Defined for a program that creates objects of a class with a finalizer. Every other program is built
	/// without the code that finds the objects whose finalizers are due and runs them, unless reflection
	/// keeps the code of the core library that calls it (<see cref="IsFinalizerFunction"/>).
	/// </summary>
	public const string FinalizersDefine = "IL2X_FINALIZERS";

	/// <summary>
	/// Defined for a program that creates objects of a class that implements IDynamicInterfaceCastable: a cast
	/// to an interface and a call through one then ask the object when its class does not implement the
	/// interface (il2x_dynamic_cast.h). Every other program is built without that.
	/// </summary>
	public const string DynamicCastsDefine = "IL2X_DYNAMIC_CASTS";

	/// <summary>Native name of the function that hands the runtime the thread that runs finalizers, which the runtime starts.</summary>
	public const string FinalizerThreadNativeName = ThreadStarts.FinalizerThreadNativeName;

	/// <summary>The functions of the runtime that only exist with <see cref="FinalizersDefine"/>.</summary>
	public static bool IsFinalizerFunction(string name) =>
		name is "il2x_finalizers_on_main_thread" or FinalizerThreadNativeName or "il2x_finalizers_next" or "il2x_finalizers_idle" or "il2x_gc_finalizer_take" or "il2x_monitor_any_entered";

	/// <summary>The functions of il2x_gc.h that only exist with <see cref="WeakReferencesDefine"/>.</summary>
	public static bool IsWeakSlotFunction(string name) =>
		name is "il2x_gc_weak_add" or "il2x_gc_weak_add_tracking" or "il2x_gc_weak_set" or "il2x_gc_weak_get" or "il2x_gc_ephemeron_add";

	/// <summary>
	/// Asm.js (fastcomp) only: logical threads via IL2X-owned resumable frames (no pthreads).
	/// Added by the hosted toolchain when the program can reach <see cref="ThreadStartNativeName"/> on <c>asmjs</c>;
	/// never on Win/WASM/NaCl/PNaCl.
	/// </summary>
	public const string ThreadEmulationDefine = "IL2X_THREAD_EMULATION";

	/// <summary>
	/// Functions run setjmp once per call and arm their exception frames from that context
	/// (<see cref="CTargetDescription.SetjmpPerCall"/>); the runtime then tells which frame an exception
	/// unwound to.
	/// </summary>
	public const string SetjmpPerCallDefine = "IL2X_SETJMP_PER_CALL";

	/// <summary>
	/// Header of il2x_thread_detach, the function native code calls on a thread it started before that thread
	/// ends. Part of a program that native code can call (<see cref="CallbackEnterNativeName"/>) or that is
	/// linked with native code of its own, which may refer to the function.
	/// </summary>
	public const string NativeThreadHeader = "il2x_native_thread.h";

	/// <summary>Native name of what every function that native code can call does first.</summary>
	public const string CallbackEnterNativeName = "il2x_callback_enter";

	/// <summary>Native name of <c>Thread.Start</c> / <c>UnsafeStart</c> (<see cref="ThreadHeader"/>).</summary>
	public const string ThreadStartNativeName = ThreadStarts.ThreadStartNativeName;

	/// <summary>Resumable-frame helpers for asm.js thread emulation.</summary>
	public const string ResumableHeader = "il2x_resumable.h";
	public const string ResumableSource = "il2x_resumable.c";

	/// <summary>Header with the vector types and intrinsics of the C compiler, and the conversions of vector structs to them.</summary>
	public const string SimdHeader = "il2x_simd.h";
	public const string ReflectionHeader = "il2x_reflection.h";

	/// <summary>Header of the table of described methods (System.Delegate.Method). A program that uses it gets the table.</summary>
	public const string MethodHeader = "il2x_method.h";

	/// <summary>Header of the table of the members of reflectable types. A program that uses it gets the table.</summary>
	public const string MemberHeader = "il2x_member.h";

	/// <summary>Header of the table of what the .NET SDK wrote for COM interfaces and classes. A program that uses it gets the table.</summary>
	public const string ComDetailsHeader = "il2x_com_details.h";

	/// <summary>Header of the table of the events of reflectable types. A program that uses it gets the table.</summary>
	public const string MemberEventHeader = "il2x_memberevent.h";

	/// <summary>Header of the table of the instantiations of generic types. A program that uses it gets the table.</summary>
	public const string GenericHeader = "il2x_generic.h";

	/// <summary>Header of the table of the array types. A program that uses it gets the table.</summary>
	public const string ArrayTypeHeader = "il2x_arraytype.h";

	/// <summary>Header of the table of the delegate types with their signatures. A program that uses it gets the table.</summary>
	public const string DelegateHeader = "il2x_delegate.h";

	/// <summary>The table of the types of the program by name, for programs that look types up by a name of the running program.</summary>
	public const string TypeNameHeader = "il2x_typename.h";
	public const string GenericMethodHeader = "il2x_genericmethod.h";

	/// <summary>Header of the assembly tables (System.Reflection.Assembly). A program that uses it gets the tables.</summary>
	public const string AssemblyHeader = "il2x_assembly.h";

	/// <summary>The functions of <see cref="AssemblyHeader"/> that read manifest resources start with this; a program that calls one gets the resources.</summary>
	public const string ResourceFunctionPrefix = "il2x_assembly_resource_";

	/// <summary>Header of the multi-dimensional arrays (T[,]); generated code that creates or accesses one includes it.</summary>
	public const string MultiDimArrayHeader = "il2x_mdarray.h";

	/// <summary>
	/// Header of the request of a host application that the program ends (IL2X_Shutdown). Every library
	/// has it and its source file; an executable has neither.
	/// </summary>
	public const string ShutdownHeader = "il2x_shutdown.h";

	/// <summary>Header of the access to a value at an unaligned address; generated code includes it where a target needs it (asm.js, RISC-V with the vector extension).</summary>
	public const string UnalignedHeader = "il2x_unaligned.h";

	public static string GCSource(CGarbageCollector collector) => collector switch
	{
		CGarbageCollector.Boehm => "il2x_gc_boehm.c",
		CGarbageCollector.Portable => "il2x_gc_portable.c",
		CGarbageCollector.None => "il2x_gc_none.c",
		_ => throw new ArgumentOutOfRangeException(nameof(collector))
	};

	/// <summary>Header of PortableGC shadow-stack helpers; emitted code includes it when that collector is selected.</summary>
	public const string PortableGCHeader = "il2x_gc_portable.h";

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

	/// <summary>The runtime files a runtime file includes (<c>#include "il2x_name.h"</c>), in the order of its lines.</summary>
	public static List<string> RuntimeIncludes(string fileName)
	{
		const string directive = "#include \"il2x_";
		var result = new List<string>();
		foreach (string line in Read(fileName).Split('\n'))
		{
			string trimmed = line.TrimStart();
			if (!trimmed.StartsWith(directive, StringComparison.Ordinal)) continue;
			int start = trimmed.IndexOf('"') + 1;
			int end = trimmed.IndexOf('"', start);
			if (end > start) result.Add(trimmed[start..end]);
		}
		return result;
	}

	/// <summary>
	/// The headers in an order in which each one comes after the runtime headers it includes, for merging
	/// everything into one file. Headers that do not depend on each other keep the order they are given in.
	/// </summary>
	public static List<string> OrderByIncludes(IEnumerable<string> headers)
	{
		var all = headers.ToList();
		var known = new HashSet<string>(all, StringComparer.Ordinal);
		var result = new List<string>();
		var visited = new HashSet<string>(StringComparer.Ordinal);

		void Visit(string header)
		{
			if (!visited.Add(header)) return;
			foreach (string included in RuntimeIncludes(header))
			{
				if (known.Contains(included)) Visit(included);
			}
			result.Add(header);
		}

		foreach (string header in all) Visit(header);
		return result;
	}

	/// <summary>The file without its includes of other runtime files, for merging everything into one file.</summary>
	public static string ReadForMerging(string fileName)
	{
		var lines = Read(fileName).Split('\n').Where(line => !line.TrimStart().StartsWith("#include \"il2x_", StringComparison.Ordinal));
		return string.Join('\n', lines);
	}
}
