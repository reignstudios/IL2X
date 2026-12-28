/*
 * IL2X platform layer: compiler detection and the fixed size types generated code is written in.
 * Everything here must be valid C89. Add new compilers by extending the detection blocks below.
 */
#ifndef IL2X_PLATFORM_H
#define IL2X_PLATFORM_H

/*
 * In strict ISO C mode (-std=c89) the system headers of POSIX platforms hide everything that is not part of
 * the C standard, including the clock and sleep functions il2x_time.c is built on and the 64 bit file
 * positions il2x_file.c uses. Asking for them only works before the first system header is included, which
 * is why it happens here: this header comes first in every file of the runtime and of the generated code.
 */
#if !defined(_WIN32) && (defined(__unix__) || defined(__unix) || defined(__APPLE__))
#if defined(__STRICT_ANSI__) && !defined(_POSIX_C_SOURCE)
#define _POSIX_C_SOURCE 200112L
#endif

/*
 * The headers of macOS hide what is not POSIX once _POSIX_C_SOURCE is defined, among it what the runtime needs
 * of the system itself: the bounds of a thread's stack (pthread_get_stackaddr_np), sysctlbyname, CRTSCTS.
 * _DARWIN_C_SOURCE brings all of it back.
 */
#if defined(__APPLE__) && !defined(_DARWIN_C_SOURCE)
#define _DARWIN_C_SOURCE 1
#endif

/* file positions are 64 bits wide on 32 bit systems as well */
#if !defined(_FILE_OFFSET_BITS)
#define _FILE_OFFSET_BITS 64
#endif
#endif

/*
 * The C library of Windows declares the standard functions it has replacements of its own for (fopen, ...)
 * as deprecated. The runtime is written against the C standard and uses them.
 */
#if defined(_WIN32) && !defined(_CRT_SECURE_NO_WARNINGS)
#define _CRT_SECURE_NO_WARNINGS 1
#endif

#include <stddef.h>
#include <limits.h>

/*
 * ---- the version of the system the program is built for ----
 * A platform (--platform win-7, linux-standard-6, mac-14) is a version of a system, and the program may
 * use what that version has and nothing newer. The choice is made here, when the program is compiled, and
 * never by asking the system whether it has a newer function when the program runs. The compiler of IL2X
 * defines the version: _WIN32_WINNT and NTDDI_VERSION in the numbers of the Windows headers (0x0502 Windows
 * XP for x64, 0x0600 Vista, 0x0601 Windows 7, 0x0602 Windows 8, 0x0A00 Windows 10; NTDDI_VERSION 0x0A00000B
 * Windows 11), IL2X_LINUX_KERNEL (the major version of the kernel) and IL2X_MACOS_VERSION.
 *
 *   IL2X_WINDOWS_HAS(0x0601)   true in a program for that Windows or a later one
 *   IL2X_WINDOWS_11            true in a program for Windows 11
 *
 * The runtime declares the functions of Windows itself (see il2x_time.c), so the headers of Windows do not
 * hide a newer function from it: every use of a function that is newer than Windows XP is behind one of
 * the two. A program that is compiled without the definitions (by hand, from the generated files) is one
 * for Windows 10.
 */
#if defined(_WIN32)
#if defined(_WIN32_WINNT)
#define IL2X_WINDOWS_VERSION _WIN32_WINNT
#else
#define IL2X_WINDOWS_VERSION 0x0A00
#endif
#define IL2X_WINDOWS_HAS(version) (IL2X_WINDOWS_VERSION >= (version))
#if defined(NTDDI_VERSION) && IL2X_WINDOWS_VERSION >= 0x0A00
#define IL2X_WINDOWS_11 (NTDDI_VERSION >= 0x0A00000B)
#else
#define IL2X_WINDOWS_11 0
#endif
#else
#define IL2X_WINDOWS_HAS(version) 0
#define IL2X_WINDOWS_11 0
#endif

/* ---- compiler detection ---- */
#if defined(__clang__)
#define IL2X_COMPILER_CLANG 1
#elif defined(_MSC_VER)
#define IL2X_COMPILER_MSVC 1
#elif defined(__GNUC__)
#define IL2X_COMPILER_GCC 1
#else
#define IL2X_COMPILER_UNKNOWN 1
#endif

#if defined(__GNUC__) || defined(__clang__)
#define IL2X_GNU_EXTENSIONS 1
#endif

/* ---- compiler specific keywords ---- */
#if defined(IL2X_COMPILER_MSVC)
#define IL2X_INLINE __inline
#define IL2X_NORETURN __declspec(noreturn)
#elif defined(IL2X_GNU_EXTENSIONS)
#define IL2X_INLINE __inline__
#define IL2X_NORETURN __attribute__((noreturn))
#else
#define IL2X_INLINE
#define IL2X_NORETURN
#endif

