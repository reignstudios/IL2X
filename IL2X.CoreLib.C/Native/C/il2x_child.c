/*
 * IL2X child processes. See il2x_child.h.
 *
 * A thread that starts a process or waits for one is in a blocking region of the collector: the other
 * threads need not wait for it. What the caller passes is copied to native memory first, so nothing of the
 * managed heap is used while the thread counts as stopped.
 */
#include "il2x_child.h"
#include "il2x_runtime.h"

#include <stdlib.h>
#include <string.h>

#if defined(IL2X_NO_PROCESSES) || defined(__EMSCRIPTEN__) || defined(__wasm__) || defined(__native_client__)
#define IL2X_CHILD_NONE 1
#elif defined(_WIN32)
#define IL2X_CHILD_WINDOWS 1
#elif defined(__unix__) || defined(__unix) || defined(__APPLE__)
#define IL2X_CHILD_POSIX 1
#else
#define IL2X_CHILD_NONE 1
#endif

#if defined(IL2X_CHILD_WINDOWS)

/*
 * ==== Windows ====
 *
 * Declared here instead of including <windows.h> (see il2x_time.c / il2x_file.c). The structures are passed
 * as void*, which is right with and without the declarations of <windows.h>.
 */
typedef il2x_native_int (__stdcall *il2x_child_farproc)(void);
typedef int (__stdcall *il2x_child_shell_execute)(void* info);

#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) int __stdcall CreateProcessW(const wchar_t* application, wchar_t* commandLine, void* processSecurity, void* threadSecurity, int inheritHandles, unsigned long flags, void* environment, const wchar_t* directory, void* startupInfo, void* processInformation);
__declspec(dllimport) unsigned long __stdcall WaitForSingleObject(void* handle, unsigned long milliseconds);
__declspec(dllimport) int __stdcall GetExitCodeProcess(void* process, unsigned long* exitCode);
__declspec(dllimport) int __stdcall TerminateProcess(void* process, unsigned int exitCode);
__declspec(dllimport) unsigned long __stdcall GetProcessId(void* process);
__declspec(dllimport) int __stdcall CloseHandle(void* handle);
__declspec(dllimport) unsigned long __stdcall GetLastError(void);
__declspec(dllimport) void* __stdcall LoadLibraryW(const wchar_t* fileName);
__declspec(dllimport) il2x_child_farproc __stdcall GetProcAddress(void* module, const char* name);
#define IL2X_CHILD_MODULE(library) (library)
#else
#define IL2X_CHILD_MODULE(library) ((HMODULE)(library))
#endif

#define IL2X_CHILD_CREATE_UNICODE_ENVIRONMENT 0x00000400UL
#define IL2X_CHILD_CREATE_NO_WINDOW           0x08000000UL
#define IL2X_CHILD_WAIT_OBJECT_0              0UL
#define IL2X_CHILD_WAIT_TIMEOUT               258UL
#define IL2X_CHILD_INFINITE                   0xFFFFFFFFUL
#define IL2X_CHILD_ERROR_PROC_NOT_FOUND       127

#define IL2X_CHILD_SEE_MASK_NOCLOSEPROCESS 0x00000040UL
#define IL2X_CHILD_SEE_MASK_FLAG_DDEWAIT   0x00000100UL
#define IL2X_CHILD_SEE_MASK_FLAG_NO_UI     0x00000400UL

/* STARTUPINFOW */
typedef struct il2x_child_startup
{
	unsigned long size;
	wchar_t* reserved;
	wchar_t* desktop;
	wchar_t* title;
	unsigned long x;
	unsigned long y;
	unsigned long width;
	unsigned long height;
	unsigned long columns;
	unsigned long rows;
	unsigned long fill;
	unsigned long flags;
	unsigned short show;
	unsigned short reserved2Size;
	unsigned char* reserved2;
	void* input;
	void* output;
	void* error;
} il2x_child_startup;

/* PROCESS_INFORMATION */
typedef struct il2x_child_information
{
	void* process;
	void* thread;
	unsigned long processId;
	unsigned long threadId;
} il2x_child_information;

