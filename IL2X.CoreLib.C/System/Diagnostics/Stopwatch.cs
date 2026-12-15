using IL2X.Runtime;

namespace System.Diagnostics
{
	/// <summary>
	/// Measures elapsed time with the clock of the native runtime (il2x_time).
	/// </summary>
	public class Stopwatch
	{
		/// <summary>Number of ticks per second of the clock behind GetTimestamp and ElapsedTicks.</summary>
		public static readonly long Frequency = RuntimeNative.TimeTicksPerSecond();

		/// <summary>False on platforms where the runtime only has the processor time clock of the C library.</summary>
		public static readonly bool IsHighResolution = Frequency >= 1000000;

		private long elapsed;
		private long started;
		private bool isRunning;

		public static Stopwatch StartNew()
		{
			var stopwatch = new Stopwatch();
			stopwatch.Start();
			return stopwatch;
		}

		public static long GetTimestamp() => RuntimeNative.TimeTicks();

		public bool IsRunning => isRunning;

		public void Start()
		{
			if (isRunning) return;
			started = GetTimestamp();
			isRunning = true;
		}

		public void Stop()
		{
			if (!isRunning) return;
			elapsed += GetTimestamp() - started;
			if (elapsed < 0) elapsed = 0;
			isRunning = false;
		}

		public void Reset()
		{
			elapsed = 0;
			started = 0;
			isRunning = false;
		}

		public void Restart()
		{
			elapsed = 0;
			started = GetTimestamp();
			isRunning = true;
		}

		/// <summary>The time since a value of <see cref="GetTimestamp"/> was taken.</summary>
		public static TimeSpan GetElapsedTime(long startingTimestamp) => GetElapsedTime(startingTimestamp, GetTimestamp());

		/// <summary>The time between two values of <see cref="GetTimestamp"/>.</summary>
		public static TimeSpan GetElapsedTime(long startingTimestamp, long endingTimestamp)
		{
			return new TimeSpan((long)((endingTimestamp - startingTimestamp) * ((double)TimeSpan.TicksPerSecond / Frequency)));
		}

		public long ElapsedTicks => isRunning ? elapsed + (GetTimestamp() - started) : elapsed;

		/// <summary>The elapsed time. Computed like in .NET: the ticks of the clock are scaled to ticks of 100 nanoseconds.</summary>
		public TimeSpan Elapsed => new TimeSpan((long)(ElapsedTicks * ((double)TimeSpan.TicksPerSecond / Frequency)));

		public long ElapsedMilliseconds
		{
			get
			{
				// split so that the multiplication cannot overflow, whatever the frequency is
				long ticks = ElapsedTicks;
				long frequency = Frequency;
				return ticks / frequency * 1000 + ticks % frequency * 1000 / frequency;
			}
		}
	}
}
