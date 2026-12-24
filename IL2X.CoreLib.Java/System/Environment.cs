using IL2X.Java.Lang;

namespace System
{
	public static class Environment
	{
		/// <summary>What ends a line on the system the program runs on: the line separator of the JVM.</summary>
		public static string NewLine { get; } = JavaSystem.LineSeparator();

		public static void Exit(int exitCode) => JavaSystem.Exit(exitCode);

		/// <summary>The number of the thread that runs. A program of this target has one thread so far.</summary>
		public static int CurrentManagedThreadId => 1;

		public static int TickCount => (int)(JavaSystem.NanoTime() / 1000000);
		public static long TickCount64 => JavaSystem.NanoTime() / 1000000;
	}
}