/* SHELLEXECUTEINFOW: all its members are as large as a pointer or 4 bytes, so the packing of <shellapi.h> on x86 changes nothing */
typedef struct il2x_child_shell
{
	unsigned long size;
	unsigned long mask;
	void* window;
	const wchar_t* verb;
	const wchar_t* file;
	const wchar_t* parameters;
	const wchar_t* directory;
	int show;
	void* instance;
	void* idList;
	const wchar_t* className;
	void* classKey;
	unsigned long hotKey;
	void* monitor;
	void* process;
} il2x_child_shell;

/* A copy in native memory with a 0 at its end; released with free. 0 for no text and when out of memory. */
static wchar_t* il2x_child_copy(const il2x_char* text)
{
	size_t length = 0;
	size_t i;
	wchar_t* copy;

	if (text == 0) return 0;
	while (text[length] != 0) ++length;
	copy = (wchar_t*)malloc((length + 1) * sizeof(wchar_t));
	if (copy == 0) return 0;
	for (i = 0; i < length; ++i) copy[i] = (wchar_t)text[i];
	copy[length] = 0;
	return copy;
}

il2x_i32 il2x_child_kind(void)
{
	return IL2X_CHILD_KIND_WINDOWS;
}

il2x_i32 il2x_child_start_command(const il2x_char* commandLine, const il2x_char* directory, il2x_i32 flags, void** handle, il2x_i32* id, il2x_i32* error)
{
	il2x_child_startup startup;
	il2x_child_information information;
	wchar_t* command = il2x_child_copy(commandLine);
	wchar_t* where = il2x_child_copy(directory);
	unsigned long creation = IL2X_CHILD_CREATE_UNICODE_ENVIRONMENT;
	unsigned long failure = 0;
	int created;

	*handle = 0;
	*id = 0;
	*error = 0;
	if (command == 0 || (directory != 0 && where == 0))
	{
		free(command);
		free(where);
		return IL2X_CHILD_NO_MEMORY;
	}

	memset(&startup, 0, sizeof(startup));
	memset(&information, 0, sizeof(information));
	startup.size = (unsigned long)sizeof(startup);
	if ((flags & IL2X_CHILD_NO_WINDOW) != 0) creation |= IL2X_CHILD_CREATE_NO_WINDOW;

	/* the child gets the handles that can be inherited, as in .NET: its console output is that of this program */
	il2x_gc_blocking_enter();
	created = CreateProcessW(0, command, 0, 0, 1, creation, 0, where, (void*)&startup, (void*)&information);
	if (!created) failure = GetLastError();
	il2x_gc_blocking_leave();

	free(command);
	free(where);
	if (!created)
	{
		*error = (il2x_i32)failure;
		return IL2X_CHILD_FAILED;
	}

	CloseHandle(information.thread);
	*handle = information.process;
	*id = (il2x_i32)information.processId;
	return IL2X_CHILD_OK;
}

/*
 * ShellExecuteExW, looked up once. shell32.dll is loaded when it is first needed and not linked, like the
 * other libraries of Windows the runtime uses. Threads that get here at the same time look it up more than
 * once and store the same address, which does no harm.
 */
static il2x_child_shell_execute il2x_child_shell_function = 0;

