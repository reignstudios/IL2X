namespace System.Threading
{
	public static class Timeout
	{
		public const int Infinite = -1;

		/// <summary>The timeout of -1 milliseconds: wait without limit.</summary>
		public static readonly TimeSpan InfiniteTimeSpan = new TimeSpan(-TimeSpan.TicksPerMillisecond);
	}
}
