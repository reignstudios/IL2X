/*
 * The host application of the LibraryShutdown tests: a C program that is linked with the test program,
 * which IL2X built as a library, and asks it to end with IL2X_Shutdown of il2x_library.h.
 *
 * It starts a thread of its own and calls IL2X_Main on it. The program then runs until it is asked to end:
 * the host waits a short moment, calls IL2X_Shutdown from its first thread and waits for the other thread,
 * which comes back when Main of the program has seen the request and returned. A program that never sees
 * the request never returns, and the test ends by its time limit.
 *
 * The host prints nothing between the start and the end, so the output does not depend on how far the
 * program was when the request came (it may not even have started). The second call of IL2X_Shutdown, after
 * IL2X_Main has returned, shows that the call is harmless then.
 *
 * 'il2x test' builds this file with the compiler of the run (the LibraryHost item of the project).
 */
#if !defined(_WIN32) && !defined(_POSIX_C_SOURCE)
#define _POSIX_C_SOURCE 199309L /* nanosleep */
#endif
#include <stdio.h>
#include "il2x_library.h"

#if defined(_WIN32)
__declspec(dllimport) void* __stdcall CreateThread(void* security, size_t stackSize, unsigned long (__stdcall *start)(void*), void* parameter, unsigned long flags, unsigned long* id);
__declspec(dllimport) unsigned long __stdcall WaitForSingleObject(void* handle, unsigned long milliseconds);
__declspec(dllimport) int __stdcall CloseHandle(void* handle);
__declspec(dllimport) void __stdcall Sleep(unsigned long milliseconds);
#else
#include <pthread.h>
#include <time.h>
#endif

static char host_program[] = "LibraryShutdown";

static int host_result = -1;

static void host_run(void)
{
	char* arguments[2];
	arguments[0] = host_program;
	arguments[1] = 0;
	host_result = IL2X_Main(1, arguments);
}

#if defined(_WIN32)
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

/* a fifth of a second */
static void host_wait(void)
{
#if defined(_WIN32)
	Sleep(200);
#else
	struct timespec time;
	time.tv_sec = 0;
	time.tv_nsec = 200000000L;
	nanosleep(&time, 0);
#endif
}

int main(void)
{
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
	host_wait();
	IL2X_Shutdown();
	WaitForSingleObject(thread, 0xFFFFFFFFul);
	CloseHandle(thread);
#else
	if (pthread_create(&thread, 0, host_thread, 0) != 0)
	{
		printf("host: the thread was not started\n");
		return 1;
	}
	host_wait();
	IL2X_Shutdown();
	pthread_join(thread, 0);
#endif

	IL2X_Shutdown();
	printf("host: asked the program to end, and IL2X_Main returned %d\n", host_result);
	fflush(stdout);
	return host_result;
}
