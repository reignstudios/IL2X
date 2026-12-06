using System.Threading;
using IL2X.Runtime;

namespace System
{
	public static class Environment
	{
		/// <summary>
		/// The number of the running thread: 1 for the main thread.
		/// The C# compiler reads it in the code it generates for iterators.
		/// </summary>
		public static int CurrentManagedThreadId => Thread.CurrentThread.ManagedThreadId;

		/// <summary>The number of processors the program can use; 1 on platforms that cannot tell.</summary>
		public static int ProcessorCount => RuntimeNative.EnvironmentProcessorCount();

		public static string NewLine => "\n";

		/// <summary>The directory relative paths start from. Deviation from .NET: only known on Windows and POSIX systems.</summary>
		public static string CurrentDirectory
		{
			get => System.IO.FileSystem.CurrentDirectory;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				System.IO.FileSystem.CurrentDirectory = value;
			}
		}

		/// <summary>Milliseconds on a clock that only moves forward. Deviation from .NET: counted from an arbitrary point, not from the start of the system.</summary>
		public static long TickCount64 => RuntimeNative.TimeTicks() / RuntimeNative.TimeTicksPerSecond() * 1000 + RuntimeNative.TimeTicks() % RuntimeNative.TimeTicksPerSecond() * 1000 / RuntimeNative.TimeTicksPerSecond();

		public static int TickCount => (int)TickCount64;
	}
}
