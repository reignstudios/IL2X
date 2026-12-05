using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of the hand written native runtime (IL2X.CoreLib/Native) used by the managed core library.
	/// </summary>
	internal static unsafe class RuntimeNative
	{
		[NativeExtern(NativeTarget.C, "il2x_object_type_name", Header = "il2x_runtime.h")]
		internal static extern byte* ObjectTypeName(object obj);

		[NativeExtern(NativeTarget.C, "il2x_object_hash_code", Header = "il2x_runtime.h")]
		internal static extern int ObjectHashCode(object obj);

		[NativeExtern(NativeTarget.C, "il2x_array_copy", Header = "il2x_runtime.h")]
		internal static extern bool ArrayCopy(Array source, int sourceIndex, Array destination, int destinationIndex, int length);

		[NativeExtern(NativeTarget.C, "il2x_array_clear", Header = "il2x_runtime.h")]
		internal static extern void ArrayClear(Array array, int index, int length);

		[NativeExtern(NativeTarget.C, "memmove", Header = "<string.h>")]
		internal static extern void* MemoryCopy(void* destination, void* source, nuint byteCount);

		[NativeExtern(NativeTarget.C, "il2x_console_write", Header = "il2x_console.h")]
		internal static extern void ConsoleWrite(char* chars, int length);

		/// <summary>The next UTF-16 code unit of the standard input, or -1 at its end.</summary>
		[NativeExtern(NativeTarget.C, "il2x_console_read", Header = "il2x_console.h")]
		internal static extern int ConsoleRead();

		// ---- files: the status results are the FileStatus constants, modes and origins the values of the System.IO enums ----

		[NativeExtern(NativeTarget.C, "il2x_file_open", Header = "il2x_file.h")]
		internal static extern int FileOpen(char* path, int pathLength, int mode, int access, void** file);

		[NativeExtern(NativeTarget.C, "il2x_file_close", Header = "il2x_file.h")]
		internal static extern bool FileClose(void* file);

		/// <summary>The number of bytes read, 0 at the end of the file, -1 on failure.</summary>
		[NativeExtern(NativeTarget.C, "il2x_file_read", Header = "il2x_file.h")]
		internal static extern int FileRead(void* file, byte* buffer, int count);

		[NativeExtern(NativeTarget.C, "il2x_file_write", Header = "il2x_file.h")]
		internal static extern bool FileWrite(void* file, byte* buffer, int count);

		/// <summary>The new position, -1 on failure.</summary>
		[NativeExtern(NativeTarget.C, "il2x_file_seek", Header = "il2x_file.h")]
		internal static extern long FileSeek(void* file, long offset, int origin);

		/// <summary>The size of the file, -1 on failure.</summary>
		[NativeExtern(NativeTarget.C, "il2x_file_length", Header = "il2x_file.h")]
		internal static extern long FileLength(void* file);

		[NativeExtern(NativeTarget.C, "il2x_file_set_length", Header = "il2x_file.h")]
		internal static extern int FileSetLength(void* file, long length);

		[NativeExtern(NativeTarget.C, "il2x_file_flush", Header = "il2x_file.h")]
		internal static extern bool FileFlush(void* file);

		[NativeExtern(NativeTarget.C, "il2x_file_exists", Header = "il2x_file.h")]
		internal static extern bool FileExists(char* path, int pathLength);

		[NativeExtern(NativeTarget.C, "il2x_file_delete", Header = "il2x_file.h")]
		internal static extern int FileDelete(char* path, int pathLength);

		[NativeExtern(NativeTarget.C, "il2x_time_ticks", Header = "il2x_time.h")]
		internal static extern long TimeTicks();

		[NativeExtern(NativeTarget.C, "il2x_time_ticks_per_second", Header = "il2x_time.h")]
		internal static extern long TimeTicksPerSecond();

		[NativeExtern(NativeTarget.C, "il2x_time_sleep", Header = "il2x_time.h")]
		internal static extern void TimeSleep(int milliseconds);
	}

	/// <summary>Results of the native file functions (the IL2X_FILE constants of il2x_file.h).</summary>
	internal static class FileStatus
	{
		internal const int Ok = 0;
		internal const int NotFound = 1;
		internal const int AccessDenied = 2;
		internal const int Exists = 3;
		internal const int Error = 4;
		internal const int Unsupported = 5;
	}
}
