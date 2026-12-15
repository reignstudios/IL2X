/*
 * The native code of the NativeThreadDetachNoThreads test: it says that the thread ends in a program that
 * has one thread only.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project), so it can call il2x_thread_detach of the IL2X runtime.
 * For the expected output the same file is built as a DLL, which the program loads when it runs on .NET:
 *   cl /LD /DNO_THREADS_NATIVE_DLL NoThreadsNative.c
 * There the call is nothing.
 */
#if defined(NO_THREADS_NATIVE_DLL)
#define NO_THREADS_API __declspec(dllexport)
static void il2x_thread_detach(void) { }
#else
#define NO_THREADS_API
void il2x_thread_detach(void);
#endif

typedef int (*no_threads_callback)(int value);

/* says that the calling thread ends */
NO_THREADS_API void no_threads_detach(void)
{
	il2x_thread_detach();
}

/* says so, calls the program, and says so again */
NO_THREADS_API int no_threads_call(no_threads_callback callback, int value)
{
	int result;
	il2x_thread_detach();
	result = callback(value);
	il2x_thread_detach();
	return result;
}
