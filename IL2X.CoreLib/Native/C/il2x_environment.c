/*
 * IL2X environment support. C89 knows nothing about processors, so this asks the operating system:
 *
 *   Windows        GetProcessAffinityMask, the processors this process may use
 *   POSIX systems  sysconf(_SC_NPROCESSORS_ONLN)
 *   anything else  1. Platforms that can do better add their own block below.
 */
#include "il2x_environment.h"

il2x_bool il2x_thread_emulation(void)
{
#if defined(IL2X_THREAD_EMULATION)
	return 1;
#else
	return 0;
#endif
}

#if defined(_WIN32)

/* Declared here instead of including <windows.h>, see il2x_time.c. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall GetCurrentProcess(void);
__declspec(dllimport) int __stdcall GetProcessAffinityMask(void* process, size_t* processMask, size_t* systemMask);
#endif

il2x_i32 il2x_environment_processor_count(void)
{
	size_t processMask = 0;
	size_t systemMask = 0;
	il2x_i32 count = 0;

	if (GetProcessAffinityMask(GetCurrentProcess(), (void*)&processMask, (void*)&systemMask))
	{
		for (; processMask != 0; processMask &= processMask - 1) ++count;
	}
	return count > 0 ? count : 1;
}

#elif defined(__unix__) || defined(__unix) || defined(__APPLE__)

#include <unistd.h>

il2x_i32 il2x_environment_processor_count(void)
{
#if defined(_SC_NPROCESSORS_ONLN)
	long count = sysconf(_SC_NPROCESSORS_ONLN);
	return count > 0 ? (il2x_i32)count : 1;
#else
	return 1;
#endif
}

#else

il2x_i32 il2x_environment_processor_count(void)
{
	return 1;
}

#endif
