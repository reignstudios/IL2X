/*
 * IL2X operating system information (System.Runtime.InteropServices.RuntimeInformation, System.AppContext,
 * System.IO.Path) and the diagnostic output of a program (System.Diagnostics.Debug and Trace).
 * Only linked into programs that use it.
 *
 * What the program runs on is decided when the C code is compiled, from the macros the C compiler predefines
 * for its target; nothing is asked from the system at run time except the path of the executable and the
 * version of the system.
 */
#ifndef IL2X_OSINFO_H
#define IL2X_OSINFO_H

#include "il2x_platform.h"

/* Operating systems, see il2x_osinfo_platform. */
#define IL2X_OSINFO_PLATFORM_UNKNOWN 0
#define IL2X_OSINFO_PLATFORM_WINDOWS 1
#define IL2X_OSINFO_PLATFORM_LINUX   2
#define IL2X_OSINFO_PLATFORM_OSX     3
#define IL2X_OSINFO_PLATFORM_FREEBSD 4
#define IL2X_OSINFO_PLATFORM_UNIX    5 /* a system with the interfaces of Unix that is none of the above */
#define IL2X_OSINFO_PLATFORM_BROWSER 6 /* WebAssembly in a browser (Emscripten) */
#define IL2X_OSINFO_PLATFORM_ANDROID 7
#define IL2X_OSINFO_PLATFORM_IOS     8

/* Processor architectures: the values of System.Runtime.InteropServices.Architecture. */
#define IL2X_OSINFO_ARCHITECTURE_UNKNOWN     (-1)
#define IL2X_OSINFO_ARCHITECTURE_X86         0
#define IL2X_OSINFO_ARCHITECTURE_X64         1
#define IL2X_OSINFO_ARCHITECTURE_ARM         2
#define IL2X_OSINFO_ARCHITECTURE_ARM64       3
#define IL2X_OSINFO_ARCHITECTURE_WASM        4
#define IL2X_OSINFO_ARCHITECTURE_S390X       5
#define IL2X_OSINFO_ARCHITECTURE_LOONGARCH64 6
#define IL2X_OSINFO_ARCHITECTURE_ARMV6       7
#define IL2X_OSINFO_ARCHITECTURE_PPC64LE     8
#define IL2X_OSINFO_ARCHITECTURE_RISCV64     9

/* The operating system the program was compiled for: one of the IL2X_OSINFO_PLATFORM constants. */
il2x_i32 il2x_osinfo_platform(void);

/* The processor architecture the program was compiled for: one of the IL2X_OSINFO_ARCHITECTURE constants. */
il2x_i32 il2x_osinfo_architecture(void);

/* Name of the operating system as zero terminated ASCII text, for people to read. */
const char* il2x_osinfo_description(void);

/*
 * Stores the full path of the running executable as UTF-16 text that is not zero terminated and returns its
 * length. Returns 0 when the platform cannot tell or the path is longer than capacity.
 */
il2x_i32 il2x_osinfo_executable_path(il2x_char* buffer, il2x_i32 capacity);

/*
 * Stores the version of the operating system the program runs on in four numbers: major, minor, build and
 * revision. On Windows it is the version of Windows, elsewhere the release of the kernel. All four are 0
 * when the platform cannot tell.
 */
void il2x_osinfo_version(il2x_i32* parts);

/*
 * Writes UTF-16 text to the standard error stream, encoded as UTF-8. Pending output of the standard output
 * stream is written first, so both appear in the order the program produced them.
 * Does nothing in a runtime that is built without <stdio.h> (IL2X_NO_STDIO).
 */
void il2x_osinfo_write_error(const il2x_char* chars, il2x_i32 length);

/*
 * Ends the program at once because it cannot continue (a failed System.Diagnostics.Debug.Assert): writes the
 * message and a line feed to the standard error stream and exits with IL2X_FAIL_FAST_EXIT_CODE, which is 255
 * like the exit code of an unhandled exception unless it is defined otherwise. No managed code runs any
 * more: no finally blocks and no exception handlers.
 */
IL2X_NORETURN void il2x_osinfo_fail_fast(const il2x_char* message, il2x_i32 length);

#endif
