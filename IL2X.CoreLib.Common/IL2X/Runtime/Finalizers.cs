using System.Threading;

namespace IL2X.Runtime
{
	/// <summary>
	/// The functions of the native runtime behind finalizers (il2x_finalizer.h). Only a program that creates
	/// objects of a class with a finalizer has the code behind them.
	/// </summary>
	internal static unsafe class FinalizerNative
	{
		[NativeExtern(NativeTarget.C, "il2x_finalizers_on_main_thread", Header = "il2x_finalizer.h")]
		internal static extern void OnMainThread(delegate*<bool, void> run);

		[NativeExtern(NativeTarget.C, "il2x_finalizers_on_thread", Header = "il2x_finalizer.h")]
		internal static extern void OnThread(object thread, delegate*<object, void> run, ref bool started, ref bool background, ref int wake);

		/// <summary>The next object whose finalizer is due, for the thread that runs them; null when there is none.</summary>
		[NativeExtern(NativeTarget.C, "il2x_finalizers_next", Header = "il2x_finalizer.h")]
		internal static extern object? Next();

		/// <summary>The thread that runs finalizers found none; false when one has become due since.</summary>
		[NativeExtern(NativeTarget.C, "il2x_finalizers_idle", Header = "il2x_finalizer.h")]
		internal static extern bool Idle();

		/// <summary>The next object whose finalizer is due, for the main thread of a program without threads.</summary>
		[NativeExtern(NativeTarget.C, "il2x_gc_finalizer_take", Header = "il2x_gc.h")]
		internal static extern object? Take();

		/// <summary>A finalizer is due or running that the calling thread can wait for.</summary>
		[NativeExtern(NativeTarget.C, "il2x_finalizers_busy", Header = "il2x_finalizer.h")]
		internal static extern bool Busy();

		[NativeExtern(NativeTarget.C, "il2x_finalizer_suppress", Header = "il2x_finalizer.h")]
		internal static extern void Suppress(object obj);

		[NativeExtern(NativeTarget.C, "il2x_finalizer_register", Header = "il2x_finalizer.h")]
		internal static extern void Register(object obj);

		/// <summary>Calls the finalizer of the object, which C# does not let code call.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.ObjectFinalize)]
		internal static extern void Finalize(object obj);
	}

	/// <summary>
	/// Runs finalizers in a program that cannot start a thread. The compiler makes the static constructor run
	/// before Main in such a program when it creates objects of a class with a finalizer.
	/// </summary>
	internal static unsafe class FinalizerMain
	{
		static FinalizerMain()
		{
			FinalizerNative.OnMainThread(&Run);
		}

		/// <summary>
		/// Called by the native runtime on the main thread, between two steps of the program.
		/// <paramref name="asked"/>: the program waits for its finalizers here (GC.WaitForPendingFinalizers).
		/// </summary>
		private static void Run(bool asked)
		{
			// Where the program did not ask, a finalizer that takes the lock the interrupted code holds would
			// get it, and find what the lock guards half changed. Where it waits for its finalizers it has
			// chosen the place itself, and the finalizer thread of .NET runs them during that wait as well.
			if (!asked && SyncNative.MonitorAnyEntered()) return;

			object? obj;
			while ((obj = FinalizerNative.Take()) != null) FinalizerNative.Finalize(obj);
		}
	}

	/// <summary>
	/// Runs finalizers in a program that can start threads, on a thread of their own like .NET. The compiler
	/// makes the static constructor run before Main in such a program when it creates objects of a class with
	/// a finalizer. The thread is started by the native runtime, the first time a finalizer is due.
	/// </summary>
	internal static class FinalizerThread
	{
		private static readonly Thread s_thread;
		private static int s_wake;

		static FinalizerThread()
		{
			s_thread = new Thread(Work);
			s_thread.IsBackground = true;
			s_thread.RunFinalizers(ref s_wake);
		}

		private static void Work()
		{
			for (;;)
			{
				object? obj = FinalizerNative.Next();
				if (obj != null) FinalizerNative.Finalize(obj);
				else if (FinalizerNative.Idle()) SyncNative.CountWait(ref s_wake, 1, Timeout.Infinite);
			}
		}
	}
}