il2x_i32 il2x_child_start_shell(const il2x_char* file, const il2x_char* arguments, const il2x_char* directory, const il2x_char* verb, il2x_i32 windowStyle, void** handle, il2x_i32* id, il2x_i32* error)
{
	il2x_child_shell info;
	wchar_t* fileCopy = il2x_child_copy(file);
	wchar_t* argumentsCopy = il2x_child_copy(arguments);
	wchar_t* directoryCopy = il2x_child_copy(directory);
	wchar_t* verbCopy = il2x_child_copy(verb);
	unsigned long failure = 0;
	int started = 0;

	*handle = 0;
	*id = 0;
	*error = 0;
	if (fileCopy == 0 || (arguments != 0 && argumentsCopy == 0) || (directory != 0 && directoryCopy == 0) || (verb != 0 && verbCopy == 0))
	{
		free(fileCopy);
		free(argumentsCopy);
		free(directoryCopy);
		free(verbCopy);
		return IL2X_CHILD_NO_MEMORY;
	}

	memset(&info, 0, sizeof(info));
	info.size = (unsigned long)sizeof(info);
	info.mask = IL2X_CHILD_SEE_MASK_NOCLOSEPROCESS | IL2X_CHILD_SEE_MASK_FLAG_DDEWAIT | IL2X_CHILD_SEE_MASK_FLAG_NO_UI;
	info.verb = verbCopy;
	info.file = fileCopy;
	info.parameters = argumentsCopy;
	info.directory = directoryCopy;
	info.show = windowStyle == IL2X_CHILD_WINDOW_HIDDEN ? 0 : windowStyle == IL2X_CHILD_WINDOW_MINIMIZED ? 2 : windowStyle == IL2X_CHILD_WINDOW_MAXIMIZED ? 3 : 1;

	il2x_gc_blocking_enter();
	if (il2x_child_shell_function == 0)
	{
		void* library = (void*)LoadLibraryW(L"shell32.dll");
		if (library != 0) il2x_child_shell_function = (il2x_child_shell_execute)GetProcAddress(IL2X_CHILD_MODULE(library), "ShellExecuteExW");
	}
	if (il2x_child_shell_function == 0)
	{
		failure = IL2X_CHILD_ERROR_PROC_NOT_FOUND;
	}
	else
	{
		started = il2x_child_shell_function((void*)&info);
		if (!started) failure = GetLastError();
	}
	il2x_gc_blocking_leave();

	free(fileCopy);
	free(argumentsCopy);
	free(directoryCopy);
	free(verbCopy);
	if (!started)
	{
		*error = (il2x_i32)failure;
		return IL2X_CHILD_FAILED;
	}

	/* no process when the shell opened it in a program that already ran */
	if (info.process != 0)
	{
		*handle = info.process;
		*id = (il2x_i32)GetProcessId(info.process);
	}
	return IL2X_CHILD_OK;
}

il2x_i32 il2x_child_start_arguments(const il2x_u8* arguments, il2x_i32 count, const il2x_u8* directory, il2x_i32 flags, void** handle, il2x_i32* id, il2x_i32* error)
{
	(void)arguments;
	(void)count;
	(void)directory;
	(void)flags;
	*handle = 0;
	*id = 0;
	*error = 0;
	return IL2X_CHILD_UNSUPPORTED;
}

il2x_i32 il2x_child_wait(void* handle, il2x_i32 id, il2x_i32 milliseconds, il2x_i32* exitCode)
{
	unsigned long result;
	unsigned long code = 0;

	(void)id;
	*exitCode = 0;
	if (handle == 0) return -1;

	if (milliseconds == 0)
	{
		result = WaitForSingleObject(handle, 0);
	}
	else
	{
		il2x_gc_blocking_enter();
		result = WaitForSingleObject(handle, milliseconds < 0 ? IL2X_CHILD_INFINITE : (unsigned long)milliseconds);
		il2x_gc_blocking_leave();
	}

	if (result == IL2X_CHILD_WAIT_TIMEOUT) return 0;
	if (result != IL2X_CHILD_WAIT_OBJECT_0 || !GetExitCodeProcess(handle, &code)) return -1;
	*exitCode = (il2x_i32)code;
	return 1;
}

il2x_bool il2x_child_kill(void* handle, il2x_i32 id)
{
	(void)id;
	return (il2x_bool)(handle != 0 && TerminateProcess(handle, (unsigned int)-1) != 0);
}

void il2x_child_close(void* handle)
{
	if (handle != 0) CloseHandle(handle);
}

#elif defined(IL2X_CHILD_POSIX)

/*
 * ==== POSIX ====
 */
#include <errno.h>
#include <fcntl.h>
#include <signal.h>
#include <sys/types.h>
#include <sys/wait.h>
#include <time.h>
#include <unistd.h>

#if defined(__APPLE__)
#define IL2X_CHILD_OPENER "open"
#else
#define IL2X_CHILD_OPENER "xdg-open"
#endif

