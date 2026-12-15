/*
 * The native code of the NativeThreadDetach test: threads of its own that call the program and say when
 * they end.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project), so it can call il2x_thread_detach of the IL2X runtime.
 * For the expected output the same file is built as a DLL, which the program loads when it runs on .NET:
 *   cl /LD /DDETACH_NATIVE_DLL DetachNative.c
 * .NET is told by the operating system when a thread ends, so there the call is nothing.
 */
#include <stddef.h>

#if defined(DETACH_NATIVE_DLL)
#define DETACH_API __declspec(dllexport)
static void il2x_thread_detach(void) { }
#else
#define DETACH_API
void il2x_thread_detach(void);
#endif

/*
 * Emscripten: whether there are threads is known when the program runs. WebAssembly has them. asm.js has one
 * thread, on which IL2X runs the threads of the program in turns, so no thread is started there.
 */
#if defined(__EMSCRIPTEN__)
#include <emscripten/threading.h>
#define detach_has_threads() emscripten_has_threading_support()
#else
#define detach_has_threads() 1
#endif

#if defined(_WIN32)
__declspec(dllimport) void* __stdcall CreateThread(void* security, size_t stackSize, unsigned long (__stdcall *start)(void*), void* parameter, unsigned long flags, unsigned long* id);
__declspec(dllimport) unsigned long __stdcall WaitForSingleObject(void* handle, unsigned long milliseconds);
__declspec(dllimport) int __stdcall CloseHandle(void* handle);
#else
#include <pthread.h>
#endif

typedef int (*detach_callback)(int value);

/* what a thread of the library does, in this order */
#define DETACH_BEFORE 1 /* says that it ends before it has called the program */
#define DETACH_AFTER 2  /* says so after its calls */
#define DETACH_TWICE 4  /* and once more */
#define DETACH_AGAIN 8  /* then calls the program again, and says so again */

#define DETACH_MAX_THREADS 16

typedef struct detach_work
{
	detach_callback callback;
	int count;
	int steps;
	int total;
} detach_work;

static void detach_run(detach_work* work)
{
	int i;
	if (work->steps & DETACH_BEFORE) il2x_thread_detach();
	for (i = 0; i != work->count; ++i) work->total += work->callback(i);
	if (work->steps & DETACH_AFTER) il2x_thread_detach();
	if (work->steps & DETACH_TWICE) il2x_thread_detach();
	if (work->steps & DETACH_AGAIN)
	{
		for (i = 0; i != work->count; ++i) work->total += work->callback(100 + i);
		il2x_thread_detach();
	}
}

#if defined(_WIN32)
static unsigned long __stdcall detach_thread(void* parameter)
{
	detach_run((detach_work*)parameter);
	return 0;
}
#else
static void* detach_thread(void* parameter)
{
	detach_run((detach_work*)parameter);
	return 0;
}
#endif

/* whether detach_call_on_threads starts threads, or calls back on the thread it is called on */
DETACH_API int detach_threads(void)
{
	return detach_has_threads() ? 1 : 0;
}

/*
 * Starts a number of threads at once. Each calls back 'count' times and does the steps, and the function
 * returns the sum of what the calls gave when all of the threads have ended.
 */
DETACH_API int detach_call_on_threads(detach_callback callback, int count, int steps, int threads)
{
	detach_work work[DETACH_MAX_THREADS];
	int total = 0;
	int i;

	if (threads < 1) threads = 1;
	if (threads > DETACH_MAX_THREADS) threads = DETACH_MAX_THREADS;
	for (i = 0; i != threads; ++i)
	{
		work[i].callback = callback;
		work[i].count = count;
		work[i].steps = steps;
		work[i].total = 0;
	}

#if defined(_WIN32)
	{
		void* handles[DETACH_MAX_THREADS];
		for (i = 0; i != threads; ++i)
		{
			handles[i] = CreateThread(0, 0, detach_thread, &work[i], 0, 0);
			if (handles[i] == 0) detach_run(&work[i]);
		}
		for (i = 0; i != threads; ++i)
		{
			if (handles[i] == 0) continue;
			WaitForSingleObject(handles[i], 0xFFFFFFFFUL);
			CloseHandle(handles[i]);
		}
	}
#else
	if (detach_has_threads())
	{
		pthread_t ids[DETACH_MAX_THREADS];
		int started[DETACH_MAX_THREADS];
		for (i = 0; i != threads; ++i)
		{
			started[i] = pthread_create(&ids[i], 0, detach_thread, &work[i]) == 0;
			if (!started[i]) detach_run(&work[i]);
		}
		for (i = 0; i != threads; ++i)
		{
			if (started[i]) pthread_join(ids[i], 0);
		}
	}
	else
	{
		for (i = 0; i != threads; ++i) detach_run(&work[i]);
	}
#endif

	for (i = 0; i != threads; ++i) total += work[i].total;
	return total;
}

/* says that the calling thread ends, whatever thread that is */
DETACH_API void detach_here(void)
{
	il2x_thread_detach();
}
