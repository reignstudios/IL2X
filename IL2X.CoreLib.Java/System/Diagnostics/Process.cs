using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;
using IL2X.Java.IO;
using IL2X.Java.Lang;
using IL2X.Java.Util;
using IL2X.Runtime;

namespace System.Diagnostics
{
	/// <summary>
	/// A process this program started, or this program itself (<see cref="GetCurrentProcess"/>).
	///
	/// A process is started by the JVM (java.lang.ProcessBuilder), which is what follows it too.
	///
	/// Deviations from .NET:
	/// - A file whose name ends in ".jar" is started with the Java that runs this program
	///   (<c>java -jar file arguments</c>): a program of this target is a jar, and a jar is no program to
	///   the system.
	/// - With <see cref="ProcessStartInfo.UseShellExecute"/> a file the system does not run as a program is
	///   handed to the program of the desktop that opens files (explorer on Windows, open on macOS, xdg-open
	///   elsewhere), and the process the program gets is that one. <see cref="ProcessStartInfo.Verb"/>,
	///   <see cref="ProcessStartInfo.WindowStyle"/> and <see cref="ProcessStartInfo.CreateNoWindow"/> are
	///   kept and change nothing: Java has nothing for them.
	/// - Only processes this program started can be waited for and ended. There is no list of the processes
	///   of the system (GetProcesses, GetProcessById), and of this program itself only <see cref="Id"/> and
	///   <see cref="ProcessName"/> are known.
	/// - The standard input and output of a process are those of this program; they cannot be redirected.
	///   There are no events (Exited), no modules and threads, no times and no memory figures.
	/// - Process is not a Component, and it has no finalizer.
	/// - The number of the Win32Exception of a start that fails is the one the system gave Java, read from
	///   the message of Java (2 where it names none), and the text is the one of Java.
	/// - On Windows the command line is put together by Java, from arguments this class prepares for it
	///   (<see cref="ForJava"/>). A program reads each argument as it was given; the text of the command
	///   line can differ from the one .NET writes in where the quotes are. A JVM that was started with
	///   <c>-Djdk.lang.Process.allowAmbiguousCommands=false</c> writes the quotes itself, and an argument
	///   that begins and ends with a quote then loses the two.
	/// </summary>
	public class Process : IDisposable
	{
		private const int StateNone = 0;
		private const int StateRunning = 1;
		private const int StateExited = 2;
		private const int StateCurrent = 3;

		private ProcessStartInfo? startInfo;
		private JavaProcess? handle;
		private int id;
		private int state;
		private int exitCode;
		private bool disposed;

		public Process()
		{
		}

		/// <summary>What <see cref="Start()"/> starts.</summary>
		public ProcessStartInfo StartInfo
		{
			get
			{
				if (startInfo == null)
				{
					if (state != StateNone) throw new InvalidOperationException("Process was not started by this object, so requested information cannot be determined.");
					startInfo = new ProcessStartInfo();
				}
				return startInfo;
			}
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				if (state != StateNone) throw new InvalidOperationException("Process is already associated with a real process, so the requested operation cannot be performed.");
				startInfo = value;
			}
		}

		/// <summary>This program. Only <see cref="Id"/> and <see cref="ProcessName"/> are known of it.</summary>
		public static Process GetCurrentProcess()
		{
			var process = new Process();
			process.id = Environment.ProcessId;
			process.state = StateCurrent;
			return process;
		}

		/// <summary>Starts a process. Never null here: see the class.</summary>
		public static Process? Start(ProcessStartInfo startInfo)
		{
			if (startInfo == null) throw new ArgumentNullException("startInfo");

			var process = new Process();
			process.startInfo = startInfo;
			return process.Start() ? process : null;
		}

		public static Process Start(string fileName) => Start(new ProcessStartInfo(fileName))!;

		public static Process Start(string fileName, string arguments) => Start(new ProcessStartInfo(fileName, arguments))!;

		public static Process Start(string fileName, IEnumerable<string> arguments) => Start(new ProcessStartInfo(fileName, arguments))!;

