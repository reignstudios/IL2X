using IL2X.Java.Lang;

namespace System
{
	public static class Environment
	{
		/// <summary>What ends a line on the system the program runs on: the line separator of the JVM.</summary>
		public static string NewLine { get; } = JavaSystem.LineSeparator();

		public static void Exit(int exitCode) => JavaSystem.Exit(exitCode);

		/// <summary>The number of the thread that runs. A program of this target has one thread so far.</summary>
		public static int CurrentManagedThreadId => System.Threading.Thread.CurrentThread.ManagedThreadId;

		/// <summary>
		/// The directory relative paths start from: the one the JVM was started in, until the program sets
		/// another. Java itself cannot change it, so the core library keeps it.
		/// </summary>
		public static string CurrentDirectory
		{
			get => System.IO.FileSystem.CurrentDirectory;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				System.IO.FileSystem.CurrentDirectory = value;
			}
		}

		public static int TickCount => (int)(JavaSystem.NanoTime() / 1000000);

		// Read by the main of the jar when Main returns nothing, in a program that sets it.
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

		/// <summary>The number of processors the JVM can use.</summary>
		public static int ProcessorCount => JavaRuntime.Current().AvailableProcessors();

		/// <summary>The operating system the JVM runs on and its version, from the properties os.name and os.version.</summary>
		public static OperatingSystem OSVersion => OperatingSystem.Current;

		/// <summary>The version of .NET whose libraries the core library follows: there is no runtime with a version of its own.</summary>
		public static Version Version => new Version(10, 0, 0);

		/// <summary>True: a native integer has 64 bits on this target, whatever the JVM is.</summary>
		public static bool Is64BitProcess => true;

		public static bool Is64BitOperatingSystem => true;

		/// <summary>The value of an environment variable of the process, or null when there is no such variable.</summary>
		public static string? GetEnvironmentVariable(string variable)
		{
			if (variable == null) throw new ArgumentNullException("variable");
			if (variable.Length == 0 || variable.IndexOf('\0') >= 0 || variable.IndexOf('=') >= 0) return null;
			return JavaProperties.Variable(variable);
		}

		/// <summary>
		/// What the program was started with: element 0 is the program, the arguments Main gets come after it.
		/// A new array every time, like .NET. Element 0 is the class path of the JVM: the jar as it was named
		/// to <c>java -jar</c>.
		/// </summary>
		public static string[] GetCommandLineArgs() => IL2X.Runtime.Startup.GetCommandLineArgs();
		public static long TickCount64 => JavaSystem.NanoTime() / 1000000;
	}
}
