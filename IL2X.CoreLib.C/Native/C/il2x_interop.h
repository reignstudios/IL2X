/*
 * IL2X native interop support: finding the functions of shared libraries at run time (P/Invoke,
 * System.Runtime.InteropServices.NativeLibrary) and the error code of the last call into the system.
 * Only linked into programs that use it.
 *
 * Calling the functions, converting arguments and the entry points native code calls back into are generated
 * by the compiler; this file is the part that has to ask the operating system:
 *
 *   Windows                 LoadLibraryW, GetProcAddress, GetLastError
 *   systems with <dlfcn.h>  dlopen, dlsym, errno
 *   anything else           no shared libraries: nothing can be loaded, and a program that calls a native
 *                           function the linker did not bind gets System.DllNotFoundException. The hosted
 *                           targets (Emscripten, Native Client) are built this way. Define
 *                           IL2X_NO_DYNAMIC_LIBRARIES to select this on a platform where one of the other
 *                           two would be chosen.
 */
#ifndef IL2X_INTEROP_H
#define IL2X_INTEROP_H

#include "il2x_platform.h"

/*
 * Loads a shared library, or finds it when it is loaded already. The name is given twice, as zero terminated
 * UTF-16 and as zero terminated UTF-8 text; each platform uses the one its interface takes. The name is passed
 * to the system as it is: trying file name prefixes and extensions is done by the caller.
 * Returns 0 when the library cannot be loaded.
 */
void* il2x_interop_library_open(const il2x_char* name, const char* utf8Name);

/* The handle that finds the functions the program itself exports, or 0 when the platform has none. */
void* il2x_interop_library_self(void);

/* Releases a handle of il2x_interop_library_open. */
void il2x_interop_library_close(void* library);

/*
 * The address of an exported function or variable as an integer, or 0 when the library does not export
 * the name (zero terminated ASCII text).
 */
il2x_native_int il2x_interop_library_symbol(void* library, const char* name);

/* The error code of the last system call of this thread: GetLastError() on Windows, errno everywhere else. */
il2x_i32 il2x_interop_get_last_error(void);
void il2x_interop_set_last_error(il2x_i32 error);

#endif