il2x_i32 il2x_child_kind(void)
{
	return IL2X_CHILD_KIND_POSIX;
}

il2x_i32 il2x_child_start_command(const il2x_char* commandLine, const il2x_char* directory, il2x_i32 flags, void** handle, il2x_i32* id, il2x_i32* error)
{
	(void)commandLine;
	(void)directory;
	(void)flags;
	*handle = 0;
	*id = 0;
	*error = 0;
	return IL2X_CHILD_UNSUPPORTED;
}

il2x_i32 il2x_child_start_shell(const il2x_char* file, const il2x_char* arguments, const il2x_char* directory, const il2x_char* verb, il2x_i32 windowStyle, void** handle, il2x_i32* id, il2x_i32* error)
{
	(void)file;
	(void)arguments;
	(void)directory;
	(void)verb;
	(void)windowStyle;
	*handle = 0;
	*id = 0;
	*error = 0;
	return IL2X_CHILD_UNSUPPORTED;
}

il2x_i32 il2x_child_start_arguments(const il2x_u8* arguments, il2x_i32 count, const il2x_u8* directory, il2x_i32 flags, void** handle, il2x_i32* id, il2x_i32* error)
{
	size_t size = 0;
	size_t directorySize = directory != 0 ? strlen((const char*)directory) + 1 : 0;
	char* texts;
	char** list;
	char* where = 0;
	const char* next = (const char*)arguments;
	int report[2];
	int failure = 0;
	size_t got = 0;
	pid_t child;
	il2x_i32 i;

	*handle = 0;
	*id = 0;
	*error = 0;
	if (arguments == 0 || count <= 0) return IL2X_CHILD_UNSUPPORTED;

	/* the texts follow each other */
	for (i = 0; i < count; ++i)
	{
		size_t length = strlen(next) + 1;
		size += length;
		next += length;
	}

	texts = (char*)malloc(size + directorySize);
	list = (char**)malloc(((size_t)count + 1) * sizeof(char*));
	if (texts == 0 || list == 0)
	{
		free(texts);
		free(list);
		return IL2X_CHILD_NO_MEMORY;
	}

	memcpy(texts, arguments, size);
	next = texts;
	for (i = 0; i < count; ++i)
	{
		list[i] = (char*)next;
		next += strlen(next) + 1;
	}
	list[count] = 0;
	if (directory != 0)
	{
		where = texts + size;
		memcpy(where, directory, directorySize);
	}

	/* The child tells through a pipe why it could not run the program. When it can, the pipe closes with nothing in it. */
	if (pipe(report) != 0)
	{
		*error = (il2x_i32)errno;
		free(texts);
		free(list);
		return IL2X_CHILD_FAILED;
	}
	fcntl(report[0], F_SETFD, FD_CLOEXEC);
	fcntl(report[1], F_SETFD, FD_CLOEXEC);

	il2x_gc_blocking_enter();
	child = fork();
	if (child == 0)
	{
		/* in the child: only what may be called between fork and exec */
		if (where == 0 || chdir(where) == 0)
		{
			execvp(list[0], list);
			if ((flags & IL2X_CHILD_SHELL) != 0 && (errno == ENOENT || errno == EACCES || errno == ENOEXEC))
			{
				/* not a program: a document or a link, which the desktop knows how to open */
				execlp(IL2X_CHILD_OPENER, IL2X_CHILD_OPENER, list[0], (char*)0);
			}
		}
		failure = errno;
		while (write(report[1], &failure, sizeof(failure)) < 0 && errno == EINTR) { }
		_exit(127);
	}

	if (child < 0)
	{
		failure = errno;
	}
	else
	{
		close(report[1]);
		report[1] = -1;
		while (got < sizeof(failure))
		{
			ssize_t part = read(report[0], (char*)&failure + got, sizeof(failure) - got);
			if (part > 0) got += (size_t)part;
			else if (part == 0 || errno != EINTR) break;
		}
		if (got == sizeof(failure))
		{
			/* the child has ended without running the program */
			int status;
			while (waitpid(child, &status, 0) < 0 && errno == EINTR) { }
		}
		else
		{
			failure = 0;
		}
	}
	il2x_gc_blocking_leave();

	close(report[0]);
	if (report[1] >= 0) close(report[1]);
	free(texts);
	free(list);

	if (child < 0 || failure != 0)
	{
		*error = (il2x_i32)failure;
		return IL2X_CHILD_FAILED;
	}

	*id = (il2x_i32)child;
	return IL2X_CHILD_OK;
}

