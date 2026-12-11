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

/*
 * ---- 8 byte structs on PNaCl ----
 * PNaCl turns every volatile access into an atomic, which must be naturally aligned, and clang copies an 8 byte
 * struct as one 64 bit access. The compiler writes IL2X_PNACL_ALIGN8 after plain structs that are 8 bytes on
 * le32 with no 8 byte member (two ints, two references), and IL2X_PNACL_ALIGN8_CHECK(name) after them, which
 * stops the build if the compiler's le32 size was wrong. Both are empty everywhere else.
 */
#if defined(__pnacl__)
#define IL2X_PNACL_ALIGN8 __attribute__((aligned(8)))
#define IL2X_PNACL_ALIGN8_CHECK(name) typedef char name##__il2x_pnacl_size_check[sizeof(struct name) == 8 ? 1 : -1];
#else
#define IL2X_PNACL_ALIGN8
#define IL2X_PNACL_ALIGN8_CHECK(name)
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
