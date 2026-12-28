/*
 * The host application of the LibraryHost test: a C program that is linked with the test program, which
 * IL2X built as a static library, and calls it through il2x_library.h, the header IL2X wrote next to the library.
 *
 * It starts a thread of its own and calls IL2X_Main on it, as a host application usually does, with the name
 * of the program and two arguments. The second argument has characters outside ASCII, as UTF-8. The host
 * returns what IL2X_Main returned, which is what Main of the program returned.
 *
 * A program of Emscripten that is built without threads has none to start (asm.js): there the host calls
 * IL2X_Main on its only thread (HOST_ONE_THREAD).
 *
 * 'il2x test' builds this file with the compiler of the run (the LibraryHost item of the project).
 */
#include <stdio.h>
#include "il2x_library.h"

#if defined(__EMSCRIPTEN__) && !defined(__EMSCRIPTEN_PTHREADS__)
#define HOST_ONE_THREAD
#endif

#if defined(HOST_ONE_THREAD)
#elif defined(_WIN32)
__declspec(dllimport) void* __stdcall CreateThread(void* security, size_t stackSize, unsigned long (__stdcall *start)(void*), void* parameter, unsigned long flags, unsigned long* id);
__declspec(dllimport) unsigned long __stdcall WaitForSingleObject(void* handle, unsigned long milliseconds);
__declspec(dllimport) int __stdcall CloseHandle(void* handle);
#else
#include <pthread.h>
#endif

static char host_program[] = "LibraryHost";
static char host_first[] = "first";
/* "second", a space, U+00E4 (a with diaeresis) and U+20AC (the euro sign) */
static char host_second[] = "second \xC3\xA4\xE2\x82\xAC";

static int host_result = -1;

static void host_run(void)
{
	char* arguments[4];
	arguments[0] = host_program;
	arguments[1] = host_first;
	arguments[2] = host_second;
	arguments[3] = 0;
	host_result = IL2X_Main(3, arguments);
}

#if defined(HOST_ONE_THREAD)
#elif defined(_WIN32)
static unsigned long __stdcall host_thread(void* parameter)
{
	(void)parameter;
	host_run();
	return 0;
}
#else
static void* host_thread(void* parameter)
{
	(void)parameter;
	host_run();
	return 0;
}
#endif

int main(void)
{
#if defined(HOST_ONE_THREAD)
	printf("host: calls IL2X_Main on its only thread\n");
	fflush(stdout);
	host_run();
#else
#if defined(_WIN32)
	void* thread;
#else
	pthread_t thread;
#endif

	printf("host: calls IL2X_Main on a thread of its own\n");
	fflush(stdout);

#if defined(_WIN32)
	thread = CreateThread(0, 0, host_thread, 0, 0, 0);
	if (thread == 0)
	{
		printf("host: the thread was not started\n");
		return 1;
	}
	WaitForSingleObject(thread, 0xFFFFFFFFul);
	CloseHandle(thread);
#else
	if (pthread_create(&thread, 0, host_thread, 0) != 0)
	{
		printf("host: the thread was not started\n");
		return 1;
	}
	pthread_join(thread, 0);
#endif
#endif

	printf("host: IL2X_Main returned %d\n", host_result);
	fflush(stdout);
	return host_result;
}
