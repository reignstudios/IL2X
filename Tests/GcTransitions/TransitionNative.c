/*
 * The native code of the GcTransitions test: functions that take their time, call back, and start a thread.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project). For the expected output the same file is built as a DLL,
 * which the program loads when it runs on .NET:
 *   cl /LD /DTRANSITION_NATIVE_DLL TransitionNative.c
 */
#include <stddef.h>

#if defined(TRANSITION_NATIVE_DLL)
#define TRANSITION_API __declspec(dllexport)
#else
#define TRANSITION_API
#endif

/*
 * Emscripten: whether there are threads is known when the program runs. WebAssembly has them. asm.js has one
 * thread, on which IL2X runs the threads of the program in turns, so nothing can wait here and no thread is started.
 */
#if defined(__EMSCRIPTEN__)
#include <emscripten/threading.h>
#define transition_has_threads() emscripten_has_threading_support()
#else
#define transition_has_threads() 1
#endif

#if defined(_WIN32)
__declspec(dllimport) void __stdcall Sleep(unsigned long milliseconds);
__declspec(dllimport) void* __stdcall CreateThread(void* security, size_t stackSize, unsigned long (__stdcall *start)(void*), void* parameter, unsigned long flags, unsigned long* id);
__declspec(dllimport) unsigned long __stdcall WaitForSingleObject(void* handle, unsigned long milliseconds);
__declspec(dllimport) int __stdcall CloseHandle(void* handle);
static void transition_sleep(void) { Sleep(1); }
#else
#include <pthread.h>
#include <unistd.h>
static void transition_sleep(void) { usleep(1000); }
#endif

typedef int (*transition_callback)(int value);
typedef void (*transition_function)(void);

static volatile int transition_inside;
static volatile int transition_released;

/* ---- a function that does not return until another thread says so ---- */

TRANSITION_API void transition_wait(void)
{
	transition_inside = 1;
	if (!transition_has_threads()) return;
	while (!transition_released) transition_sleep();
}

TRANSITION_API int transition_is_inside(void)
{
	return transition_inside;
}

TRANSITION_API void transition_release(void)
{
	transition_released = 1;
}

TRANSITION_API void transition_reset(void)
{
	transition_inside = 0;
	transition_released = 0;
}

TRANSITION_API transition_function transition_get_wait(void)
{
	return transition_wait;
}

/* ---- functions that call back ---- */

TRANSITION_API int transition_call(transition_callback callback, int value)
{
	return callback(value);
}

/* waits like transition_wait, then calls back a number of times */
TRANSITION_API int transition_wait_and_call(transition_callback callback, int count)
{
	int total = 0;
	int i;
	transition_wait();
	for (i = 0; i != count; ++i) total += callback(i);
	return total;
}

/* whether transition_call_on_thread starts threads, or calls back on the thread it is called on */
TRANSITION_API int transition_threads(void)
{
	return transition_has_threads() ? 1 : 0;
}

TRANSITION_API int transition_add(int left, int right)
{
	return left + right;
}

/* ---- a thread of the library's own ---- */

typedef struct transition_work
{
	transition_callback callback;
	int count;
	int total;
} transition_work;

static void transition_run(transition_work* work)
{
	int i;
	for (i = 0; i != work->count; ++i) work->total += work->callback(i);
}

#if defined(_WIN32)
static unsigned long __stdcall transition_thread(void* parameter)
{
	transition_run((transition_work*)parameter);
	return 0;
}
#else
static void* transition_thread(void* parameter)
{
	transition_run((transition_work*)parameter);
	return 0;
}
#endif

/* calls back a number of times on a thread that is started for it, and returns when that thread has ended */
TRANSITION_API int transition_call_on_thread(transition_callback callback, int count)
{
	transition_work work;
	work.callback = callback;
	work.count = count;
	work.total = 0;
#if defined(_WIN32)
	{
		void* thread = CreateThread(0, 0, transition_thread, &work, 0, 0);
		if (thread == 0) return -1;
		WaitForSingleObject(thread, 0xFFFFFFFFUL);
		CloseHandle(thread);
	}
#else
	if (transition_has_threads())
	{
		pthread_t thread;
		if (pthread_create(&thread, 0, transition_thread, &work) != 0) return -1;
		pthread_join(thread, 0);
	}
	else
	{
		transition_run(&work);
	}
#endif
	return work.total;
}
