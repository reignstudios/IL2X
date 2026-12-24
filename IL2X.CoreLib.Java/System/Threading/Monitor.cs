namespace System.Threading
{
	/// <summary>
	/// The lock of an object. A program of this target has one thread so far, so taking a lock only checks
	/// the object; the monitors of the JVM come with threads.
	/// </summary>
	public static class Monitor
	{
		public static void Enter(object obj)
		{
			if (obj is null) throw new ArgumentNullException("obj");
		}

		public static void Enter(object obj, ref bool lockTaken)
		{
			if (lockTaken) throw new ArgumentException("The lock is taken already.", "lockTaken");
			if (obj is null) throw new ArgumentNullException("obj");
			lockTaken = true;
		}

		public static bool TryEnter(object obj)
		{
			if (obj is null) throw new ArgumentNullException("obj");
			return true;
		}

		public static void TryEnter(object obj, ref bool lockTaken)
		{
			if (lockTaken) throw new ArgumentException("The lock is taken already.", "lockTaken");
			if (obj is null) throw new ArgumentNullException("obj");
			lockTaken = true;
		}

		public static void Exit(object obj)
		{
			if (obj is null) throw new ArgumentNullException("obj");
		}

		public static bool IsEntered(object obj)
		{
			if (obj is null) throw new ArgumentNullException("obj");
			return true;
		}
	}
}
