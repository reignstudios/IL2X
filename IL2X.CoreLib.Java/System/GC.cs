namespace System
{
	/// <summary>
	/// The collector is the one of the JVM. So far only what the classes of the library themselves call is
	/// here: no finalizer of a program runs yet, so there is nothing to suppress.
	/// </summary>
	public static class GC
	{
		public static void SuppressFinalize(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
		}

		public static void ReRegisterForFinalize(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
		}

		/// <summary>An object a method still names is alive to the JVM while the method runs.</summary>
		public static void KeepAlive(object? obj) { }
	}
}