		/// <summary>Starts what <see cref="StartInfo"/> says. Always true here: see the class.</summary>
		public bool Start()
		{
			if (disposed) throw new ObjectDisposedException("Process");
			Close();

			ProcessStartInfo info = StartInfo;
			if (info.FileName.Length == 0) throw new InvalidOperationException("Cannot start process because a file name has not been provided.");
			if (info.Arguments.Length != 0 && info.HasArgumentList) throw new InvalidOperationException("Only one of Arguments or ArgumentList may be used.");

			// the directory this program is in is one the library keeps (Java cannot change the one of the
			// process), so it is named to every program that is started
			string directory = info.WorkingDirectory.Length != 0 ? Path.GetFullPath(info.WorkingDirectory) : Directory.GetCurrentDirectory();
			string file = info.FileName;
			if (file.IndexOf('/') >= 0 || file.IndexOf('\\') >= 0) file = Path.GetFullPath(file);

			int error = 0;
			string problem = "";
			JavaProcess? started = null;
			if (!Directory.Exists(directory))
			{
				error = OperatingSystem.IsWindows() ? 267 : 2;
				problem = OperatingSystem.IsWindows() ? "The directory name is invalid." : "No such file or directory";
			}
			else if (IsJar(file))
			{
				file = Path.GetFullPath(file);
				if (!File.Exists(file))
				{
					error = 2;
					problem = OperatingSystem.IsWindows() ? "The system cannot find the file specified." : "No such file or directory";
				}
				else
				{
					var command = new List<string>();
					command.Add(JavaProgram());
					command.Add("-jar");
					command.Add(file);
					info.AddArgumentsTo(command);
					started = Run(command, 3, true, directory, out error, out problem);
				}
			}
			else
			{
				var command = new List<string>();
				command.Add(file);
				info.AddArgumentsTo(command);
				started = Run(command, 1, false, directory, out error, out problem);

				// not a program: what the desktop opens files with opens it, if it is there at all
				if (started == null && info.UseShellExecute && (file.IndexOf("://") >= 0 || File.Exists(file) || Directory.Exists(file)))
				{
					command.Clear();
					command.Add(OperatingSystem.IsWindows() ? "explorer.exe" : OperatingSystem.IsMacOS() ? "open" : "xdg-open");
					command.Add(file);
					started = Run(command, 1, false, directory, out error, out problem);
				}
			}

			if (started == null)
			{
				throw new Win32Exception(error, "An error occurred trying to start process '" + info.FileName + "' with working directory '" + directory + "'. " + problem);
			}

			handle = started;
			id = (int)started.Pid();
			state = StateRunning;
			return true;
		}

		private static bool IsJar(string file) => file.EndsWith(".jar", StringComparison.OrdinalIgnoreCase);

		/// <summary>The Java that runs this program, as a program file.</summary>
		private static string JavaProgram()
		{
			string home = JavaProperties.Get("java.home") ?? "";
			if (home.Length == 0) return "java";
			return Path.Combine(home, "bin", OperatingSystem.IsWindows() ? "java.exe" : "java");
		}

		/// <summary>
		/// Starts a program with its arguments (from <paramref name="firstArgument"/> on;
		/// <paramref name="ofJava"/>: they are read by the java program). Null when it could not be started,
		/// with the error of the system and what Java said.
		/// </summary>
		private static JavaProcess? Run(List<string> command, int firstArgument, bool ofJava, string directory, out int error, out string problem)
		{
			error = 0;
			problem = "";
			string[] words = command.ToArray();
			if (OperatingSystem.IsWindows())
			{
				bool quoted = JavaQuotes();
				for (int i = firstArgument; i < words.Length; ++i) words[i] = ForJava(words[i], ofJava, quoted);
			}

			try
			{
				JavaProcessBuilder builder = JavaProcessBuilder.Create(words);
				builder.Directory(JavaFile.Create(directory));
				builder.InheritIO();
				return builder.Start();
			}
			catch (JavaRuntimeException exception)
			{
				// "Cannot run program "x" (in directory "y"): CreateProcess error=2, The system cannot find the file specified"
				problem = exception.JavaMessage;
				error = 2;
				int at = problem.LastIndexOf("error=", StringComparison.Ordinal);
				if (at >= 0)
				{
					int number = 0;
					int i = at + 6;
					while (i < problem.Length && char.IsAsciiDigit(problem[i])) number = number * 10 + (problem[i++] - '0');
					if (i != at + 6) error = number;
					if (i + 1 < problem.Length && problem[i] == ',') problem = problem.Substring(i + 1).Trim();
				}
				return null;
			}
		}

