using IL2X.Java.Lang;

namespace System
{
	public static class Environment
	{
		/// <summary>What ends a line on the system the program runs on: the line separator of the JVM.</summary>
		public static string NewLine { get; } = JavaSystem.LineSeparator();

		public static void Exit(int exitCode) => JavaSystem.Exit(exitCode);
	}
}
