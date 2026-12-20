/*
 * IL2X BSTR text. See il2x_bstr.h.
 */
#include "il2x_bstr.h"

/* a BSTR holds its length in bytes in 32 bits */
#define IL2X_BSTR_MAX_CHARS ((size_t)0x7FFFFFFFu / 2u)

#if defined(_WIN32)

typedef il2x_native_int (__stdcall *il2x_bstr_farproc)(void);
typedef void* (__stdcall *il2x_bstr_alloc_function)(const wchar_t* text, unsigned int charCount);
typedef void (__stdcall *il2x_bstr_free_function)(void* text);

/* Declared here instead of including <windows.h>, see il2x_time.c. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall LoadLibraryW(const wchar_t* fileName);
__declspec(dllimport) il2x_bstr_farproc __stdcall GetProcAddress(void* module, const char* name);
#define IL2X_BSTR_MODULE(library) (library)
#else
#define IL2X_BSTR_MODULE(library) ((HMODULE)(library))
#endif

/*
 * The functions of oleaut32.dll, looked up once. Threads that get here at the same time look them up more
 * than once and store the same addresses, which does no harm. oleaut32.dll is one of the libraries Windows
 * only ever loads from its own directory.
 */
static il2x_bstr_alloc_function il2x_bstr_alloc_text = 0;
static il2x_bstr_free_function il2x_bstr_free_text = 0;
static il2x_bool il2x_bstr_loaded = 0;

static void il2x_bstr_load(void)
{
	void* library = (void*)LoadLibraryW(L"oleaut32.dll");
	if (library != 0)
	{
		il2x_bstr_alloc_text = (il2x_bstr_alloc_function)GetProcAddress(IL2X_BSTR_MODULE(library), "SysAllocStringLen");
		il2x_bstr_free_text = (il2x_bstr_free_function)GetProcAddress(IL2X_BSTR_MODULE(library), "SysFreeString");
	}
	il2x_bstr_loaded = 1;
}

void* il2x_bstr_alloc(size_t charCount)
{
	if (charCount > IL2X_BSTR_MAX_CHARS) return 0;
	if (!il2x_bstr_loaded) il2x_bstr_load();
	return il2x_bstr_alloc_text != 0 ? il2x_bstr_alloc_text(0, (unsigned int)charCount) : 0;
}

void il2x_bstr_free(void* text)
{
	if (text == 0) return;
	if (!il2x_bstr_loaded) il2x_bstr_load();
	if (il2x_bstr_free_text != 0) il2x_bstr_free_text(text);
}

#else

#include <stdlib.h>
#include <string.h>

void* il2x_bstr_alloc(size_t charCount)
{
	size_t byteCount;
	il2x_u32 length;
	char* block;
	char* text;

	if (charCount > IL2X_BSTR_MAX_CHARS) return 0;
	byteCount = charCount * 2u;
	block = (char*)malloc(sizeof(void*) + byteCount + 2u);
	if (block == 0) return 0;

	text = block + sizeof(void*);
	length = (il2x_u32)byteCount;
	memcpy(text - sizeof(length), &length, sizeof(length));
	text[byteCount] = 0;
	text[byteCount + 1u] = 0;
	return text;
}

void il2x_bstr_free(void* text)
{
	if (text != 0) free((char*)text - sizeof(void*));
}

#endif
