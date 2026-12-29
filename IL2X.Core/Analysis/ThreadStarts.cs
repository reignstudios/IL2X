using IL2X.Core.TypeSystem;

namespace IL2X.Core.Analysis;

/// <summary>
/// Whether a program can start a thread, which decides what the program analysis makes part of it (who runs
/// finalizers, what tidies up after threads of native code) and how emitters build it.
/// </summary>
public static class ThreadStarts
{
	/// <summary>Native name of <c>Thread.Start</c> / <c>UnsafeStart</c>.</summary>
	public const string ThreadStartNativeName = "il2x_thread_start";

	/// <summary>Native name of the function that hands the runtime the thread that runs finalizers, which the runtime starts.</summary>
	public const string FinalizerThreadNativeName = "il2x_finalizers_on_thread";

	/// <summary>
	/// Whether one of the methods starts a thread: what makes a program one with threads. That is a call of
	/// <see cref="ThreadStartNativeName"/> via <c>Thread.Start</c> / <c>UnsafeStart</c>, including the
	/// ThreadPool/Task/Timer paths that call them. Merely using <c>Thread</c> (<c>CurrentThread</c>,
	/// <c>Sleep</c>, …) does not count. A library with a method its host calls by name
	/// (<see cref="ResolvedMethod.ExportName"/>) is a program with threads as well, whatever its own code
	/// starts: the host may call such a method from any of its threads, and from several at once. Not where
	/// a host has one thread (<paramref name="hostHasThreads"/>, <see cref="TargetDescription.HostHasThreads"/>):
	/// there only the code of the program makes it one with threads.
	/// </summary>
	public static bool CanStartThreads(IEnumerable<ResolvedMethod> methods, bool hostHasThreads = true)
	{
		foreach (var method in methods)
		{
			var native = method.GetNativeExtern(NativeTarget.C);
			if (native != null && native.Name is ThreadStartNativeName or FinalizerThreadNativeName)
				return true;

			// Managed Thread.Start / UnsafeStart (they call the native above).
			if (IsManagedThreadStart(method))
				return true;

			// the threads of a host
			if (hostHasThreads && method.ExportName != null)
				return true;
		}
		return false;
	}

	static bool IsManagedThreadStart(ResolvedMethod method)
	{
		if (method.Name is not ("Start" or "UnsafeStart")) return false;
		return method.DeclaringType.FullName == "System.Threading.Thread";
	}
}
