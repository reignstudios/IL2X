/*
 * IL2X process support. C89 knows nothing about processes, so this asks the operating system:
 *
 *   Windows                        GetCurrentProcessId
 *   POSIX systems                  getpid
 *   Emscripten, Native Client      42: a page or a sandbox has no processes
 *   anything else                  42 as well. Platforms that can do better add their own block below.
 */
#include "il2x_process.h"

#if defined(__EMSCRIPTEN__) || defined(__wasm__) || defined(__native_client__)

il2x_i32 il2x_process_id(void)
{
	return 42;
}

#elif defined(_WIN32)

/* Declared here instead of including <windows.h>, see il2x_time.c. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) unsigned long __stdcall GetCurrentProcessId(void);
#endif

il2x_i32 il2x_process_id(void)
{
	return (il2x_i32)GetCurrentProcessId();
}

#elif defined(__unix__) || defined(__unix) || defined(__APPLE__)

#include <unistd.h>

il2x_i32 il2x_process_id(void)
{
	return (il2x_i32)getpid();
}

#else

il2x_i32 il2x_process_id(void)
{
	return 42;
}

#endif
