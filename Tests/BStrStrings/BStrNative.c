/*
 * The native code of the BStrStrings test: it makes, reads and releases BSTR text the way native code of
 * the platform does.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project). For the expected output the same file is built as a DLL,
 * which the program loads when it runs on .NET:
 *   cl /LD /DBSTR_NATIVE_DLL BStrNative.c
 */
#include <stddef.h>
#include <string.h>

#if defined(BSTR_NATIVE_DLL)
#define BSTR_API __declspec(dllexport)
#else
#define BSTR_API
#endif

typedef unsigned short bstr_char;

#if defined(_WIN32)

/* the BSTR functions of Windows */
#pragma comment(lib, "oleaut32.lib")
__declspec(dllimport) bstr_char* __stdcall SysAllocStringLen(const bstr_char* text, unsigned int count);
__declspec(dllimport) void __stdcall SysFreeString(bstr_char* text);
__declspec(dllimport) unsigned int __stdcall SysStringLen(bstr_char* text);

static bstr_char* bstr_new(unsigned int count) { return SysAllocStringLen(0, count); }
static void bstr_delete(bstr_char* text) { SysFreeString(text); }
static int bstr_count(const bstr_char* text) { return (int)SysStringLen((bstr_char*)text); }

#else

/* what .NET does where there is no BSTR of the system: a block of the C heap that starts one pointer before the text */
#include <stdlib.h>

static bstr_char* bstr_new(unsigned int count)
{
	unsigned int bytes = count * 2u;
	char* block = (char*)malloc(sizeof(void*) + bytes + 2u);
	char* text = block + sizeof(void*);
	memcpy(text - sizeof(bytes), &bytes, sizeof(bytes));
	text[bytes] = 0;
	text[bytes + 1u] = 0;
	return (bstr_char*)text;
}

static void bstr_delete(bstr_char* text)
{
	if (text != 0) free((char*)text - sizeof(void*));
}

static int bstr_count(const bstr_char* text)
{
	unsigned int bytes;
	if (text == 0) return 0;
	memcpy(&bytes, (const char*)text - sizeof(bytes), sizeof(bytes));
	return (int)(bytes / 2u);
}

#endif

/* the number of code units the BSTR says it has; -1 for null */
BSTR_API int bstr_length(const bstr_char* text)
{
	return text == 0 ? -1 : bstr_count(text);
}

/* the sum of the code units, zeroes inside the text included; -2 when no zero follows the text */
BSTR_API int bstr_sum(const bstr_char* text)
{
	int count, i, sum = 0;
	if (text == 0) return -1;
	count = bstr_count(text);
	if (text[count] != 0) return -2;
	for (i = 0; i < count; ++i) sum += text[i];
	return sum;
}

/* a BSTR of letters that the caller releases; 'zeroAt' puts a zero inside the text when it is not negative */
BSTR_API bstr_char* bstr_make(int count, int first, int zeroAt)
{
	int i;
	bstr_char* text;
	if (count < 0) return 0;
	text = bstr_new((unsigned int)count);
	for (i = 0; i < count; ++i) text[i] = (bstr_char)('a' + (first + i) % 26);
	if (zeroAt >= 0 && zeroAt < count) text[zeroAt] = 0;
	return text;
}

/* releases a BSTR the caller made */
BSTR_API void bstr_release(bstr_char* text)
{
	bstr_delete(text);
}

/* the text twice, as a BSTR the caller releases; the text itself stays the caller's */
BSTR_API bstr_char* bstr_twice(const bstr_char* text)
{
	int count;
	bstr_char* result;
	if (text == 0) return 0;
	count = bstr_count(text);
	result = bstr_new((unsigned int)count * 2u);
	memcpy(result, text, (size_t)count * 2u);
	memcpy(result + count, text, (size_t)count * 2u);
	return result;
}

/* gives a BSTR through a parameter; returns its length */
BSTR_API int bstr_out(int count, bstr_char** result)
{
	*result = count < 0 ? 0 : bstr_make(count, 3, -1);
	return count;
}

/* replaces the caller's BSTR with its text backwards: releases the one it gets and gives a new one */
BSTR_API void bstr_reverse(bstr_char** text)
{
	int count, i;
	bstr_char* result;
	if (*text == 0) return;
	count = bstr_count(*text);
	result = bstr_new((unsigned int)count);
	for (i = 0; i < count; ++i) result[i] = (*text)[count - 1 - i];
	bstr_delete(*text);
	*text = result;
}
