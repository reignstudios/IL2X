using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of the hand written native runtime (Native/C of the core library) used by the managed core library.
	/// </summary>
	internal static unsafe class RuntimeNative
	{
		[NativeExtern(NativeTarget.C, "il2x_object_type_name", Header = "il2x_runtime.h")]
		internal static extern byte* ObjectTypeName(object obj);

		[NativeExtern(NativeTarget.C, "il2x_object_hash_code", Header = "il2x_runtime.h")]
		internal static extern int ObjectHashCode(object obj);

		/// <summary>The runtime description of the type of the object (il2x_type).</summary>
		[NativeExtern(NativeTarget.C, "il2x_object_type", Header = "il2x_runtime.h")]
		internal static extern void* ObjectType(object obj);

		/// <summary>A new object of the same type with the same field values (arrays: the same elements).</summary>
		[NativeExtern(NativeTarget.C, "il2x_object_clone", Header = "il2x_runtime.h")]
		internal static extern object ObjectClone(object obj);

		[NativeExtern(NativeTarget.C, "il2x_array_copy", Header = "il2x_runtime.h")]
		internal static extern bool ArrayCopy(Array source, int sourceIndex, Array destination, int destinationIndex, int length);

		/// <summary>A new array of the same type with the same elements.</summary>
		[NativeExtern(NativeTarget.C, "il2x_array_clone", Header = "il2x_runtime.h")]
		internal static extern Array ArrayClone(Array array);

		/// <summary>A new array of the array type (a T[]) with all elements zeroed.</summary>
		[NativeExtern(NativeTarget.C, "il2x_new_array", Header = "il2x_runtime.h")]
		internal static extern Array NewArray(void* arrayType, nint length);

		[NativeExtern(NativeTarget.C, "il2x_array_clear", Header = "il2x_runtime.h")]
		internal static extern void ArrayClear(Array array, int index, int length);

		[NativeExtern(NativeTarget.C, "memmove", Header = "<string.h>")]
		internal static extern void* MemoryCopy(void* destination, void* source, nuint byteCount);

		[NativeExtern(NativeTarget.C, "il2x_console_write", Header = "il2x_console.h")]
		internal static extern void ConsoleWrite(char* chars, int length);

		/// <summary>Writes the text and a line feed in one piece, also when other threads write at the same time.</summary>
		[NativeExtern(NativeTarget.C, "il2x_console_write_line", Header = "il2x_console.h")]
		internal static extern void ConsoleWriteLine(char* chars, int length);

		[NativeExtern(NativeTarget.C, "il2x_console_write_error", Header = "il2x_console.h")]
		internal static extern void ConsoleWriteError(char* chars, int length);

		/// <summary>The next UTF-16 code unit of the standard input, or -1 at its end.</summary>
		[NativeExtern(NativeTarget.C, "il2x_console_read", Header = "il2x_console.h")]
		internal static extern int ConsoleRead();

		/// <summary>Whether the standard stream (0 input, 1 output, 2 error) is something else than a terminal.</summary>
		[NativeExtern(NativeTarget.C, "il2x_console_is_redirected", Header = "il2x_console.h")]
		internal static extern bool ConsoleIsRedirected(int stream);

		/// <summary>The colors of the text written to the terminal from now on: ConsoleColor values, or -1 for the color of the terminal.</summary>
		[NativeExtern(NativeTarget.C, "il2x_console_set_colors", Header = "il2x_console.h")]
		internal static extern void ConsoleSetColors(int foreground, int background);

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

		/// <summary>Gives the processor to another thread; false when the system says none was ready.</summary>
		[NativeExtern(NativeTarget.C, "il2x_time_yield", Header = "il2x_time.h")]
		internal static extern bool TimeYield();

		[NativeExtern(NativeTarget.C, "il2x_environment_processor_count", Header = "il2x_environment.h")]
		internal static extern int EnvironmentProcessorCount();

		/// <summary>
		/// Whether the program is built as a library a host application runs. The compiler puts the answer in
		/// place of the call, so what stands behind a test of it is no part of a program that starts itself.
		/// </summary>
		internal static extern bool IsLibrary { [RuntimeIntrinsic(RuntimeIntrinsics.ProgramIsLibrary)] get; }

		/// <summary>
		/// Whether the host application has asked the program to end (IL2X_Shutdown). Every call reads the
		/// memory the host writes. Only a library has it: called behind a test of <see cref="IsLibrary"/>.
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_shutdown_requested", Header = "il2x_shutdown.h")]
		internal static extern bool ShutdownRequested();

		/// <summary>The number the system gave this process; 42 where there are no processes.</summary>
		[NativeExtern(NativeTarget.C, "il2x_process_id", Header = "il2x_process.h")]
		internal static extern int ProcessId();

		/// <summary>The length of the value of an environment variable, stored in the buffer when it fits; -1 when there is no such variable.</summary>
		[NativeExtern(NativeTarget.C, "il2x_environment_get_variable", Header = "il2x_environment.h")]
		internal static extern int EnvironmentGetVariable(char* name, int nameLength, char* buffer, int capacity);

		/// <summary>The length of the path of a special folder of Windows, stored in a buffer of 260 characters; 0 when there is none.</summary>
		[NativeExtern(NativeTarget.C, "il2x_folder_path", Header = "il2x_folder.h")]
		internal static extern int FolderPath(int folder, int options, char* buffer);

		/// <summary>True when the program uses asm.js logical-thread emulation.</summary>
		[NativeExtern(NativeTarget.C, "il2x_thread_emulation", Header = "il2x_environment.h")]
		internal static extern bool ThreadEmulation();

		// ---- threads ----

		/// <summary>The Thread object of the running thread, or null when none was set yet (the main thread).</summary>
		[NativeExtern(NativeTarget.C, "il2x_thread_get_object", Header = "il2x_runtime.h")]
		internal static extern object? ThreadGetObject();

		/// <summary>The running thread is the one the program started on, not one native code started.</summary>
		[NativeExtern(NativeTarget.C, "il2x_thread_is_main", Header = "il2x_runtime.h")]
		internal static extern bool ThreadIsMain();

		[NativeExtern(NativeTarget.C, "il2x_thread_set_object", Header = "il2x_runtime.h")]
		internal static extern void ThreadSetObject(object? thread);

		// The functions of il2x_thread.h make a program one with threads: the compiler then switches the whole
		// runtime to its thread safe variant. Everything a program without threads needs is declared elsewhere.

		/// <summary>Starts a thread that calls run(thread). The result is one of the ThreadStartStatus constants.</summary>
		[NativeExtern(NativeTarget.C, "il2x_thread_start", Header = "il2x_thread.h")]
		internal static extern int ThreadStart(object thread, delegate*<object, void> run, int stackSize, ref bool started, ref bool background);

		[NativeExtern(NativeTarget.C, "il2x_thread_finish", Header = "il2x_thread.h")]
		internal static extern void ThreadFinish(ref bool finished, ref bool background);

		/// <summary>Whether the thread has finished. With a timeout the function waits at most once.</summary>
		[NativeExtern(NativeTarget.C, "il2x_thread_join", Header = "il2x_thread.h")]
		internal static extern bool ThreadJoin(ref bool finished, int timeoutMilliseconds);

		[NativeExtern(NativeTarget.C, "il2x_thread_is_alive", Header = "il2x_thread.h")]
		internal static extern bool ThreadIsAlive(ref bool started, ref bool finished);

		[NativeExtern(NativeTarget.C, "il2x_thread_set_background", Header = "il2x_thread.h")]
		internal static extern void ThreadSetBackground(ref bool background, ref bool started, ref bool finished, bool value);

		// ---- atomic operations: add returns the new value, the exchanges return the previous one ----

		[NativeExtern(NativeTarget.C, "il2x_atomic_add_i32", Header = "il2x_atomic.h")]
		internal static extern int AtomicAdd(ref int location, int value);

		[NativeExtern(NativeTarget.C, "il2x_atomic_add_i64", Header = "il2x_atomic.h")]
		internal static extern long AtomicAdd(ref long location, long value);

		[NativeExtern(NativeTarget.C, "il2x_atomic_exchange_i32", Header = "il2x_atomic.h")]
		internal static extern int AtomicExchange(ref int location, int value);

		[NativeExtern(NativeTarget.C, "il2x_atomic_exchange_i64", Header = "il2x_atomic.h")]
		internal static extern long AtomicExchange(ref long location, long value);

		[NativeExtern(NativeTarget.C, "il2x_atomic_exchange_pointer", Header = "il2x_atomic.h")]
		internal static extern void* AtomicExchangePointer(void** location, void* value);

		[NativeExtern(NativeTarget.C, "il2x_atomic_exchange_pointer", Header = "il2x_atomic.h")]
		internal static extern object? AtomicExchangeObject(ref object? location, object? value);

		[NativeExtern(NativeTarget.C, "il2x_atomic_compare_exchange_i32", Header = "il2x_atomic.h")]
		internal static extern int AtomicCompareExchange(ref int location, int value, int comparand);

		[NativeExtern(NativeTarget.C, "il2x_atomic_compare_exchange_i64", Header = "il2x_atomic.h")]
		internal static extern long AtomicCompareExchange(ref long location, long value, long comparand);

		[NativeExtern(NativeTarget.C, "il2x_atomic_compare_exchange_pointer", Header = "il2x_atomic.h")]
		internal static extern void* AtomicCompareExchangePointer(void** location, void* value, void* comparand);

		[NativeExtern(NativeTarget.C, "il2x_atomic_compare_exchange_pointer", Header = "il2x_atomic.h")]
		internal static extern object? AtomicCompareExchangeObject(ref object? location, object? value, object? comparand);

		// variables of 1 and 2 bytes; one of 2 bytes lies at an even address

		[NativeExtern(NativeTarget.C, "il2x_atomic_exchange_u8", Header = "il2x_atomic.h")]
		internal static extern byte AtomicExchange(ref byte location, byte value);

		[NativeExtern(NativeTarget.C, "il2x_atomic_exchange_u16", Header = "il2x_atomic.h")]
		internal static extern ushort AtomicExchange(ref ushort location, ushort value);

		[NativeExtern(NativeTarget.C, "il2x_atomic_compare_exchange_u8", Header = "il2x_atomic.h")]
		internal static extern byte AtomicCompareExchange(ref byte location, byte value, byte comparand);

		[NativeExtern(NativeTarget.C, "il2x_atomic_compare_exchange_u16", Header = "il2x_atomic.h")]
		internal static extern ushort AtomicCompareExchange(ref ushort location, ushort value, ushort comparand);

		[NativeExtern(NativeTarget.C, "il2x_atomic_memory_barrier", Header = "il2x_atomic.h")]
		internal static extern void AtomicMemoryBarrier();
	}

	/// <summary>Results of il2x_thread_start (the IL2X_THREAD_START constants of il2x_thread.h).</summary>
	internal static class ThreadStartStatus
	{
		internal const int Ok = 0;
		internal const int Again = 1;
		internal const int Failed = 2;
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