		/// <summary>Whether this JVM was told to write every quote of a Windows command line itself.</summary>
		private static bool JavaQuotes()
		{
			string? allowed = JavaProperties.Get("jdk.lang.Process.allowAmbiguousCommands");
			return allowed != null && allowed.Equals("false", StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// An argument the way Java has to be given it on Windows, so that the program reads what was meant.
		/// Java puts an argument with a space or a tab into quotes and doubles the backslashes at its end, and
		/// by default does nothing for a quote inside: such a quote is written here as the C runtime of Windows
		/// reads one, with a backslash in front of it and the backslashes before that doubled. An argument that
		/// ends in such a quote is one Java never takes for quoted already. A JVM that writes the quotes
		/// itself (<paramref name="quoted"/>) does that for a quote inside too.
		///
		/// The java program replaces an argument with * or ? by the files of that name, unless the argument is
		/// in quotes: such an argument of a jar is given in quotes, which Java then leaves alone.
		/// </summary>
		private static string ForJava(string argument, bool ofJava, bool quoted)
		{
			if (quoted || argument.IndexOf('"') < 0)
			{
				if (argument.IndexOf('"') >= 0) return argument;
				if (!ofJava || (argument.IndexOf('*') < 0 && argument.IndexOf('?') < 0)) return argument;
				if (argument.IndexOf(' ') >= 0 || argument.IndexOf('\t') >= 0) return argument;

				int atEnd = 0;
				while (atEnd < argument.Length && argument[argument.Length - 1 - atEnd] == '\\') ++atEnd;
				return "\"" + argument + new string('\\', atEnd) + "\"";
			}

			var builder = new StringBuilder();
			int backslashes = 0;
			for (int i = 0; i < argument.Length; ++i)
			{
				char c = argument[i];
				if (c == '\\')
				{
					++backslashes;
				}
				else if (c == '"')
				{
					// as many again, and one for the quote
					builder.Append('\\', backslashes + 1);
					backslashes = 0;
				}
				else
				{
					backslashes = 0;
				}
				builder.Append(c);
			}
			return builder.ToString();
		}

		private void ThrowIfNone()
		{
			if (state == StateNone) throw new InvalidOperationException("No process is associated with this object.");
		}

		/// <summary>The number the system gave the process.</summary>
		public int Id
		{
			get
			{
				ThrowIfNone();
				return id;
			}
		}

		/// <summary>
		/// The name of the program without directory and extension. Known for this program only
		/// (<see cref="GetCurrentProcess"/>), from the way it was started: the name of its jar.
		/// </summary>
		public string ProcessName
		{
			get
			{
				ThrowIfNone();
				if (state != StateCurrent) throw new PlatformNotSupportedException("IL2X knows the name of its own process only.");

				string[] arguments = Environment.GetCommandLineArgs();
				return arguments.Length != 0 ? Path.GetFileNameWithoutExtension(arguments[0]) ?? "" : "";
			}
		}

		// asks once; a process that has ended is remembered
		private bool Wait(int milliseconds)
		{
			if (state == StateExited) return true;

			JavaProcess process = handle!;
			try
			{
				if (milliseconds < 0) process.WaitFor();
				else if (milliseconds == 0)
				{
					if (process.IsAlive()) return false;
				}
				else if (!process.WaitFor(milliseconds, TimeUnit.Milliseconds)) return false;

				exitCode = process.ExitValue();
			}
			catch (JavaRuntimeException)
			{
				// a wait Java broke off: the process is asked again by the next call
				return false;
			}

			state = StateExited;
			return true;
		}

		/// <summary>True when the process has ended.</summary>
		public bool HasExited
		{
			get
			{
				ThrowIfNone();
				return state != StateCurrent && Wait(0);
			}
		}

		/// <summary>What the process returned. On POSIX systems 128 plus the signal for a process a signal ended.</summary>
		public int ExitCode
		{
			get
			{
				if (!HasExited) throw new InvalidOperationException("Process must exit before requested information can be determined.");
				return exitCode;
			}
		}

		/// <summary>Waits until the process has ended.</summary>
		public void WaitForExit() => WaitForExit(-1);

		/// <summary>Waits until the process has ended, at most the given time; -1 is without limit. True when it has ended.</summary>
		public bool WaitForExit(int milliseconds)
		{
			if (milliseconds < -1) throw new ArgumentOutOfRangeException("milliseconds");
			ThrowIfNone();
			if (state == StateCurrent) throw new InvalidOperationException("A process cannot wait for its own end.");
			return Wait(milliseconds);
		}

		public bool WaitForExit(TimeSpan timeout)
		{
			double milliseconds = timeout.TotalMilliseconds;
			if (milliseconds < -1 || milliseconds > int.MaxValue) throw new ArgumentOutOfRangeException("timeout");
			return WaitForExit((int)milliseconds);
		}

		/// <summary>Ends the process at once. Nothing happens when it has ended already.</summary>
		public void Kill()
		{
			ThrowIfNone();
			if (state == StateCurrent) throw new InvalidOperationException("A process cannot end itself this way.");
			if (Wait(0)) return;

			handle!.DestroyForcibly();
		}

		/// <summary>Gives up what the object holds of the process. The process runs on.</summary>
		public void Close()
		{
			handle = null;
			id = 0;
			state = StateNone;
		}

		public void Dispose()
		{
			Dispose(true);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (disposed) return;
			Close();
			disposed = true;
		}

		public override string ToString() => state == StateCurrent ? "System.Diagnostics.Process (" + ProcessName + ")" : "System.Diagnostics.Process";
	}
}
