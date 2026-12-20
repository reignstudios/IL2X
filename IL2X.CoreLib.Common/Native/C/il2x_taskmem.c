/*
 * IL2X memory that managed and native code hand to each other. See il2x_taskmem.h.
 */
#include "il2x_taskmem.h"

#if defined(_WIN32)

typedef il2x_native_int (__stdcall *il2x_taskmem_farproc)(void);
typedef void* (__stdcall *il2x_taskmem_alloc_function)(size_t byteCount);
typedef void* (__stdcall *il2x_taskmem_realloc_function)(void* block, size_t byteCount);
typedef void (__stdcall *il2x_taskmem_free_function)(void* block);

/* Declared here instead of including <windows.h>, see il2x_time.c. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall LoadLibraryW(const wchar_t* fileName);
__declspec(dllimport) il2x_taskmem_farproc __stdcall GetProcAddress(void* module, const char* name);
__declspec(dllimport) void* __stdcall LocalAlloc(unsigned int flags, size_t byteCount);
__declspec(dllimport) void* __stdcall LocalReAlloc(void* block, size_t byteCount, unsigned int flags);
__declspec(dllimport) void* __stdcall LocalFree(void* block);
#define IL2X_TASKMEM_MODULE(library) (library)
#else
#define IL2X_TASKMEM_MODULE(library) ((HMODULE)(library))
#endif

#define IL2X_TASKMEM_LOCAL_FIXED 0x0000u    /* LMEM_FIXED: the result is the address of the block */
#define IL2X_TASKMEM_LOCAL_MOVEABLE 0x0002u /* LMEM_MOVEABLE: LocalReAlloc may move a fixed block */

/* Windows uses values below 64K for atoms and resource numbers where it takes addresses otherwise. */
#define IL2X_TASKMEM_IS_ADDRESS(block) (((size_t)(block) >> 16) != 0)

/*
 * The functions of ole32.dll, looked up once. Threads that get here at the same time look them up more than
 * once and store the same addresses, which does no harm. ole32.dll is one of the libraries Windows only ever
 * loads from its own directory.
 */
static il2x_taskmem_alloc_function il2x_taskmem_alloc_task = 0;
static il2x_taskmem_realloc_function il2x_taskmem_realloc_task = 0;
static il2x_taskmem_free_function il2x_taskmem_free_task = 0;
static il2x_bool il2x_taskmem_loaded = 0;

static void il2x_taskmem_load(void)
{
	void* library = (void*)LoadLibraryW(L"ole32.dll");
	if (library != 0)
	{
		il2x_taskmem_alloc_task = (il2x_taskmem_alloc_function)GetProcAddress(IL2X_TASKMEM_MODULE(library), "CoTaskMemAlloc");
		il2x_taskmem_realloc_task = (il2x_taskmem_realloc_function)GetProcAddress(IL2X_TASKMEM_MODULE(library), "CoTaskMemRealloc");
		il2x_taskmem_free_task = (il2x_taskmem_free_function)GetProcAddress(IL2X_TASKMEM_MODULE(library), "CoTaskMemFree");
	}
	il2x_taskmem_loaded = 1;
}

void* il2x_taskmem_alloc(size_t byteCount)
{
	if (!il2x_taskmem_loaded) il2x_taskmem_load();
	return il2x_taskmem_alloc_task != 0 ? il2x_taskmem_alloc_task(byteCount) : 0;
}

void* il2x_taskmem_realloc(void* block, size_t byteCount)
{
	if (!il2x_taskmem_loaded) il2x_taskmem_load();
	return il2x_taskmem_realloc_task != 0 ? il2x_taskmem_realloc_task(block, byteCount) : 0;
}

void il2x_taskmem_free(void* block)
{
	if (!IL2X_TASKMEM_IS_ADDRESS(block)) return;
	if (!il2x_taskmem_loaded) il2x_taskmem_load();
	if (il2x_taskmem_free_task != 0) il2x_taskmem_free_task(block);
}

void* il2x_taskmem_local_alloc(size_t byteCount)
{
	return (void*)LocalAlloc(IL2X_TASKMEM_LOCAL_FIXED, byteCount);
}

void* il2x_taskmem_local_realloc(void* block, size_t byteCount)
{
	return (void*)LocalReAlloc(block, byteCount, IL2X_TASKMEM_LOCAL_MOVEABLE);
}

void il2x_taskmem_local_free(void* block)
{
	if (IL2X_TASKMEM_IS_ADDRESS(block)) LocalFree(block);
}

#else

#include <stdlib.h>

void* il2x_taskmem_alloc(size_t byteCount)
{
	/* what malloc(0) returns is up to the C library; a block of one byte is a block everywhere */
	return malloc(byteCount != 0 ? byteCount : 1);
}

void* il2x_taskmem_realloc(void* block, size_t byteCount)
{
	return realloc(block, byteCount != 0 ? byteCount : 1);
}

void il2x_taskmem_free(void* block)
{
	if (block != 0) free(block);
}

void* il2x_taskmem_local_alloc(size_t byteCount)
{
	return malloc(byteCount != 0 ? byteCount : 1);
}

void* il2x_taskmem_local_realloc(void* block, size_t byteCount)
{
	return realloc(block, byteCount != 0 ? byteCount : 1);
}

void il2x_taskmem_local_free(void* block)
{
	if (block != 0) free(block);
}

#endif
