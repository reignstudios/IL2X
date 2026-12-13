/*
 * IL2X time support. C89 has no wall clock with a useful resolution and no way to wait, so this is one of
 * the few runtime files that talks to the operating system:
 *
 *   Windows        QueryPerformanceCounter, GetSystemTimeAsFileTime and Sleep
 *   POSIX systems  clock_gettime and nanosleep
 *   anything else  clock() and time() of the C library: processor time instead of elapsed time, a wall
 *                  clock that advances in seconds, and waiting keeps the processor busy. Platforms that can
 *                  do better add their own block below.
 *
 * The offset of local time is taken from localtime and gmtime of the C library on every platform.
 */
#include "il2x_time.h"
#include "il2x_gc.h"

#if defined(IL2X_THREAD_EMULATION)
#include "il2x_resumable.h"
#endif

#include <time.h>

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
__declspec(dllimport) void __stdcall GetSystemTimeAsFileTime(unsigned long* fileTime);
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
	if (milliseconds < 0) return;
	il2x_gc_blocking_enter();
	Sleep((unsigned long)milliseconds);
	il2x_gc_blocking_leave();
}

il2x_bool il2x_time_yield(void)
{
	/* Spins that only Yield (SpinWait, CAS retries) must still reach a safepoint for STW. */
	il2x_gc_safepoint();
	return (il2x_bool)(SwitchToThread() != 0);
}

il2x_i64 il2x_time_utc_now(void)
{
	/* a FILETIME: two 32 bit halves, low one first, of the time in units of 100 nanoseconds since 1601-01-01 */
	unsigned long parts[2];
	il2x_i64 fileTime;
	parts[0] = 0;
	parts[1] = 0;
	GetSystemTimeAsFileTime((void*)parts);

	fileTime = (il2x_i64)(((il2x_u64)parts[1] << 32) | (il2x_u64)parts[0]);
	return fileTime - IL2X_I64_C(116444736000000000);
}

#elif defined(__unix__) || defined(__unix) || defined(__APPLE__)

/* il2x_platform.h asks for these declarations (_POSIX_C_SOURCE) when the compiler runs in strict ISO C mode */
#include <errno.h>
#include <sched.h>

il2x_bool il2x_time_yield(void)
{
	/* Spins that only Yield (SpinWait, CAS retries) must still reach a safepoint for STW. */
	il2x_gc_safepoint();
#if defined(IL2X_THREAD_EMULATION)
	/* Cooperative yield: park and let the scheduler run other logical threads. */
	return (il2x_bool)il2x_emulation_park_yield();
#else
	/* the system does not tell whether another thread ran */
	sched_yield();
	return 1;
#endif
}

il2x_i64 il2x_time_ticks(void)
{
#if defined(IL2X_THREAD_EMULATION)
	/* Same clock as sleep/join deadlines so busy-wait idle advances managed timeouts. */
	return il2x_emulation_now_ms() * IL2X_I64_C(1000000);
#else
	struct timespec now;
#if defined(CLOCK_MONOTONIC)
	if (clock_gettime(CLOCK_MONOTONIC, &now) != 0)
#endif
	{
		if (clock_gettime(CLOCK_REALTIME, &now) != 0) return 0;
	}
	return (il2x_i64)now.tv_sec * 1000000000L + (il2x_i64)now.tv_nsec;
#endif
}

il2x_i64 il2x_time_ticks_per_second(void)
{
	return 1000000000L;
}

il2x_i64 il2x_time_utc_now(void)
{
	struct timespec now;
	if (clock_gettime(CLOCK_REALTIME, &now) != 0) return 0;
	return (il2x_i64)now.tv_sec * 10000000L + (il2x_i64)(now.tv_nsec / 100L);
}

void il2x_time_sleep(il2x_i32 milliseconds)
{
#if defined(IL2X_THREAD_EMULATION)
	/* Park on a deadline; scheduler clock-busy-waits when every thread is time-blocked. */
	if (milliseconds < 0) return;
	il2x_gc_safepoint();
	il2x_emulation_park_sleep(milliseconds);
#else
	struct timespec request;
	struct timespec remaining;
	if (milliseconds < 0) return;

	request.tv_sec = (time_t)(milliseconds / 1000);
	request.tv_nsec = (long)(milliseconds % 1000) * 1000000L;

	il2x_gc_blocking_enter();
	/* a signal ends the wait early; carry on with what is left */
	while (nanosleep(&request, &remaining) != 0 && errno == EINTR) request = remaining;
	il2x_gc_blocking_leave();
#endif
}

#else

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

il2x_i64 il2x_time_utc_now(void)
{
	/* C89 does not say what a time_t counts; on every system this fallback is likely to meet it is seconds since 1970 */
	time_t now = time((time_t*)0);
	return now == (time_t)-1 ? 0 : (il2x_i64)now * 10000000L;
}

#endif

il2x_i32 il2x_time_utc_offset(il2x_i64 unixSeconds)
{
	time_t moment = (time_t)unixSeconds;
	struct tm* broken;
	struct tm local;
	struct tm utc;
	long days;

	/* both functions return the same static storage, so each result is copied before the next call */
	broken = localtime(&moment);
	if (broken == 0) return 0;
	local = *broken;

	broken = gmtime(&moment);
	if (broken == 0) return 0;
	utc = *broken;

	/* the two dates are the same or one day apart */
	if (local.tm_year != utc.tm_year) days = local.tm_year > utc.tm_year ? 1L : -1L;
	else days = (long)(local.tm_yday - utc.tm_yday);

	return (il2x_i32)(days * 86400L
		+ (long)(local.tm_hour - utc.tm_hour) * 3600L
		+ (long)(local.tm_min - utc.tm_min) * 60L
		+ (long)(local.tm_sec - utc.tm_sec));
}
