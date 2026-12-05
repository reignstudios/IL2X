namespace System
{
	public static class Environment
	{
		/// <summary>
		/// Deviation from .NET: the runtime is single threaded, so this is always 1.
		/// The C# compiler reads it in the code it generates for iterators.
		/// </summary>
		public static int CurrentManagedThreadId => 1;

		public static string NewLine => "\n";
	}
}
