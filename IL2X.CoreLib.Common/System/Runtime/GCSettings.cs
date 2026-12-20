namespace System.Runtime
{
	public enum GCLatencyMode
	{
		Batch = 0,
		Interactive = 1,
		LowLatency = 2,
		SustainedLowLatency = 3,
		NoGCRegion = 4
	}

	public enum GCLargeObjectHeapCompactionMode
	{
		Default = 1,
		CompactOnce = 2
	}

	/// <summary>
	/// The settings of the garbage collector of .NET. Deviation from .NET: the collectors IL2X supports have
	/// none of these modes. The properties start with the values a .NET program starts with, and setting one
	/// changes nothing about how memory is collected.
	/// </summary>
	public static class GCSettings
	{
		private static GCLatencyMode s_latencyMode = GCLatencyMode.Interactive;
		private static GCLargeObjectHeapCompactionMode s_compactionMode = GCLargeObjectHeapCompactionMode.Default;

		public static bool IsServerGC => false;

		public static GCLatencyMode LatencyMode
		{
			get => s_latencyMode;
			set
			{
				if (value < GCLatencyMode.Batch || value > GCLatencyMode.SustainedLowLatency) throw new ArgumentOutOfRangeException("value", "Enum value was out of legal range.");
				s_latencyMode = value;
			}
		}

		public static GCLargeObjectHeapCompactionMode LargeObjectHeapCompactionMode
		{
			get => s_compactionMode;
			set
			{
				if (value < GCLargeObjectHeapCompactionMode.Default || value > GCLargeObjectHeapCompactionMode.CompactOnce) throw new ArgumentOutOfRangeException("value", "Enum value was out of legal range.");
				s_compactionMode = value;
			}
		}
	}
}