/*
 * For a method marked [MethodImpl(MethodImplOptions.NoInlining)]: its function stays a function of its
 * own, also where the compiler sees its callers (the program as one C file, a program that is optimized
 * when it is linked). Nothing for a compiler that has no word for it.
 */
#if defined(IL2X_COMPILER_MSVC)
#define IL2X_NOINLINE __declspec(noinline)
#elif defined(IL2X_GNU_EXTENSIONS)
#define IL2X_NOINLINE __attribute__((noinline))
#else
#define IL2X_NOINLINE
#endif

/*
 * ---- calling conventions of native code ----
 * Only 32 bit x86 Windows has more than one; everywhere else these are empty and all calls look the same.
 * IL2X_CALL_UNMANAGED is the convention of the platform's own interfaces (what P/Invoke uses by default).
 */
#if defined(_WIN32) && (defined(_M_IX86) || defined(__i386__))
#define IL2X_CDECL __cdecl
#define IL2X_STDCALL __stdcall
#define IL2X_THISCALL __thiscall
#define IL2X_FASTCALL __fastcall
#define IL2X_CALL_UNMANAGED __stdcall
#else
#define IL2X_CDECL
#define IL2X_STDCALL
#define IL2X_THISCALL
#define IL2X_FASTCALL
#define IL2X_CALL_UNMANAGED
#endif

/*
 * ---- threads ----
 * The compiler defines IL2X_THREADS for programs that start threads; all other programs get a runtime without
 * any locking. Variables every thread needs a copy of are not part of C89, so each compiler has its own keyword.
 */
#if !defined(IL2X_THREADS)
#define IL2X_THREAD_LOCAL
#elif defined(IL2X_COMPILER_MSVC)
#define IL2X_THREAD_LOCAL __declspec(thread)
#elif defined(IL2X_GNU_EXTENSIONS)
#define IL2X_THREAD_LOCAL __thread
#else
#error "IL2X: no thread local storage known for this compiler, so programs that start threads are not supported"
#endif

/* ---- 8, 16 and 32 bit integers ---- */
typedef signed char il2x_i8;
typedef unsigned char il2x_u8;

#if USHRT_MAX == 0xFFFF
typedef short il2x_i16;
typedef unsigned short il2x_u16;
#else
#error "IL2X: no 16 bit integer type known for this compiler"
#endif

#if UINT_MAX == 0xFFFFFFFF
typedef int il2x_i32;
typedef unsigned int il2x_u32;
#elif ULONG_MAX == 0xFFFFFFFF
typedef long il2x_i32;
typedef unsigned long il2x_u32;
#else
#error "IL2X: no 32 bit integer type known for this compiler"
#endif

/* ---- 64 bit integers (not part of C89, so every compiler needs its own spelling) ---- */
#if defined(IL2X_COMPILER_MSVC) || defined(__BORLANDC__) || defined(__WATCOMC__)
typedef __int64 il2x_i64;
typedef unsigned __int64 il2x_u64;
#define IL2X_I64_C(value) value##i64
#define IL2X_U64_C(value) value##ui64
#elif ULONG_MAX > 0xFFFFFFFF
typedef long il2x_i64;
typedef unsigned long il2x_u64;
#define IL2X_I64_C(value) value##L
#define IL2X_U64_C(value) value##UL
#elif defined(IL2X_GNU_EXTENSIONS)
__extension__ typedef long long il2x_i64;
__extension__ typedef unsigned long long il2x_u64;
#define IL2X_I64_C(value) (__extension__ value##LL)
#define IL2X_U64_C(value) (__extension__ value##ULL)
#else
typedef long long il2x_i64;
typedef unsigned long long il2x_u64;
#define IL2X_I64_C(value) value##LL
#define IL2X_U64_C(value) value##ULL
#endif

/*
 * Generated code relies on two's complement integers and on '>>' keeping the sign of negative values.
 * C89 leaves both to the implementation; every supported compiler behaves this way.
 */
#if (-2 >> 1) != -1 || (-1 & 3) != 3
#error "IL2X: this compiler does not use two's complement integers with arithmetic right shifts"
#endif

/* ---- pointer sized integers ---- */
typedef ptrdiff_t il2x_native_int;
typedef size_t il2x_native_uint;

/* ---- remaining managed primitives ---- */
typedef il2x_u8 il2x_bool;
typedef il2x_u16 il2x_char;
typedef float il2x_f32;
typedef double il2x_f64;

#endif
