using System.Threading;
using IL2X.Java.Lang;
using IL2X.Java.Util;

namespace IL2X.Runtime
{
	/// <summary>
	/// What is behind finalizers on this target. A finalizer (~T) runs because the JVM calls <c>finalize</c>
	/// for an object nothing refers to. The <c>finalize</c> the compiler writes for a class with a finalizer
	/// puts the object into a queue of the jar, and the thread of <see cref="Work"/> runs the finalizers of
	/// the objects of that queue: one thread, as in .NET, on which an exception that leaves a finalizer ends
	/// the program (the JVM would drop it). The classes of the jar are written by the compiler
	/// (JavaEmitState.Finalizers).
	/// </summary>
	internal static class FinalizerNative
	{
		/// <summary>The finalizer of the object does not run. Does nothing for an object of a class without one.</summary>
		[NativeExtern(NativeTarget.Java, "IL2X/Finalizers.suppress(Ljava/lang/Object;)V")]
		internal static extern void Suppress(object obj);

		/// <summary>The finalizer of the object runs when nothing refers to the object, also when it has run before.</summary>
		[NativeExtern(NativeTarget.Java, "IL2X/Finalizers.register(Ljava/lang/Object;)V")]
		internal static extern void Register(object obj);

		/// <summary>The objects whose finalizer is due.</summary>
		private static extern LinkedBlockingQueue Due
		{
			[NativeExtern(NativeTarget.Java, "getstatic IL2X/Finalizers.due")]
			get;
		}

		/// <summary>The number of objects that are in the queue or whose finalizer is running.</summary>
		private static extern AtomicInteger Pending
		{
			[NativeExtern(NativeTarget.Java, "getstatic IL2X/Finalizers.pending")]
			get;
		}

		/// <summary>Runs the finalizer of an object of a class with one.</summary>
		[NativeExtern(NativeTarget.Java, "interface IL2X/Finalized.$finalize()V")]
		private static extern void Run(object obj);

		private static bool s_started;

		// the thread that runs finalizers
		private static JavaThread? s_thread;

		/// <summary>A finalizer is due or running.</summary>
		internal static bool Busy => Pending.Get() != 0;

		/// <summary>The calling thread is the one that runs finalizers.</summary>
		internal static bool OnFinalizerThread => (object?)s_thread == (object)JavaThread.Current();

		/// <summary>
		/// Starts the thread that runs finalizers. The main of the jar calls this before Main, in a program
		/// with objects that have a finalizer.
		/// </summary>
		internal static void Start()
		{
			if (s_started) return;
			s_started = true;

			var thread = new Thread(Work);
			thread.IsBackground = true;
			thread.Name = ".NET Finalizer";
			thread.Start();
		}

		private static void Work()
		{
			s_thread = JavaThread.Current();
			LinkedBlockingQueue due = Due;
			AtomicInteger pending = Pending;
			for (;;)
			{
				// (an exception ends the thread, and with it the program: Thread reports it as unhandled)
				Run(due.Take());
				pending.DecrementAndGet();
			}
		}
	}

	// The compiler makes the static constructor of one of these two part of a program with finalizers; on the
	// other targets it runs before Main and starts the running of finalizers. Here it is what makes
	// FinalizerNative.Start part of the program, which the main of the jar calls.

	internal static class FinalizerMain
	{
		static FinalizerMain()
		{
			FinalizerNative.Start();
		}
	}

	internal static class FinalizerThread
	{
		static FinalizerThread()
		{
			FinalizerNative.Start();
		}
	}
}
