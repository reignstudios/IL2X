using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;
using IL2X.Runtime;

namespace System.Diagnostics
{
	/// <summary>
	/// A process this program started, or this program itself (<see cref="GetCurrentProcess"/>).
	///
	/// On Windows a process is started with CreateProcess, or by the shell with
	/// <see cref="ProcessStartInfo.UseShellExecute"/>, which also opens documents and links. On POSIX systems
	/// it is started with fork and exec; with UseShellExecute what is not a program is handed to xdg-open
	/// (open on macOS). The hosted targets (wasm, asm.js, NaCl, PNaCl) have no processes: Start throws
	/// PlatformNotSupportedException there, like .NET in a browser.
	///
	/// Deviations from .NET:
	/// - Only processes this program started can be waited for and ended. There is no list of the processes
	///   of the system (GetProcesses, GetProcessById), and of this program itself only <see cref="Id"/> and
	///   <see cref="ProcessName"/> are known.
	/// - The standard input and output of a process are those of this program; they cannot be redirected.
	///   There are no events (Exited), no modules and threads, no times and no memory figures.
	/// - Process is not a Component, and it has no finalizer: without Dispose or Close the handle of the
	///   process stays open until this program ends. On POSIX systems a process that has ended stays in the
	///   process table until this program has asked for it (WaitForExit, HasExited) or ends itself.
	/// - The message of the Win32Exception of a start that fails has the text of the system only for a file
	///   that is not found and for a refused access.
	/// </summary>
	public unsafe class Process : IDisposable
	{
		private const int StateNone = 0;
		private const int StateRunning = 1;
		private const int StateExited = 2;
		private const int StateCurrent = 3;

		private ProcessStartInfo? startInfo;
		private void* handle;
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

		/// <summary>
		/// Starts a process. Null when the shell opened the file without a new process, in a program that
		/// already ran.
		/// </summary>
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

		/// <summary>Starts what <see cref="StartInfo"/> says. False when the shell opened it without a new process.</summary>
		public bool Start()
		{
			if (disposed) throw new ObjectDisposedException("Process");
			Close();

			ProcessStartInfo info = StartInfo;
			if (info.FileName.Length == 0) throw new InvalidOperationException("Cannot start process because a file name has not been provided.");
			if (info.Arguments.Length != 0 && info.HasArgumentList) throw new InvalidOperationException("Only one of Arguments or ArgumentList may be used.");

			void* started = null;
			int startedId = 0;
			int error = 0;
			int result;

			switch (ChildProcessNative.Kind())
			{
				case ChildProcessNative.KindWindows:
					result = info.UseShellExecute ? StartWithShell(info, &started, &startedId, &error) : StartCommandLine(info, &started, &startedId, &error);
					break;

				case ChildProcessNative.KindPosix:
					result = StartArguments(info, &started, &startedId, &error);
					break;

				default:
					throw new PlatformNotSupportedException("System.Diagnostics.Process is not supported on this platform.");
			}

			if (result == ChildProcessNative.NoMemory) throw new OutOfMemoryException();
			if (result == ChildProcessNative.Unsupported) throw new PlatformNotSupportedException("System.Diagnostics.Process is not supported on this platform.");
			if (result != ChildProcessNative.Ok)
			{
				string directory = info.WorkingDirectory.Length != 0 ? info.WorkingDirectory : Directory.GetCurrentDirectory();
				throw new Win32Exception(error, "An error occurred trying to start process '" + info.FileName + "' with working directory '" + directory + "'. " + ErrorText(error));
			}

			// the shell opened it in a program that already ran
			if (started == null && startedId == 0) return false;

			handle = started;
			id = startedId;
			state = StateRunning;
			return true;
		}