il2x_i32 il2x_child_wait(void* handle, il2x_i32 id, il2x_i32 milliseconds, il2x_i32* exitCode)
{
	int status = 0;
	pid_t result;
	il2x_i32 waited = 0;
	il2x_i32 step = 1;

	(void)handle;
	*exitCode = 0;

	if (milliseconds < 0)
	{
		il2x_gc_blocking_enter();
		do result = waitpid((pid_t)id, &status, 0); while (result < 0 && errno == EINTR);
		il2x_gc_blocking_leave();
	}
	else
	{
		/* waitpid has no time limit: look, sleep a little longer each time, look again */
		for (;;)
		{
			struct timespec pause;

			do result = waitpid((pid_t)id, &status, WNOHANG); while (result < 0 && errno == EINTR);
			if (result != 0 || waited >= milliseconds) break;

			if (step > milliseconds - waited) step = milliseconds - waited;
			pause.tv_sec = 0;
			pause.tv_nsec = (long)step * 1000000L;
			il2x_gc_blocking_enter();
			nanosleep(&pause, 0);
			il2x_gc_blocking_leave();
			waited += step;
			if (step < 32) step *= 2;
		}
	}

	if (result == 0) return 0;
	if (result < 0) return -1;
	*exitCode = WIFEXITED(status) ? (il2x_i32)WEXITSTATUS(status) : WIFSIGNALED(status) ? 128 + (il2x_i32)WTERMSIG(status) : -1;
	return 1;
}

il2x_bool il2x_child_kill(void* handle, il2x_i32 id)
{
	(void)handle;
	return (il2x_bool)(id > 0 && kill((pid_t)id, SIGKILL) == 0);
}

void il2x_child_close(void* handle)
{
	(void)handle;
}

#else

/*
 * ==== no processes ====
 */
il2x_i32 il2x_child_kind(void)
{
	return IL2X_CHILD_KIND_NONE;
}

il2x_i32 il2x_child_start_command(const il2x_char* commandLine, const il2x_char* directory, il2x_i32 flags, void** handle, il2x_i32* id, il2x_i32* error)
{
	(void)commandLine;
	(void)directory;
	(void)flags;
	*handle = 0;
	*id = 0;
	*error = 0;
	return IL2X_CHILD_UNSUPPORTED;
}

il2x_i32 il2x_child_start_shell(const il2x_char* file, const il2x_char* arguments, const il2x_char* directory, const il2x_char* verb, il2x_i32 windowStyle, void** handle, il2x_i32* id, il2x_i32* error)
{
	(void)file;
	(void)arguments;
	(void)directory;
	(void)verb;
	(void)windowStyle;
	*handle = 0;
	*id = 0;
	*error = 0;
	return IL2X_CHILD_UNSUPPORTED;
}

il2x_i32 il2x_child_start_arguments(const il2x_u8* arguments, il2x_i32 count, const il2x_u8* directory, il2x_i32 flags, void** handle, il2x_i32* id, il2x_i32* error)
{
	(void)arguments;
	(void)count;
	(void)directory;
	(void)flags;
	*handle = 0;
	*id = 0;
	*error = 0;
	return IL2X_CHILD_UNSUPPORTED;
}

il2x_i32 il2x_child_wait(void* handle, il2x_i32 id, il2x_i32 milliseconds, il2x_i32* exitCode)
{
	(void)handle;
	(void)id;
	(void)milliseconds;
	*exitCode = 0;
	return -1;
}

il2x_bool il2x_child_kill(void* handle, il2x_i32 id)
{
	(void)handle;
	(void)id;
	return 0;
}

void il2x_child_close(void* handle)
{
	(void)handle;
}

#endif
