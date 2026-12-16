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

		// Read by the generated entry point when Main returns nothing, in a program that sets it.
		private static int s_exitCode;

		/// <summary>
		/// What the program returns to the operating system when Main returns nothing; 0 unless the program
		/// set it. A Main that returns a number returns that number, whatever this is.
		/// </summary>
		public static int ExitCode
		{
			get => s_exitCode;
			set => s_exitCode = value;
		}

		/// <summary>Always false: a program ends without a phase in which it is being shut down.</summary>
		public static bool HasShutdownStarted => false;

		/// <summary>The number of processors the program can use; 1 on platforms that cannot tell.</summary>
		public static int ProcessorCount => RuntimeNative.EnvironmentProcessorCount();

		/// <summary>
		/// The number the system gave the process of the program. In the browser and in Native Client, where
		/// there are no processes, it is 42, as in .NET in the browser.
		/// </summary>
		public static int ProcessId => RuntimeNative.ProcessId();

		/// <summary>The operating system the program runs on and its version (the release of the kernel outside Windows).</summary>
		public static OperatingSystem OSVersion => OperatingSystem.Current;

		/// <summary>
		/// The version of the runtime.
		/// Deviation from .NET: there is no runtime with a version of its own; it is the version of .NET whose
		/// libraries the core library follows.
		/// </summary>
		public static Version Version => new Version(10, 0, 0);

		/// <summary>Whether the program is a 64-bit one.</summary>
		public static bool Is64BitProcess => IntPtr.Size == 8;

		/// <summary>
		/// Whether the operating system is a 64-bit one.
		/// Deviation from .NET: the same as <see cref="Is64BitProcess"/>, so a 32-bit program says false on a 64-bit system.
		/// </summary>
		public static bool Is64BitOperatingSystem => IntPtr.Size == 8;

		/// <summary>
		/// The value of an environment variable of the process, or null when there is no such variable.
		/// Deviation from .NET: a variable that is set to nothing gives "" on every system.
		/// </summary>
		public static unsafe string? GetEnvironmentVariable(string variable)
		{
			if (variable == null) throw new ArgumentNullException("variable");
			if (variable.Length == 0 || variable.IndexOf('\0') >= 0 || variable.IndexOf('=') >= 0) return null;

			fixed (char* name = &variable.GetRawStringData())
			{
				char* buffer = stackalloc char[256];
				int length = RuntimeNative.EnvironmentGetVariable(name, variable.Length, buffer, 256);
				if (length < 0) return null;
				if (length <= 256) return new string(buffer, 0, length);

				// the value can change between the two calls: ask until it fits
				while (true)
				{
					char[] larger = new char[length];
					fixed (char* chars = larger)
					{
						int again = RuntimeNative.EnvironmentGetVariable(name, variable.Length, chars, larger.Length);
						if (again < 0) return null;
						if (again <= larger.Length) return new string(chars, 0, again);
						length = again;
					}
				}
			}
		}

		/// <summary>
		/// What the program was started with: element 0 is the program, the arguments Main gets come after it.
		/// A new array every time, like .NET.
		///
		/// Element 0 is the program as the system names it to the entry point of C: on Windows the way it was
		/// written on the command line (a full path when the program that started it gave one), under Node the
		/// path of the .js file of the program, under sel_ldr the .nexe file as it was given.
		/// Deviation from .NET: started with 'dotnet App.dll', .NET gives the path of App.dll.
		/// </summary>
		public static string[] GetCommandLineArgs() => Startup.GetCommandLineArgs();

		/// <summary>The end of a line on the system the program runs on: "\r\n" on Windows and "\n" everywhere else, like .NET.</summary>
		public static string NewLine => InteropNative.OSPlatform() == OSInfoPlatform.Windows ? "\r\n" : "\n";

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