		// the texts of the system for what goes wrong most often; the numbers are the same on Windows and POSIX for the first
		private static string ErrorText(int error)
		{
			bool windows = ChildProcessNative.Kind() == ChildProcessNative.KindWindows;
			if (error == 2) return windows ? "The system cannot find the file specified." : "No such file or directory";
			if (windows && error == 3) return "The system cannot find the path specified.";
			if (windows && error == 5) return "Access is denied.";
			if (!windows && error == 13) return "Permission denied";
			return "Error " + error.ToString() + ".";
		}

		private static char[]? WithEnd(string? text) => string.IsNullOrEmpty(text) ? null : (text + "\0").ToCharArray();

		private static int StartCommandLine(ProcessStartInfo info, void** started, int* startedId, int* error)
		{
			// the program in quotes unless it has them, then the arguments
			var builder = new StringBuilder();
			string fileName = info.FileName.Trim();
			bool quoted = fileName.Length >= 2 && fileName[0] == '"' && fileName[fileName.Length - 1] == '"';
			if (!quoted) builder.Append('"');
			builder.Append(fileName);
			if (!quoted) builder.Append('"');
			info.AppendArgumentsTo(builder);
			builder.Append('\0');

			char[] commandLine = builder.ToString().ToCharArray();
			char[]? directory = WithEnd(info.WorkingDirectory);
			fixed (char* command = commandLine)
			fixed (char* where = directory)
			{
				return ChildProcessNative.StartCommand(command, where, info.CreateNoWindow ? ChildProcessNative.NoWindow : 0, started, startedId, error);
			}
		}

		private static int StartWithShell(ProcessStartInfo info, void** started, int* startedId, int* error)
		{
			var builder = new StringBuilder();
			info.AppendArgumentsTo(builder);

			char[]? file = WithEnd(info.FileName);
			char[]? arguments = WithEnd(builder.ToString());
			char[]? directory = WithEnd(info.WorkingDirectory);
			char[]? verb = WithEnd(info.Verb);
			fixed (char* filePointer = file)
			fixed (char* argumentsPointer = arguments)
			fixed (char* directoryPointer = directory)
			fixed (char* verbPointer = verb)
			{
				return ChildProcessNative.StartShell(filePointer, argumentsPointer, directoryPointer, verbPointer, (int)info.WindowStyle, started, startedId, error);
			}
		}

		private static int StartArguments(ProcessStartInfo info, void** started, int* startedId, int* error)
		{
			var list = new List<string>();
			list.Add(info.FileName);
			info.AddArgumentsTo(list);

			// one after the other in UTF-8, each with a 0 at its end
			var builder = new StringBuilder();
			foreach (string argument in list)
			{
				// a 0 inside would end the argument early
				int end = argument.IndexOf('\0');
				builder.Append(end < 0 ? argument : argument.Substring(0, end));
				builder.Append('\0');
			}

			byte[] arguments = Encoding.UTF8.GetBytes(builder.ToString());
			byte[]? directory = info.WorkingDirectory.Length != 0 ? Encoding.UTF8.GetBytes(info.WorkingDirectory + "\0") : null;
			fixed (byte* argumentsPointer = arguments)
			fixed (byte* directoryPointer = directory)
			{
				return ChildProcessNative.StartArguments(argumentsPointer, list.Count, directoryPointer, info.UseShellExecute ? ChildProcessNative.Shell : 0, started, startedId, error);
			}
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
		/// (<see cref="GetCurrentProcess"/>), from the way it was started.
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

		// asks the system once; a process that has ended is remembered, the system may forget it
		private bool Wait(int milliseconds)
		{
			if (state == StateExited) return true;

			int code = 0;
			int result = ChildProcessNative.Wait(handle, id, milliseconds, &code);
			if (result == 0) return false;

			// when the system does not know the process any more, it has ended
			exitCode = result > 0 ? code : -1;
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

			if (!ChildProcessNative.Kill(handle, id) && !Wait(0)) throw new Win32Exception(5, "Access is denied.");
		}

		/// <summary>Gives up what the object holds of the process. The process runs on.</summary>
		public void Close()
		{
			if (handle != null) ChildProcessNative.Close(handle);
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
