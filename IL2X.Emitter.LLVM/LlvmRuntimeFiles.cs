using System.Reflection;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// The hand written runtime (Native/C of IL2X.CoreLib.Common and of IL2X.CoreLib.LLVM), embedded into this
/// assembly so the compiler can copy it next to the generated code. It is C for this target as well: the
/// Clang that compiles the IR compiles it.
/// </summary>
internal static class LlvmRuntimeFiles
{
	private const string ResourcePrefix = "IL2X.Native.LLVM.";

	public const string PlatformHeader = "il2x_platform.h";
	public const string GCHeader = "il2x_gc.h";
	public const string RuntimeHeader = "il2x_runtime.h";
	public const string RuntimeSource = "il2x_runtime.c";

	/// <summary>Header of what System.Type and System.Enum ask the runtime about a type. A program that names it carries the details in its type descriptions.</summary>
	public const string ReflectionHeader = "il2x_reflection.h";

	/// <summary>Header of the assembly tables (System.Reflection.Assembly). A program that uses it gets the tables.</summary>
	public const string AssemblyHeader = "il2x_assembly.h";

	/// <summary>The functions of <see cref="AssemblyHeader"/> that read manifest resources start with this; a program that calls one gets the resources.</summary>
	public const string ResourceFunctionPrefix = "il2x_assembly_resource_";

	/// <summary>
	/// Defined for a program that creates objects of a class that implements IDynamicInterfaceCastable: a cast
	/// to an interface and a call through one then ask the object when its class does not implement the
	/// interface (il2x_dynamic_cast.h). Every other program is built without that.
	/// </summary>
	public const string DynamicCastsDefine = "IL2X_DYNAMIC_CASTS";

	/// <summary>Header of the PortableGC; il2x_runtime.h includes it when that collector is selected.</summary>
	public const string PortableGCHeader = "il2x_gc_portable.h";

	/// <summary>
	/// Header of il2x_thread_detach, the function native code calls on a thread it started before that thread
	/// ends. Part of a program that native code can call (<see cref="CallbackEnterNativeName"/>).
	/// </summary>
	public const string NativeThreadHeader = "il2x_native_thread.h";

	/// <summary>Native name of what every function that native code can call does first.</summary>
	public const string CallbackEnterNativeName = "il2x_callback_enter";

	/// <summary>Preprocessor definition that selects the thread safe variant of the runtime.</summary>
	public const string ThreadsDefine = "IL2X_THREADS";

	/// <summary>Header of the functions that start threads. Only a program that is built with <see cref="ThreadsDefine"/> has it.</summary>
	public const string ThreadHeader = "il2x_thread.h";

	/// <summary>Defined for a program with thread static fields: the runtime then gives every thread a block of memory for them.</summary>
	public const string ThreadStaticsDefine = "IL2X_THREAD_STATICS";

	/// <summary>A program that can create a weak reference is built with this: the collector then has the pass that empties weak slots.</summary>
	public const string WeakReferencesDefine = "IL2X_WEAK_REFERENCES";

	/// <summary>Defined for a program that creates objects of a class with a finalizer, or that keeps the code of the core library that runs them.</summary>
	public const string FinalizersDefine = "IL2X_FINALIZERS";

	/// <summary>The functions of the runtime that only exist with <see cref="FinalizersDefine"/>.</summary>
	public static bool IsFinalizerFunction(string name) =>
		name is "il2x_finalizers_on_main_thread" or IL2X.Core.Analysis.ThreadStarts.FinalizerThreadNativeName or "il2x_finalizers_next" or "il2x_finalizers_idle"
			or "il2x_gc_finalizer_take" or "il2x_monitor_any_entered";

	/// <summary>
	/// The functions of the runtime that are given a method of the core library to call with nothing of the
	/// program below it on the stack: what a thread runs, what runs finalizers on the main thread, what is
	/// done when a thread native code started ends. An exception that leaves such a method has no handler to
	/// go to and ends the program; the runtime must not be unwound by it (<see cref="LlvmEmitState.EntryGuard"/>).
	/// </summary>
	public static bool TakesEntryFunction(string name) =>
		name is IL2X.Core.Analysis.ThreadStarts.ThreadStartNativeName or IL2X.Core.Analysis.ThreadStarts.FinalizerThreadNativeName
			or "il2x_finalizers_on_main_thread" or "il2x_thread_on_detach";

	/// <summary>The functions of il2x_gc.h that only exist with <see cref="WeakReferencesDefine"/>.</summary>
	public static bool IsWeakSlotFunction(string name) =>
		name is "il2x_gc_weak_add" or "il2x_gc_weak_add_tracking" or "il2x_gc_weak_set" or "il2x_gc_weak_get" or "il2x_gc_ephemeron_add";

	public static string GCSource(LlvmGarbageCollector collector) => collector switch
	{
		LlvmGarbageCollector.Portable => "il2x_gc_portable.c",
		LlvmGarbageCollector.None => "il2x_gc_none.c",
		_ => throw new ArgumentOutOfRangeException(nameof(collector))
	};

	public static bool Exists(string fileName)
	{
		return typeof(LlvmRuntimeFiles).Assembly.GetManifestResourceInfo(ResourcePrefix + fileName) != null;
	}

	public static string Read(string fileName)
	{
		Assembly assembly = typeof(LlvmRuntimeFiles).Assembly;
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
}
