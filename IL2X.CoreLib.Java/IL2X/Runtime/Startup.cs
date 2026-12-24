namespace IL2X.Runtime
{
	/// <summary>
	/// What the entry point of a program uses. The JVM gives <c>main</c> the arguments as strings, without
	/// the name of the program, which is what Main takes: nothing is converted.
	/// </summary>
	internal static class Startup
	{
		internal static string[] CreateArguments(string[] arguments) => arguments;
	}
}
