using IL2X.Java.Lang;

namespace IL2X.Runtime
{
	/// <summary>
	/// What the entry point of a program uses. The JVM gives <c>main</c> the arguments as strings, without
	/// the name of the program, which is what Main takes: nothing is converted.
	/// </summary>
	internal static class Startup
	{
		// What Java gave main, for Environment.GetCommandLineArgs. The main of the jar sets the field before
		// anything else runs, and only in a program that reads it.
		private static string[]? s_arguments;

		internal static string[] CreateArguments(string[] arguments) => arguments;

		// The thread of Java that runs main, for Thread.CurrentThread. The main of the jar sets the field
		// before anything else runs, and only in a program that reads it.
		private static JavaThread? s_mainThread;

		// Whether Main carries [STAThread], for Thread.GetApartmentState; set like the field above.
		private static bool s_mainSingleThreaded;

		/// <summary>The apartment Main declares for the main thread: [STAThread], or the multithreaded one.</summary>
		internal static System.Threading.ApartmentState MainApartmentState =>
			s_mainSingleThreaded ? System.Threading.ApartmentState.STA : System.Threading.ApartmentState.MTA;

		/// <summary>The calling thread is the one that runs Main.</summary>
		internal static bool OnMainThread => (object?)s_mainThread == (object)JavaThread.Current();

		// ---- the threads the program waits for ----

		// How many threads of the program that are no background threads run; guarded by s_threads.
		private static int s_foreground;
		private static readonly object s_threads = new object();

		/// <summary>A thread that is no background thread starts or ends, or a running thread becomes or stops being one.</summary>
		internal static void CountThread(int change)
		{
			lock (s_threads)
			{
				s_foreground += change;
				if (s_foreground == 0) JavaMonitor.NotifyAll(s_threads);
			}
		}

		/// <summary>
		/// Called by the <c>main</c> of the program before it ends the JVM with an exit code: .NET ends a
		/// program when Main has returned and every thread that is no background thread has ended. (A main
		/// that only returns needs no call: the JVM waits for those threads itself.)
		/// </summary>
		[NativeExport(NativeTarget.Java, "threads.wait")]
		internal static void WaitForThreads()
		{
			lock (s_threads)
			{
				while (s_foreground != 0) JavaMonitor.Wait(s_threads, 0);
			}
		}

		/// <summary>
		/// Environment.GetCommandLineArgs: the program and its arguments, a new array every time. The program
		/// is the class path of the JVM, which is the jar for a program started with <c>java -jar</c>.
		/// </summary>
		internal static string[] GetCommandLineArgs()
		{
			string[]? given = s_arguments;
			int count = given == null ? 0 : given.Length;
			string[] result = new string[count + 1];
			result[0] = JavaProperties.Get("java.class.path") ?? string.Empty;
			for (int i = 0; i != count; ++i) result[i + 1] = given![i];
			return result;
		}
	}
}
