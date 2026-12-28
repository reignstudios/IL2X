/*
 * The host application of the LibraryLoaded test: a C program that is NOT linked with the test program, which
 * IL2X built as a dynamic library. It loads the library from its own directory when it runs (LoadLibrary on
 * Windows, dlopen on Linux and macOS) and asks it for every function by name: IL2X_Main, IL2X_Shutdown,
 * il2x_thread_detach and the methods the program exports. The library is never unloaded.
 *
 * Then it does what the host of LibraryExports does: it calls IL2X_Main on a thread of its own, waits until
 * Main of the program calls host_ready, calls the exported functions from its first thread and from four more
 * at the same time, asks the program to end and waits for IL2X_Main to return. One of the functions counts in
 * a field each thread has its own copy of, so every thread has to see the numbers 1, 2, 3, ... of its own.
 *
 * The host prints nothing between the start and the end, and every number it prints is the same in every run.
 *
 * 'il2x test' builds this file with the compiler of the run and puts the library next to it
 * (IL2XLibraryHostLoads of the project).
 */
#include <stdio.h>
#include <stdlib.h>
#include <stddef.h>
#include <string.h>

#if defined(_WIN32)
__declspec(dllimport) void* __stdcall LoadLibraryW(const wchar_t* name);
__declspec(dllimport) void* __stdcall GetProcAddress(void* module, const char* name);
__declspec(dllimport) unsigned long __stdcall GetModuleFileNameW(void* module, wchar_t* name, unsigned long size);
__declspec(dllimport) unsigned long __stdcall GetLastError(void);
__declspec(dllimport) void* __stdcall CreateThread(void* security, size_t stackSize, unsigned long (__stdcall *start)(void*), void* parameter, unsigned long flags, unsigned long* id);
__declspec(dllimport) unsigned long __stdcall WaitForSingleObject(void* handle, unsigned long milliseconds);
__declspec(dllimport) int __stdcall CloseHandle(void* handle);
__declspec(dllimport) void* __stdcall CreateEventA(void* security, int manualReset, int initialState, const char* name);
__declspec(dllimport) int __stdcall SetEvent(void* event);
typedef void* host_thread_id;
typedef unsigned long (__stdcall *host_thread_start)(void*);
#define HOST_THREAD_RESULT unsigned long __stdcall
#define HOST_CDECL __cdecl
#else
#include <dlfcn.h>
#include <pthread.h>
#include <unistd.h>
#if defined(__APPLE__)
#include <mach-o/dyld.h>
#endif
typedef pthread_t host_thread_id;
typedef void* (*host_thread_start)(void*);
#define HOST_THREAD_RESULT void*
#define HOST_CDECL
#endif

/* ---- the functions of the library, found by name ---- */

static int (HOST_CDECL *library_main)(int argc, char** argv);
static void (HOST_CDECL *library_shutdown)(void);
static void (HOST_CDECL *library_thread_detach)(void);
static int (HOST_CDECL *loaded_add)(int left, int right);
static long long (HOST_CDECL *loaded_count)(int amount);
static int (HOST_CDECL *loaded_mine)(void);
static int (HOST_CDECL *loaded_build)(int count);

static void* host_library;
static int host_missing = 0;

/* a function pointer of the library by its name; the conversion goes through a number, since C has none from void* */
static size_t host_find(const char* name)
{
#if defined(_WIN32)
	void* found = GetProcAddress(host_library, name);
#else
	void* found = dlsym(host_library, name);
#endif
	if (found == 0)
	{
		++host_missing;
		printf("host: the library has no function '%s'\n", name);
	}
	return (size_t)found;
}

/* loads the library that lies next to this program; 0 when it cannot be loaded */
static int host_load(void)
{
#if defined(_WIN32)
	static wchar_t path[1024];
	static const wchar_t name[] = L"LibraryLoaded.dll";
	unsigned long length = GetModuleFileNameW(0, path, 1000);
	unsigned long index;
	while (length != 0 && path[length - 1] != L'\\' && path[length - 1] != L'/') --length;
	for (index = 0; index != sizeof(name) / sizeof(name[0]); ++index) path[length + index] = name[index];
	host_library = LoadLibraryW(path);
	if (host_library == 0) printf("host: LoadLibrary failed with the error %lu\n", GetLastError());
#else
	static char path[4096];
	size_t length = 0;
#if defined(__APPLE__)
	uint32_t size = 3900;
	if (_NSGetExecutablePath(path, &size) == 0) length = strlen(path);
	strcpy(path + ((length = (size_t)(strrchr(path, '/') != 0 ? strrchr(path, '/') - path + 1 : 0))), "libLibraryLoaded.dylib");
#else
	ssize_t read = readlink("/proc/self/exe", path, 3900);
	if (read > 0) length = (size_t)read;
	path[length] = 0;
	length = (size_t)(strrchr(path, '/') != 0 ? strrchr(path, '/') - path + 1 : 0);
	strcpy(path + length, "libLibraryLoaded.so");
#endif
	host_library = dlopen(path, RTLD_NOW | RTLD_LOCAL);
	if (host_library == 0) printf("host: dlopen failed: %s\n", dlerror());
#endif
	if (host_library == 0) return 0;

	library_main = (int (HOST_CDECL *)(int, char**))host_find("IL2X_Main");
	library_shutdown = (void (HOST_CDECL *)(void))host_find("IL2X_Shutdown");
	library_thread_detach = (void (HOST_CDECL *)(void))host_find("il2x_thread_detach");
	loaded_add = (int (HOST_CDECL *)(int, int))host_find("loaded_add");
	loaded_count = (long long (HOST_CDECL *)(int))host_find("loaded_count");
	loaded_mine = (int (HOST_CDECL *)(void))host_find("loaded_mine");
	loaded_build = (int (HOST_CDECL *)(int))host_find("loaded_build");
	return host_missing == 0;
}

