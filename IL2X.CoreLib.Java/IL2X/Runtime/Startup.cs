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
