namespace IL2X.Runtime
{
	/// <summary>
	/// What the host of a library asks of the program: to end. A class of its own, so that only a library whose
	/// program asks (Environment.HasShutdownStarted) has it; in a program that starts itself nothing reads the
	/// field, and the class is not part of the jar.
	/// </summary>
	internal static class LibraryShutdown
	{
		// Set by IL2X_Shutdown of the class IL2X.Main, which the compiler writes into a library, from whatever
		// thread the host calls it on. Volatile: a loop on any thread of the program reads it every time.
		internal static volatile bool s_requested;
	}
}