#define HOST_THREADS 4       /* besides the first one */
#define HOST_CALLS 20000     /* of loaded_count and loaded_mine on each thread */
#define HOST_BUILD_EVERY 1000
#define HOST_BUILD_COUNT 20

static char host_program[] = "LibraryLoaded";
static char host_ready_address[32];
static char host_second[] = "second";
static int host_result = -1;

/* ---- the program says that Main runs ---- */

#if defined(_WIN32)
static void* host_ready_event;
#else
static pthread_mutex_t host_ready_lock = PTHREAD_MUTEX_INITIALIZER;
static pthread_cond_t host_ready_changed = PTHREAD_COND_INITIALIZER;
static int host_is_ready = 0;
#endif

/* called by Main of the program, on the thread IL2X_Main was called on */
static void HOST_CDECL host_ready(void)
{
#if defined(_WIN32)
	SetEvent(host_ready_event);
#else
	pthread_mutex_lock(&host_ready_lock);
	host_is_ready = 1;
	pthread_cond_signal(&host_ready_changed);
	pthread_mutex_unlock(&host_ready_lock);
#endif
}

static void host_wait_until_ready(void)
{
#if defined(_WIN32)
	WaitForSingleObject(host_ready_event, 0xFFFFFFFFul);
#else
	pthread_mutex_lock(&host_ready_lock);
	while (!host_is_ready) pthread_cond_wait(&host_ready_changed, &host_ready_lock);
	pthread_mutex_unlock(&host_ready_lock);
#endif
}

static HOST_THREAD_RESULT host_program_thread(void* parameter)
{
	char* arguments[4];
	(void)parameter;
	arguments[0] = host_program;
	arguments[1] = host_ready_address;
	arguments[2] = host_second;
	arguments[3] = 0;
	host_result = library_main(3, arguments);
	return 0;
}

/* ---- what every calling thread does ---- */

typedef struct host_work
{
	int built;     /* what loaded_build returns */
	int builds;    /* how often it was called */
	int differed;  /* and how often it returned something else */
	int strangers; /* how often loaded_mine returned a number that is not this thread's next one */
} host_work;

static void host_call(host_work* work)
{
	int index;
	for (index = 0; index != HOST_CALLS; ++index)
	{
		loaded_count(1);
		if (loaded_mine() != index + 1) ++work->strangers;
		if (index % HOST_BUILD_EVERY == 0)
		{
			++work->builds;
			if (loaded_build(HOST_BUILD_COUNT) != work->built) ++work->differed;
		}
	}
}

static HOST_THREAD_RESULT host_calling_thread(void* parameter)
{
	host_call((host_work*)parameter);
	/* the thread ends: the program lets go of what it kept for it */
	library_thread_detach();
	return 0;
}

static int host_start(host_thread_id* thread, host_thread_start start, void* parameter)
{
#if defined(_WIN32)
	*thread = CreateThread(0, 0, start, parameter, 0, 0);
	return *thread != 0;
#else
	return pthread_create(thread, 0, start, parameter) == 0;
#endif
}

static void host_join(host_thread_id thread)
{
#if defined(_WIN32)
	WaitForSingleObject(thread, 0xFFFFFFFFul);
	CloseHandle(thread);
#else
	pthread_join(thread, 0);
#endif
}

int main(void)
{
	host_thread_id program;
	host_thread_id threads[HOST_THREADS];
	host_work work[HOST_THREADS + 1];
	int index, builds = 0, differed = 0, strangers = 0;
	long long counted;

	/* the program writes through the C library of its own; this host writes before it starts and after it has ended */
	printf("host: loading the library\n");
	fflush(stdout);
	if (!host_load()) return 3;
	printf("host: the library is loaded, and every function was found by its name\n");
	fflush(stdout);

#if defined(_WIN32)
	host_ready_event = CreateEventA(0, 1, 0, 0);
#endif
	sprintf(host_ready_address, "%llu", (unsigned long long)(size_t)host_ready);
	if (!host_start(&program, host_program_thread, 0)) return 4;
	host_wait_until_ready();

	/* Main runs: the exported functions may be called */
	work[0].built = loaded_build(HOST_BUILD_COUNT);
	for (index = 0; index <= HOST_THREADS; ++index)
	{
		work[index].built = work[0].built;
		work[index].builds = 0;
		work[index].differed = 0;
		work[index].strangers = 0;
	}
	for (index = 0; index != HOST_THREADS; ++index)
	{
		if (!host_start(&threads[index], host_calling_thread, &work[index + 1])) return 5;
	}
	host_call(&work[0]);
	for (index = 0; index != HOST_THREADS; ++index) host_join(threads[index]);
	for (index = 0; index <= HOST_THREADS; ++index)
	{
		builds += work[index].builds;
		differed += work[index].differed;
		strangers += work[index].strangers;
	}
	counted = loaded_count(0);
	index = loaded_add(40, 2);

	library_shutdown();
	host_join(program);
	library_shutdown();   /* once more, after IL2X_Main has returned: it only sets the request */

	printf("host: loaded_add(40, 2) returned %d\n", index);
	printf("host: %d threads counted to %lld\n", HOST_THREADS + 1, counted);
	printf("host: %d of %d calls of loaded_mine returned a number of another thread\n", strangers, (HOST_THREADS + 1) * HOST_CALLS);
	printf("host: %d of %d calls of loaded_build returned another number\n", differed, builds);
	printf("host: IL2X_Main returned %d\n", host_result);
	return host_result;
}
