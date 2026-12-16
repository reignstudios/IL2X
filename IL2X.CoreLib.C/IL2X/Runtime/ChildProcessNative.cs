namespace IL2X.Runtime
{
	/// <summary>Functions of il2x_child.h: starting a process, waiting for it and ending it.</summary>
	internal static unsafe class ChildProcessNative
	{
		internal const int KindNone = 0;
		internal const int KindWindows = 1;
		internal const int KindPosix = 2;

		internal const int Ok = 0;
		internal const int Failed = 1;
		internal const int Unsupported = 2;
		internal const int NoMemory = 3;

		internal const int NoWindow = 1;
		internal const int Shell = 2;

		/// <summary>How processes are started on this platform: one of the Kind constants.</summary>
		[NativeExtern(NativeTarget.C, "il2x_child_kind", Header = "il2x_child.h")]
		internal static extern int Kind();

		/// <summary>Windows: starts what a command line names. The texts end with a 0; directory may be null.</summary>
		[NativeExtern(NativeTarget.C, "il2x_child_start_command", Header = "il2x_child.h")]
		internal static extern int StartCommand(char* commandLine, char* directory, int flags, void** handle, int* id, int* error);

		/// <summary>Windows: lets the shell open a file, a program or a link. No handle when no process was started for it.</summary>
		[NativeExtern(NativeTarget.C, "il2x_child_start_shell", Header = "il2x_child.h")]
		internal static extern int StartShell(char* file, char* arguments, char* directory, char* verb, int windowStyle, void** handle, int* id, int* error);

		/// <summary>POSIX: starts a program; arguments holds count texts in UTF-8, each ends with a 0, the first is the program.</summary>
		[NativeExtern(NativeTarget.C, "il2x_child_start_arguments", Header = "il2x_child.h")]
		internal static extern int StartArguments(byte* arguments, int count, byte* directory, int flags, void** handle, int* id, int* error);

		/// <summary>1 and the exit code when the process has ended, 0 when the time is over, -1 when the system refuses.</summary>
		[NativeExtern(NativeTarget.C, "il2x_child_wait", Header = "il2x_child.h")]
		internal static extern int Wait(void* handle, int id, int milliseconds, int* exitCode);

		[NativeExtern(NativeTarget.C, "il2x_child_kill", Header = "il2x_child.h")]
		internal static extern bool Kill(void* handle, int id);

		[NativeExtern(NativeTarget.C, "il2x_child_close", Header = "il2x_child.h")]
		internal static extern void Close(void* handle);
	}
}
