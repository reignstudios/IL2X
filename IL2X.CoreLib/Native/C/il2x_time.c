/*
 * IL2X time support. C89 has no wall clock with a useful resolution and no way to wait, so this is one of
 * the few runtime files that talks to the operating system:
 *
 *   Windows        QueryPerformanceCounter and Sleep
 *   POSIX systems  clock_gettime and nanosleep
 *   anything else  clock() of the C library: processor time instead of elapsed time, and waiting keeps the
 *                  processor busy. Platforms that can do better add their own block below.
 */
#include "il2x_time.h"

#if defined(_WIN32)

/*
 * Declared here instead of including <windows.h>, which would bring thousands of names into the program
 * when everything is emitted into a single file. The counter is a LARGE_INTEGER, a union around a 64 bit
 * integer. When <windows.h> is part of the translation unit anyway, its declarations are used.
 */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) int __stdcall QueryPerformanceCounter(il2x_i64* count);
__declspec(dllimport) int __stdcall QueryPerformanceFrequency(il2x_i64* frequency);
__declspec(dllimport) void __stdcall Sleep(unsigned long milliseconds);
__declspec(dllimport) int __stdcall SwitchToThread(void);
#endif

il2x_i64 il2x_time_ticks(void)
{
	il2x_i64 count = 0;
	QueryPerformanceCounter((void*)&count);
	return count;
}

il2x_i64 il2x_time_ticks_per_second(void)
{
	il2x_i64 frequency = 0;
	QueryPerformanceFrequency((void*)&frequency);
	return frequency > 0 ? frequency : 1;
}

void il2x_time_sleep(il2x_i32 milliseconds)
{
	if (milliseconds >= 0) Sleep((unsigned long)milliseconds);
}

il2x_bool il2x_time_yield(void)
{
	return (il2x_bool)(SwitchToThread() != 0);
}

#elif defined(__unix__) || defined(__unix) || defined(__APPLE__)

/* il2x_platform.h asks for these declarations (_POSIX_C_SOURCE) when the compiler runs in strict ISO C mode */
#include <time.h>
#include <errno.h>
#include <sched.h>

il2x_bool il2x_time_yield(void)
{
	/* the system does not tell whether another thread ran */
	sched_yield();
	return 1;
}

il2x_i64 il2x_time_ticks(void)
{
	struct timespec now;
#if defined(CLOCK_MONOTONIC)
	if (clock_gettime(CLOCK_MONOTONIC, &now) != 0)
#endif
	{
		if (clock_gettime(CLOCK_REALTIME, &now) != 0) return 0;
	}
	return (il2x_i64)now.tv_sec * 1000000000L + (il2x_i64)now.tv_nsec;
}

il2x_i64 il2x_time_ticks_per_second(void)
{
	return 1000000000L;
}

void il2x_time_sleep(il2x_i32 milliseconds)
{
	struct timespec request;
	struct timespec remaining;
	if (milliseconds < 0) return;

	request.tv_sec = (time_t)(milliseconds / 1000);
	request.tv_nsec = (long)(milliseconds % 1000) * 1000000L;

	/* a signal ends the wait early; carry on with what is left */
	while (nanosleep(&request, &remaining) != 0 && errno == EINTR) request = remaining;
}

#else

#include <time.h>

il2x_i64 il2x_time_ticks(void)
{
	clock_t now = clock();
	return now == (clock_t)-1 ? 0 : (il2x_i64)now;
}

il2x_i64 il2x_time_ticks_per_second(void)
{
	return (il2x_i64)CLOCKS_PER_SEC;
}

void il2x_time_sleep(il2x_i32 milliseconds)
{
	clock_t start = clock();
	double ticks = (double)milliseconds / 1000.0 * (double)CLOCKS_PER_SEC;
	if (start == (clock_t)-1) return;

	while ((double)(clock() - start) < ticks)
	{
	}
}

il2x_bool il2x_time_yield(void)
{
	return 0;
}

#endif
