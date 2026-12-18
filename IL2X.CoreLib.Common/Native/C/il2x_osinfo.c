/*
 * IL2X operating system information. See il2x_osinfo.h.
 *
 * The operating system and the processor are told from the macros the C compiler predefines; add new
 * targets by extending the two detection blocks below. The path of the executable is the one thing C cannot
 * provide at all:
 *
 *   Windows        GetModuleFileNameW
 *   Linux, Android the link /proc/self/exe
 *   macOS, iOS     _NSGetExecutablePath
 *   FreeBSD        the link /proc/curproc/file, which only exists when procfs is mounted
 *   anything else  unknown. Platforms that can do better add their own block below.
 *
 * Define IL2X_NO_STDIO to build without <stdio.h> (nothing is written to the standard error stream then).
 */
#include "il2x_osinfo.h"

#include <stdlib.h>

#ifndef IL2X_NO_STDIO
#include <stdio.h>
#endif

/* Exit code of a program that is ended by il2x_osinfo_fail_fast. */
#ifndef IL2X_FAIL_FAST_EXIT_CODE
#define IL2X_FAIL_FAST_EXIT_CODE 255
#endif

/* ---- operating system ---- */

#if defined(_WIN32)
#define IL2X_OSINFO_PLATFORM IL2X_OSINFO_PLATFORM_WINDOWS
#define IL2X_OSINFO_DESCRIPTION "Microsoft Windows"
#elif defined(__ANDROID__)
#define IL2X_OSINFO_PLATFORM IL2X_OSINFO_PLATFORM_ANDROID
#define IL2X_OSINFO_DESCRIPTION "Android"
#define IL2X_OSINFO_PROC_LINK "/proc/self/exe"
#elif defined(__EMSCRIPTEN__)
#define IL2X_OSINFO_PLATFORM IL2X_OSINFO_PLATFORM_BROWSER
#define IL2X_OSINFO_DESCRIPTION "Browser"
#elif defined(__native_client__)
/* sel_ldr / Pepper: newlib looks like Unix but is not Linux; report Linux so IsOSPlatform finds one known host. */
#define IL2X_OSINFO_PLATFORM IL2X_OSINFO_PLATFORM_LINUX
#define IL2X_OSINFO_DESCRIPTION "Native Client"
#elif defined(__linux__) || defined(__linux) || defined(linux)
#define IL2X_OSINFO_PLATFORM IL2X_OSINFO_PLATFORM_LINUX
#define IL2X_OSINFO_DESCRIPTION "Linux"
#define IL2X_OSINFO_PROC_LINK "/proc/self/exe"
#elif defined(__APPLE__)
#include <TargetConditionals.h>
#if defined(TARGET_OS_IPHONE) && TARGET_OS_IPHONE
#define IL2X_OSINFO_PLATFORM IL2X_OSINFO_PLATFORM_IOS
#define IL2X_OSINFO_DESCRIPTION "iOS"
#else
#define IL2X_OSINFO_PLATFORM IL2X_OSINFO_PLATFORM_OSX
#define IL2X_OSINFO_DESCRIPTION "macOS"
#endif
#define IL2X_OSINFO_DYLD 1
#elif defined(__FreeBSD__)
#define IL2X_OSINFO_PLATFORM IL2X_OSINFO_PLATFORM_FREEBSD
#define IL2X_OSINFO_DESCRIPTION "FreeBSD"
#define IL2X_OSINFO_PROC_LINK "/proc/curproc/file"
#elif defined(__unix__) || defined(__unix)
#define IL2X_OSINFO_PLATFORM IL2X_OSINFO_PLATFORM_UNIX
#define IL2X_OSINFO_DESCRIPTION "Unix"
#else
#define IL2X_OSINFO_PLATFORM IL2X_OSINFO_PLATFORM_UNKNOWN
#define IL2X_OSINFO_DESCRIPTION "Unknown"
#endif

/* ---- processor ---- */

