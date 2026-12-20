using System.Threading;

namespace IL2X.Runtime
{
	/// <summary>
	/// Threads that native code started and called the program on. Native code says with il2x_thread_detach
	/// of the runtime (il2x_native_thread.h) that such a thread is about to end; the runtime then runs
	/// <see cref="Thread.Detach"/> on it, which is what this class tells it.
	///
	/// The compiler makes the static constructor part of a program that native code can call and that can
	/// start threads, and runs it before Main. No other program has threads of this kind to tidy up after.
	/// </summary>
	internal static unsafe class NativeThreads
	{
		static NativeThreads()
		{
			OnDetach(&Thread.Detach);
		}

		[NativeExtern(NativeTarget.C, "il2x_thread_on_detach", Header = "il2x_native_thread.h")]
		private static extern void OnDetach(delegate*<void> detach);
	}
}
