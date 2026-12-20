/*
 * IL2X special folders of Windows. See il2x_folder.h.
 */
#include "il2x_folder.h"

#if defined(_WIN32)

/* Declared here instead of including <windows.h>, see il2x_time.c. */
typedef il2x_native_int (__stdcall *il2x_folder_farproc)(void);
typedef long (__stdcall *il2x_folder_get_path)(void* window, int folder, void* token, unsigned long flags, wchar_t* path);

#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall LoadLibraryW(const wchar_t* fileName);
__declspec(dllimport) il2x_folder_farproc __stdcall GetProcAddress(void* module, const char* name);
#define IL2X_FOLDER_MODULE(library) (library)
#else
#define IL2X_FOLDER_MODULE(library) ((HMODULE)(library))
#endif

/*
 * SHGetFolderPathW, looked up once. shell32.dll is loaded when it is first needed and not linked, like the
 * other libraries of Windows the runtime uses. Threads that get here at the same time look it up more than
 * once and store the same address, which does no harm.
 */
static il2x_folder_get_path il2x_folder_function = 0;

il2x_i32 il2x_folder_path(il2x_i32 folder, il2x_i32 options, il2x_char* buffer)
{
	wchar_t path[IL2X_FOLDER_CAPACITY];
	il2x_i32 length = 0;

	if (il2x_folder_function == 0)
	{
		void* library = (void*)LoadLibraryW(L"shell32.dll");
		if (library != 0) il2x_folder_function = (il2x_folder_get_path)GetProcAddress(IL2X_FOLDER_MODULE(library), "SHGetFolderPathW");
		if (il2x_folder_function == 0) return 0;
	}

	/* S_OK only: S_FALSE is a folder that does not exist */
	path[0] = 0;
	if (il2x_folder_function(0, (int)(folder | options), 0, 0, path) != 0) return 0;

	while (length < IL2X_FOLDER_CAPACITY && path[length] != 0)
	{
		buffer[length] = (il2x_char)path[length];
		++length;
	}
	return length;
}

#else

il2x_i32 il2x_folder_path(il2x_i32 folder, il2x_i32 options, il2x_char* buffer)
{
	(void)folder;
	(void)options;
	(void)buffer;
	return 0;
}

#endif