#if defined(_M_X64) || defined(_M_AMD64) || defined(__x86_64__) || defined(__amd64__)
#define IL2X_OSINFO_ARCHITECTURE IL2X_OSINFO_ARCHITECTURE_X64
#elif defined(_M_IX86) || defined(__i386__) || defined(__i386) || defined(_X86_)
#define IL2X_OSINFO_ARCHITECTURE IL2X_OSINFO_ARCHITECTURE_X86
#elif defined(_M_ARM64) || defined(__aarch64__)
#define IL2X_OSINFO_ARCHITECTURE IL2X_OSINFO_ARCHITECTURE_ARM64
#elif defined(__ARM_ARCH) && __ARM_ARCH == 6
#define IL2X_OSINFO_ARCHITECTURE IL2X_OSINFO_ARCHITECTURE_ARMV6
#elif defined(_M_ARM) || defined(__arm__)
#define IL2X_OSINFO_ARCHITECTURE IL2X_OSINFO_ARCHITECTURE_ARM
#elif defined(__EMSCRIPTEN__) || defined(__wasm__)
#define IL2X_OSINFO_ARCHITECTURE IL2X_OSINFO_ARCHITECTURE_WASM
#elif defined(__s390x__)
#define IL2X_OSINFO_ARCHITECTURE IL2X_OSINFO_ARCHITECTURE_S390X
#elif defined(__loongarch64)
#define IL2X_OSINFO_ARCHITECTURE IL2X_OSINFO_ARCHITECTURE_LOONGARCH64
#elif (defined(__powerpc64__) || defined(__ppc64__)) && defined(__LITTLE_ENDIAN__)
#define IL2X_OSINFO_ARCHITECTURE IL2X_OSINFO_ARCHITECTURE_PPC64LE
#elif defined(__riscv) && defined(__riscv_xlen) && __riscv_xlen == 64
#define IL2X_OSINFO_ARCHITECTURE IL2X_OSINFO_ARCHITECTURE_RISCV64
#else
#define IL2X_OSINFO_ARCHITECTURE IL2X_OSINFO_ARCHITECTURE_UNKNOWN
#endif

il2x_i32 il2x_osinfo_platform(void)
{
	return IL2X_OSINFO_PLATFORM;
}

il2x_i32 il2x_osinfo_architecture(void)
{
	return IL2X_OSINFO_ARCHITECTURE;
}

const char* il2x_osinfo_description(void)
{
	return IL2X_OSINFO_DESCRIPTION;
}

/* ---- path of the executable ---- */

#if defined(_WIN32)

/* Declared here instead of including <windows.h>, see il2x_time.c. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) unsigned long __stdcall GetModuleFileNameW(void* module, wchar_t* fileName, unsigned long size);
#endif

il2x_i32 il2x_osinfo_executable_path(il2x_char* buffer, il2x_i32 capacity)
{
	unsigned long length;
	if (capacity <= 0) return 0;

	/* a path that does not fit is cut and fills the buffer; wchar_t is a UTF-16 code unit on Windows */
	length = GetModuleFileNameW(0, (wchar_t*)buffer, (unsigned long)capacity);
	return length < (unsigned long)capacity ? (il2x_i32)length : 0;
}

#elif defined(IL2X_OSINFO_PROC_LINK) || defined(IL2X_OSINFO_DYLD)

#if defined(IL2X_OSINFO_DYLD)
/* declared here instead of including <mach-o/dyld.h>, which is not written for strict ISO C */
extern int _NSGetExecutablePath(char* buffer, unsigned int* size);
#else
#include <unistd.h>
#endif

#define IL2X_OSINFO_PATH_BYTES 4096

/* Decodes UTF-8 to UTF-16; invalid bytes become U+FFFD. Returns the length, or 0 when it is more than capacity. */
static il2x_i32 il2x_osinfo_decode_utf8(const unsigned char* bytes, size_t byteCount, il2x_char* buffer, il2x_i32 capacity)
{
	size_t index = 0;
	il2x_i32 length = 0;

	while (index < byteCount)
	{
		unsigned long codePoint = bytes[index++];
		int continuationCount = 0;
		int i;

		if (codePoint >= 0xF0UL && codePoint < 0xF8UL) { continuationCount = 3; codePoint &= 0x07UL; }
		else if (codePoint >= 0xE0UL) { continuationCount = codePoint < 0xF0UL ? 2 : -1; codePoint &= 0x0FUL; }
		else if (codePoint >= 0xC0UL) { continuationCount = 1; codePoint &= 0x1FUL; }
		else if (codePoint >= 0x80UL) continuationCount = -1;

		for (i = 0; i < continuationCount; ++i)
		{
			if (index == byteCount || (bytes[index] & 0xC0) != 0x80)
			{
				continuationCount = -1;
				break;
			}
			codePoint = (codePoint << 6) | (unsigned long)(bytes[index++] & 0x3F);
		}
		if (continuationCount < 0 || codePoint > 0x10FFFFUL || (codePoint >= 0xD800UL && codePoint <= 0xDFFFUL)) codePoint = 0xFFFDUL;

		if (length > capacity - 2) return 0;
		if (codePoint >= 0x10000UL)
		{
			codePoint -= 0x10000UL;
			buffer[length++] = (il2x_char)(0xD800UL + (codePoint >> 10));
			buffer[length++] = (il2x_char)(0xDC00UL + (codePoint & 0x3FFUL));
		}
		else
		{
			buffer[length++] = (il2x_char)codePoint;
		}
	}
	return length;
}

