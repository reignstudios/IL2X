using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Functions of the hand written native runtime behind the memory and interop types of the core library
	/// (il2x_memory.c) and behind what a program can find out about its system (il2x_osinfo.c).
	/// The counterpart of <see cref="RuntimeNative"/> for those two files.
	/// </summary>
	internal static unsafe class InteropNative
	{
		// ---- the C heap: the functions that allocate return null when there is not enough memory ----

		[NativeExtern(NativeTarget.C, "il2x_memory_alloc", Header = "il2x_memory.h")]
		internal static extern void* Alloc(nuint byteCount);

		[NativeExtern(NativeTarget.C, "il2x_memory_alloc_zeroed", Header = "il2x_memory.h")]
		internal static extern void* AllocZeroed(nuint elementCount, nuint elementSize);

		/// <summary>The block stays as it is when the function fails.</summary>
		[NativeExtern(NativeTarget.C, "il2x_memory_realloc", Header = "il2x_memory.h")]
		internal static extern void* Realloc(void* block, nuint byteCount);

		[NativeExtern(NativeTarget.C, "il2x_memory_free", Header = "il2x_memory.h")]
		internal static extern void Free(void* block);

		/// <summary>The alignment must be a power of two.</summary>
		[NativeExtern(NativeTarget.C, "il2x_memory_aligned_alloc", Header = "il2x_memory.h")]
		internal static extern void* AlignedAlloc(nuint byteCount, nuint alignment);

		[NativeExtern(NativeTarget.C, "il2x_memory_aligned_realloc", Header = "il2x_memory.h")]
		internal static extern void* AlignedRealloc(void* block, nuint byteCount, nuint alignment);

		[NativeExtern(NativeTarget.C, "il2x_memory_aligned_free", Header = "il2x_memory.h")]
		internal static extern void AlignedFree(void* block);

		[NativeExtern(NativeTarget.C, "memset", Header = "<string.h>")]
		internal static extern void* MemorySet(void* destination, int value, nuint byteCount);

		// ---- arrays and objects ----

		/// <summary>Address of the first element, also of an array without elements.</summary>
		[NativeExtern(NativeTarget.C, "il2x_memory_array_data", Header = "il2x_memory.h")]
		internal static extern void* ArrayData(Array array);

		/// <summary>Size of an element when the elements are values without references, otherwise 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_memory_array_value_size", Header = "il2x_memory.h")]
		internal static extern int ArrayValueSize(Array array);

		/// <summary>The first element of an array, otherwise the memory behind the object header.</summary>
		[NativeExtern(NativeTarget.C, "il2x_memory_object_data", Header = "il2x_memory.h")]
		internal static extern void* ObjectData(object obj);

		/// <summary>Whether two objects are of exactly the same type: what GetType() == GetType() is in .NET.</summary>
		[NativeExtern(NativeTarget.C, "il2x_memory_same_type", Header = "il2x_memory.h")]
		internal static extern bool SameType(object a, object b);

		// ---- the system ----

		/// <summary>One of the <see cref="OSInfoPlatform"/> constants.</summary>
		[NativeExtern(NativeTarget.C, "il2x_osinfo_platform", Header = "il2x_osinfo.h")]
		internal static extern int OSPlatform();

		/// <summary>A value of System.Runtime.InteropServices.Architecture, or -1 when the processor is not known.</summary>
		[NativeExtern(NativeTarget.C, "il2x_osinfo_architecture", Header = "il2x_osinfo.h")]
		internal static extern int OSArchitecture();

		/// <summary>Name of the operating system as zero terminated ASCII text.</summary>
		[NativeExtern(NativeTarget.C, "il2x_osinfo_description", Header = "il2x_osinfo.h")]
		internal static extern byte* OSDescription();

		/// <summary>The length of the path, 0 when it is unknown or does not fit.</summary>
		[NativeExtern(NativeTarget.C, "il2x_osinfo_executable_path", Header = "il2x_osinfo.h")]
		internal static extern int ExecutablePath(char* buffer, int capacity);

		/// <summary>The version of the operating system in four numbers; all 0 when it is not known.</summary>
		[NativeExtern(NativeTarget.C, "il2x_osinfo_version", Header = "il2x_osinfo.h")]
		internal static extern void OSVersion(int* parts);

		/// <summary>Writes text to the standard error stream.</summary>
		[NativeExtern(NativeTarget.C, "il2x_osinfo_write_error", Header = "il2x_osinfo.h")]
		internal static extern void WriteError(char* chars, int length);

		/// <summary>Writes the message to the standard error stream and ends the program; does not return.</summary>
		[NativeExtern(NativeTarget.C, "il2x_osinfo_fail_fast", Header = "il2x_osinfo.h")]
		internal static extern void FailFast(char* message, int length);
	}

	/// <summary>Results of il2x_osinfo_platform (the IL2X_OSINFO_PLATFORM constants of il2x_osinfo.h).</summary>
	internal static class OSInfoPlatform
	{
		internal const int Unknown = 0;
		internal const int Windows = 1;
		internal const int Linux = 2;
		internal const int OSX = 3;
		internal const int FreeBSD = 4;
		internal const int Unix = 5;
		internal const int Browser = 6;
		internal const int Android = 7;
		internal const int IOS = 8;
	}
}
