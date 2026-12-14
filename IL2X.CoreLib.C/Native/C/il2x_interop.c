/*
 * IL2X native interop support. See il2x_interop.h.
 */
#include "il2x_interop.h"

#include <errno.h>

/*
 * The hosted targets have no shared libraries the way IL2X builds for them: a program of Emscripten is one
 * module (the old Emscripten of asm.js ends the program in dlopen instead of returning nothing), and
 * Native Client has no <dlfcn.h> with newlib.
 */
#if defined(IL2X_NO_DYNAMIC_LIBRARIES) || defined(__EMSCRIPTEN__) || defined(__native_client__)
#define IL2X_INTEROP_NONE 1
#elif defined(_WIN32)
#define IL2X_INTEROP_WINDOWS 1
#elif defined(__unix__) || defined(__unix) || defined(__APPLE__) || defined(__linux__) || defined(__ANDROID__) \
	|| defined(__FreeBSD__) || defined(__HAIKU__)
#define IL2X_INTEROP_DLFCN 1
#else
#define IL2X_INTEROP_NONE 1
#endif

#if defined(IL2X_INTEROP_WINDOWS)

/* Declared here instead of including <windows.h>, see il2x_time.c. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
typedef il2x_native_int (__stdcall *il2x_interop_farproc)(void);
__declspec(dllimport) void* __stdcall LoadLibraryW(const wchar_t* fileName);
__declspec(dllimport) int __stdcall FreeLibrary(void* module);
__declspec(dllimport) void* __stdcall GetModuleHandleW(const wchar_t* moduleName);
__declspec(dllimport) il2x_interop_farproc __stdcall GetProcAddress(void* module, const char* name);
__declspec(dllimport) unsigned long __stdcall GetLastError(void);
__declspec(dllimport) void __stdcall SetLastError(unsigned long error);
#define IL2X_INTEROP_MODULE(library) (library)
#else
#define IL2X_INTEROP_MODULE(library) ((HMODULE)(library))
#endif

void* il2x_interop_library_open(const il2x_char* name, const char* utf8Name)
{
	(void)utf8Name;

	/* wchar_t is a UTF-16 code unit on Windows */
	return (void*)LoadLibraryW((const wchar_t*)name);
}

void* il2x_interop_library_self(void)
{
	return (void*)GetModuleHandleW(0);
}

void il2x_interop_library_close(void* library)
{
	if (library != 0) FreeLibrary(IL2X_INTEROP_MODULE(library));
}

il2x_native_int il2x_interop_library_symbol(void* library, const char* name)
{
	return (il2x_native_int)GetProcAddress(IL2X_INTEROP_MODULE(library), name);
}

il2x_i32 il2x_interop_get_last_error(void)
{
	return (il2x_i32)GetLastError();
}

void il2x_interop_set_last_error(il2x_i32 error)
{
	SetLastError((unsigned long)error);
}

#elif defined(IL2X_INTEROP_DLFCN)

#include <dlfcn.h>

void* il2x_interop_library_open(const il2x_char* name, const char* utf8Name)
{
	(void)name;
	return dlopen(utf8Name, RTLD_LAZY | RTLD_GLOBAL);
}

void* il2x_interop_library_self(void)
{
	return dlopen(0, RTLD_LAZY);
}

void il2x_interop_library_close(void* library)
{
	if (library != 0) dlclose(library);
}

il2x_native_int il2x_interop_library_symbol(void* library, const char* name)
{
	return (il2x_native_int)dlsym(library, name);
}

il2x_i32 il2x_interop_get_last_error(void)
{
	return (il2x_i32)errno;
}

void il2x_interop_set_last_error(il2x_i32 error)
{
	errno = (int)error;
}

#else

void* il2x_interop_library_open(const il2x_char* name, const char* utf8Name)
{
	(void)name;
	(void)utf8Name;
	return 0;
}

void* il2x_interop_library_self(void)
{
	return 0;
}

void il2x_interop_library_close(void* library)
{
	(void)library;
}

il2x_native_int il2x_interop_library_symbol(void* library, const char* name)
{
	(void)library;
	(void)name;
	return 0;
}

il2x_i32 il2x_interop_get_last_error(void)
{
	return (il2x_i32)errno;
}

void il2x_interop_set_last_error(il2x_i32 error)
{
	errno = (int)error;
}

#endif