il2x_i32 il2x_osinfo_executable_path(il2x_char* buffer, il2x_i32 capacity)
{
	char path[IL2X_OSINFO_PATH_BYTES];
	size_t length = 0;

#if defined(IL2X_OSINFO_DYLD)
	unsigned int size = IL2X_OSINFO_PATH_BYTES;
	if (_NSGetExecutablePath(path, &size) != 0) return 0;
	while (path[length] != 0) ++length;
#else
	/* readlink does not terminate the text and cuts what does not fit */
	long read = (long)readlink(IL2X_OSINFO_PROC_LINK, path, IL2X_OSINFO_PATH_BYTES);
	if (read <= 0 || read >= IL2X_OSINFO_PATH_BYTES) return 0;
	length = (size_t)read;
#endif

	return il2x_osinfo_decode_utf8((const unsigned char*)path, length, buffer, capacity);
}

#elif defined(__EMSCRIPTEN__) || defined(__native_client__)

#include <unistd.h>

/*
 * Emscripten and NaCl sel_ldr have no /proc/self/exe. AppContext.BaseDirectory needs a directory that ends
 * with a separator (like .NET); the working directory plus a dummy file name gives that under Node
 * (NODERAWFS), MEMFS, and NaCl's relative FS.
 */
il2x_i32 il2x_osinfo_executable_path(il2x_char* buffer, il2x_i32 capacity)
{
	char path[4096];
	size_t length = 0;
	size_t i;
	il2x_i32 result;

	/*
	 * Prefer a stable path with more than one character before the trailing separator: AppContext and tests
	 * treat a lone "/" as too short. getcwd under MEMFS is often just "/".
	 */
	if (getcwd(path, sizeof(path) - 16) == 0 || (path[0] == '/' && path[1] == 0))
	{
		path[0] = '/';
		path[1] = 'i';
		path[2] = 'l';
		path[3] = '2';
		path[4] = 'x';
		path[5] = 0;
	}
#if defined(__native_client__)
	/* Windows sel_ldr getcwd uses '\\'; keep "D:/..." for the host FS. */
	{
		size_t n;
		for (n = 0; path[n] != 0; ++n)
		{
			if (path[n] == '\\') path[n] = '/';
		}
	}
#endif
	while (path[length] != 0) ++length;
	if (length == 0 || path[length - 1] != '/')
	{
		path[length++] = '/';
		path[length] = 0;
	}
	/* dummy file name so AppContext keeps the trailing separator */
	path[length++] = 'a';
	path[length++] = 'p';
	path[length++] = 'p';
	path[length] = 0;

	result = 0;
	for (i = 0; i < length; ++i)
	{
		if (result >= capacity) return 0;
		buffer[result++] = (il2x_char)(unsigned char)path[i];
	}
	return result;
}

#else

il2x_i32 il2x_osinfo_executable_path(il2x_char* buffer, il2x_i32 capacity)
{
	(void)buffer;
	(void)capacity;
	return 0;
}

#endif

/* ---- version of the operating system ---- */

#if defined(_WIN32)

#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
typedef il2x_native_int (__stdcall *il2x_osinfo_procedure)(void);
__declspec(dllimport) void* __stdcall GetModuleHandleW(const wchar_t* name);
__declspec(dllimport) il2x_osinfo_procedure __stdcall GetProcAddress(void* module, const char* name);
#endif

typedef long (__stdcall *il2x_osinfo_rtl_get_version)(void* info);

void il2x_osinfo_version(il2x_i32* parts)
{
	/*
	 * RtlGetVersion of ntdll.dll tells the real version; GetVersionEx of kernel32.dll says Windows 8 to
	 * programs without a manifest. RTL_OSVERSIONINFOW is 276 bytes: its size, the major and minor version,
	 * the build number, the platform, and 128 characters of text.
	 */
	static const wchar_t library[] = { 'n', 't', 'd', 'l', 'l', '.', 'd', 'l', 'l', 0 };
	unsigned long info[69];
	void* module = GetModuleHandleW(library);
	il2x_osinfo_rtl_get_version getVersion = module != 0 ? (il2x_osinfo_rtl_get_version)GetProcAddress(module, "RtlGetVersion") : 0;
	int i;

	parts[0] = parts[1] = parts[2] = parts[3] = 0;
	if (getVersion == 0) return;

	for (i = 0; i < 69; ++i) info[i] = 0;
	info[0] = (unsigned long)sizeof(info);
	if (getVersion(info) != 0) return;

	parts[0] = (il2x_i32)info[1];
	parts[1] = (il2x_i32)info[2];
	parts[2] = (il2x_i32)info[3];
}

