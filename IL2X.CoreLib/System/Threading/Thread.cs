using IL2X.Runtime;

namespace System.Threading
{
	public static class Timeout
	{
		public const int Infinite = -1;
	}

	/// <summary>
	/// Deviation from .NET: programs compiled by IL2X run on a single thread. Threads cannot be created;
	/// this class only offers what makes sense for the one thread there is.
	/// </summary>
	public sealed class Thread
	{
		private Thread()
		{
		}

		/// <summary>Suspends the program for the given number of milliseconds; Timeout.Infinite waits forever.</summary>
		public static void Sleep(int millisecondsTimeout)
		{
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException(nameof(millisecondsTimeout));

			while (millisecondsTimeout == Timeout.Infinite) RuntimeNative.TimeSleep(int.MaxValue);
			RuntimeNative.TimeSleep(millisecondsTimeout);
		}
	}
}
