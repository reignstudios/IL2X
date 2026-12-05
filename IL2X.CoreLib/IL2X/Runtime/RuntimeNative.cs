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

		[NativeExtern(NativeTarget.C, "il2x_time_ticks", Header = "il2x_time.h")]
		internal static extern long TimeTicks();

		[NativeExtern(NativeTarget.C, "il2x_time_ticks_per_second", Header = "il2x_time.h")]
		internal static extern long TimeTicksPerSecond();

		[NativeExtern(NativeTarget.C, "il2x_time_sleep", Header = "il2x_time.h")]
		internal static extern void TimeSleep(int milliseconds);
	}
}
