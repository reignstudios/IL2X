namespace System.Threading
{
	/// <summary>
	/// Operations on a variable that no other thread can come between.
	///
	/// The target has no threads yet (the program is the one thread that runs Main), so each of these is the
	/// plain operation. They become atomic together with threads.
	/// </summary>
	public static class Interlocked
	{
		public static int Increment(ref int location) => ++location;
		public static long Increment(ref long location) => ++location;
		public static int Decrement(ref int location) => --location;
		public static long Decrement(ref long location) => --location;

		public static int Add(ref int location1, int value) => location1 += value;
		public static long Add(ref long location1, long value) => location1 += value;

		public static int Exchange(ref int location1, int value)
		{
			int before = location1;
			location1 = value;
			return before;
		}

		public static long Exchange(ref long location1, long value)
		{
			long before = location1;
			location1 = value;
			return before;
		}

		public static object? Exchange(ref object? location1, object? value)
		{
			object? before = location1;
			location1 = value;
			return before;
		}

		public static T Exchange<T>(ref T location1, T value) where T : class?
		{
			T before = location1;
			location1 = value;
			return before;
		}

		public static int CompareExchange(ref int location1, int value, int comparand)
		{
			int before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		public static long CompareExchange(ref long location1, long value, long comparand)
		{
			long before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		public static object? CompareExchange(ref object? location1, object? value, object? comparand)
		{
			object? before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		/// <summary>Stores the value when the variable holds the comparand, compared by identity. Returns what the variable held before.</summary>
		public static T CompareExchange<T>(ref T location1, T value, T comparand) where T : class?
		{
			T before = location1;
			if ((object?)before == (object?)comparand) location1 = value;
			return before;
		}

		public static long Read(ref readonly long location) => location;
	}
}