#elif (defined(__unix__) || defined(__unix) || defined(__APPLE__)) && !defined(__native_client__)

#include <sys/utsname.h>

void il2x_osinfo_version(il2x_i32* parts)
{
	/* the release of the kernel, for example "6.8.0-45-generic": the numbers at its start */
	struct utsname name;
	const char* text;
	int count = 0;

	parts[0] = parts[1] = parts[2] = parts[3] = 0;
	if (uname(&name) != 0) return;

	text = name.release;
	while (count < 4 && *text >= '0' && *text <= '9')
	{
		long value = 0;
		while (*text >= '0' && *text <= '9')
		{
			if (value < 100000000L) value = value * 10 + (*text - '0');
			++text;
		}
		parts[count++] = (il2x_i32)value;
		if (*text != '.' && *text != '-') break;
		++text;
	}
}

#else

void il2x_osinfo_version(il2x_i32* parts)
{
	parts[0] = parts[1] = parts[2] = parts[3] = 0;
}

#endif
/* ---- diagnostic output ---- */

#ifndef IL2X_NO_STDIO

#define IL2X_OSINFO_ERROR_BYTES 256

/* Writes UTF-16 text to the standard error stream as UTF-8; surrogates that are not part of a pair become U+FFFD. */
static void il2x_osinfo_write_utf8(const il2x_char* chars, il2x_i32 length)
{
	unsigned char bytes[IL2X_OSINFO_ERROR_BYTES];
	size_t size = 0;
	il2x_i32 i = 0;

	while (i < length)
	{
		unsigned long codePoint = chars[i++];

		if (codePoint >= 0xD800UL && codePoint <= 0xDBFFUL && i < length && chars[i] >= 0xDC00 && chars[i] <= 0xDFFF)
		{
			codePoint = 0x10000UL + ((codePoint - 0xD800UL) << 10) + ((unsigned long)chars[i++] - 0xDC00UL);
		}
		else if (codePoint >= 0xD800UL && codePoint <= 0xDFFFUL)
		{
			codePoint = 0xFFFDUL;
		}

#if defined(_WIN32)
		/* the stream is a text one, which writes "\r\n" for '\n': the '\r' of a "\r\n" is left to it */
		if (codePoint == '\r' && i < length && chars[i] == '\n') continue;
#endif

		/* room for the longest encoding */
		if (size > IL2X_OSINFO_ERROR_BYTES - 4)
		{
			fwrite(bytes, 1, size, stderr);
			size = 0;
		}

		if (codePoint < 0x80UL)
		{
			bytes[size++] = (unsigned char)codePoint;
		}
		else if (codePoint < 0x800UL)
		{
			bytes[size++] = (unsigned char)(0xC0UL | (codePoint >> 6));
			bytes[size++] = (unsigned char)(0x80UL | (codePoint & 0x3FUL));
		}
		else if (codePoint < 0x10000UL)
		{
			bytes[size++] = (unsigned char)(0xE0UL | (codePoint >> 12));
			bytes[size++] = (unsigned char)(0x80UL | ((codePoint >> 6) & 0x3FUL));
			bytes[size++] = (unsigned char)(0x80UL | (codePoint & 0x3FUL));
		}
		else
		{
			bytes[size++] = (unsigned char)(0xF0UL | (codePoint >> 18));
			bytes[size++] = (unsigned char)(0x80UL | ((codePoint >> 12) & 0x3FUL));
			bytes[size++] = (unsigned char)(0x80UL | ((codePoint >> 6) & 0x3FUL));
			bytes[size++] = (unsigned char)(0x80UL | (codePoint & 0x3FUL));
		}
	}
	if (size != 0) fwrite(bytes, 1, size, stderr);
}

#endif

void il2x_osinfo_write_error(const il2x_char* chars, il2x_i32 length)
{
#ifndef IL2X_NO_STDIO
	fflush(stdout);
	il2x_osinfo_write_utf8(chars, length);
	fflush(stderr);
#else
	(void)chars;
	(void)length;
#endif
}

void il2x_osinfo_fail_fast(const il2x_char* message, il2x_i32 length)
{
#ifndef IL2X_NO_STDIO
	fflush(stdout);
	il2x_osinfo_write_utf8(message, length);
	fputc('\n', stderr);
	fflush(stderr);
#else
	(void)message;
	(void)length;
#endif
	exit(IL2X_FAIL_FAST_EXIT_CODE);
}
