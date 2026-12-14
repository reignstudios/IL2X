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

/* ---- environment variables ---- */

#include <stdlib.h>

#if defined(_WIN32)

#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) unsigned long __stdcall GetEnvironmentVariableW(const wchar_t* name, wchar_t* buffer, unsigned long size);
__declspec(dllimport) unsigned long __stdcall GetLastError(void);
__declspec(dllimport) void __stdcall SetLastError(unsigned long error);
#endif

il2x_i32 il2x_environment_get_variable(const il2x_char* name, il2x_i32 nameLength, il2x_char* buffer, il2x_i32 capacity)
{
	/* wchar_t is a UTF-16 code unit on Windows */
	wchar_t* nativeName = (wchar_t*)malloc(((size_t)nameLength + 1) * sizeof(wchar_t));
	wchar_t* value;
	unsigned long size = 256;
	unsigned long length;
	il2x_i32 i;

	if (nativeName == 0) return -1;
	for (i = 0; i < nameLength; ++i) nativeName[i] = (wchar_t)name[i];
	nativeName[nameLength] = 0;

	for (;;)
	{
		value = (wchar_t*)malloc((size_t)size * sizeof(wchar_t));
		if (value == 0)
		{
			free(nativeName);
			return -1;
		}

		SetLastError(0);
		length = GetEnvironmentVariableW(nativeName, value, size);
		if (length < size) break;

		/* too long for the buffer: the result is the size it needs */
		free(value);
		size = length + 1;
	}

	free(nativeName);
	if (length == 0 && GetLastError() != 0)
	{
		free(value);
		return -1;
	}

	if ((il2x_i32)length <= capacity)
	{
		for (i = 0; i < (il2x_i32)length; ++i) buffer[i] = (il2x_char)value[i];
	}
	free(value);
	return (il2x_i32)length;
}

#else

/* The C library has the variables as bytes; they are taken as UTF-8, invalid bytes become U+FFFD. */
il2x_i32 il2x_environment_get_variable(const il2x_char* name, il2x_i32 nameLength, il2x_char* buffer, il2x_i32 capacity)
{
	char* nativeName = (char*)malloc((size_t)nameLength * 3 + 1);
	const unsigned char* value;
	size_t used = 0;
	il2x_i32 length = 0;
	il2x_i32 i = 0;

	if (nativeName == 0) return -1;
	while (i < nameLength)
	{
		unsigned long codePoint = name[i++];
		if (codePoint >= 0xD800UL && codePoint <= 0xDBFFUL && i < nameLength && name[i] >= 0xDC00 && name[i] <= 0xDFFF)
		{
			codePoint = 0x10000UL + ((codePoint - 0xD800UL) << 10) + ((unsigned long)name[i++] - 0xDC00UL);
		}

		if (codePoint < 0x80UL)
		{
			nativeName[used++] = (char)codePoint;
		}
		else if (codePoint < 0x800UL)
		{
			nativeName[used++] = (char)(0xC0UL | (codePoint >> 6));
			nativeName[used++] = (char)(0x80UL | (codePoint & 0x3FUL));
		}
		else if (codePoint < 0x10000UL)
		{
			nativeName[used++] = (char)(0xE0UL | (codePoint >> 12));
			nativeName[used++] = (char)(0x80UL | ((codePoint >> 6) & 0x3FUL));
			nativeName[used++] = (char)(0x80UL | (codePoint & 0x3FUL));
		}
		else
		{
			nativeName[used++] = (char)(0xF0UL | (codePoint >> 18));
			nativeName[used++] = (char)(0x80UL | ((codePoint >> 12) & 0x3FUL));
			nativeName[used++] = (char)(0x80UL | ((codePoint >> 6) & 0x3FUL));
			nativeName[used++] = (char)(0x80UL | (codePoint & 0x3FUL));
		}
	}
	nativeName[used] = 0;

	value = (const unsigned char*)getenv(nativeName);
	free(nativeName);
	if (value == 0) return -1;

	while (*value != 0)
	{
		unsigned long codePoint = *value++;
		int continuationCount = 0;

		if (codePoint >= 0xF0UL && codePoint < 0xF8UL) { continuationCount = 3; codePoint &= 0x07UL; }
		else if (codePoint >= 0xE0UL && codePoint < 0xF0UL) { continuationCount = 2; codePoint &= 0x0FUL; }
		else if (codePoint >= 0xC0UL && codePoint < 0xE0UL) { continuationCount = 1; codePoint &= 0x1FUL; }
		else if (codePoint >= 0x80UL) codePoint = 0xFFFDUL;

		while (continuationCount != 0)
		{
			if ((*value & 0xC0) != 0x80)
			{
				codePoint = 0xFFFDUL;
				break;
			}
			codePoint = (codePoint << 6) | (unsigned long)(*value++ & 0x3F);
			--continuationCount;
		}
		if (codePoint > 0x10FFFFUL || (codePoint >= 0xD800UL && codePoint <= 0xDFFFUL)) codePoint = 0xFFFDUL;

		if (codePoint < 0x10000UL)
		{
			if (length < capacity) buffer[length] = (il2x_char)codePoint;
			++length;
		}
		else
		{
			codePoint -= 0x10000UL;
			if (length + 1 < capacity)
			{
				buffer[length] = (il2x_char)(0xD800UL + (codePoint >> 10));
				buffer[length + 1] = (il2x_char)(0xDC00UL + (codePoint & 0x3FFUL));
			}
			length += 2;
		}
	}
	return length;
}

#endif