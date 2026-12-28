/*
 * The host application of the LibraryExports tests: a C program that is linked with the test program, which
 * IL2X built as a library, and calls the methods the program exports (il2x_embed.h declares them).
 *
 * It starts a thread of its own and calls IL2X_Main on it. An exported method may only be called while Main
 * of the program runs, so the host passes the address of its function host_ready as the argument of the
 * program, Main calls it, and the host waits for that. Then it calls every exported function from its first
 * thread, and one of them that counts under a lock, and one that creates objects, from its first thread and
 * four more at the same time. A thread that is done calling says so (il2x_thread_detach). At the end the
 * host asks the program to end (IL2X_Shutdown) and waits for IL2X_Main to return.
 *
 * The host prints nothing between the start and the end, and every number it prints is the same in every
 * run: the output does not depend on which thread ran when.
 *
 * 'il2x test' builds this file with the compiler of the run (the LibraryHost item of the project).
 */
#include <stdio.h>
#include <stddef.h>
#include "il2x_embed.h"

#if defined(_WIN32)
__declspec(dllimport) void* __stdcall CreateThread(void* security, size_t stackSize, unsigned long (__stdcall *start)(void*), void* parameter, unsigned long flags, unsigned long* id);
__declspec(dllimport) unsigned long __stdcall WaitForSingleObject(void* handle, unsigned long milliseconds);
__declspec(dllimport) int __stdcall CloseHandle(void* handle);
__declspec(dllimport) void* __stdcall CreateEventA(void* security, int manualReset, int initialState, const char* name);
__declspec(dllimport) int __stdcall SetEvent(void* event);
typedef void* host_thread_id;
typedef unsigned long (__stdcall *host_thread_start)(void*);
#define HOST_THREAD_RESULT unsigned long __stdcall
#else
#include <pthread.h>
typedef pthread_t host_thread_id;
typedef void* (*host_thread_start)(void*);
#define HOST_THREAD_RESULT void*
#endif

#define HOST_THREADS 4       /* besides the first one */
#define HOST_CALLS 20000     /* of exports_count on each thread */
#define HOST_BUILD_EVERY 1000
#define HOST_BUILD_COUNT 20

static char host_program[] = "LibraryExports";
static char host_ready_address[32];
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
static void IL2X_EMBED_CALL host_ready(void)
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
	char* arguments[3];
	(void)parameter;
	arguments[0] = host_program;
	arguments[1] = host_ready_address;
	arguments[2] = 0;
	host_result = IL2X_Main(2, arguments);
	return 0;
}

/* ---- what every calling thread does ---- */

typedef struct host_work
{
	int built;     /* what exports_build returns */
	int builds;    /* how often it was called */
	int differed;  /* and how often it returned something else */
} host_work;

static void host_call(host_work* work)
{
	int index;
	for (index = 0; index != HOST_CALLS; ++index)
	{
		exports_count(1);
		if (index % HOST_BUILD_EVERY == 0)
		{
			++work->builds;
			if (exports_build(HOST_BUILD_COUNT) != work->built) ++work->differed;
		}
	}
}

static HOST_THREAD_RESULT host_calling_thread(void* parameter)
{
	host_call((host_work*)parameter);

	/* the thread ends: the program lets go of what it kept for it */
	il2x_thread_detach();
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

/* a function of the host that the program calls (exports_apply) */
static int IL2X_EMBED_CALL host_change(int value)
{
	return value + 1;
}

/* what the program reads through the pointer of exports_pair: two ints */
typedef struct host_pair
{
	int first;
	int second;
} host_pair;

static int host_wrong = 0;

static void host_expect(const char* type, int right)
{
	if (right) return;
	++host_wrong;
	printf("host: a value of the type %s did not come back right\n", type);
}

/*
 * One exported function for each type a parameter and a result can have besides the ones above. Each returns
 * its argument changed in a known way, and the arguments are the values that are lost first when a type is
 * passed as another one: the lowest and the highest, a negative one, one with bits in every byte.
 */
static void host_values(void)
{
	int numbers[2];
	host_pair pair;
	char bytes[8];

	host_expect("sbyte", exports_sbyte(-128) == -127);
	host_expect("byte", exports_byte(254) == 255);
	host_expect("short", exports_short(-32768) == -32767);
	host_expect("ushort", exports_ushort(65534) == 65535);
	host_expect("uint", exports_uint(4294967294u) == 4294967295u);
	host_expect("long", exports_long(-9007199254740993LL) == -9007199254740992LL);
	host_expect("ulong", exports_ulong(18446744073709551614ULL) == 18446744073709551615ULL);
	host_expect("float", exports_float(1.25f) == 2.5f);
	host_expect("nint", exports_nint((ptrdiff_t)-123456789) == (ptrdiff_t)-123456788);
	host_expect("nuint", exports_nuint((size_t)4000000000u) == (size_t)4000000001u);
	host_expect("bool", exports_bool(1) == 0 && exports_bool(0) == 1);
	host_expect("char", exports_char(0x20AC) == 0x20AD);
	host_expect("enum", exports_operation(1 /* Operation.Multiply */) == 2 && exports_operation(2 /* Operation.Largest */) == 0);
	host_expect("enum of bytes", exports_switch(200 /* Switch.On */) == 0 && exports_switch(0) == 200);

	numbers[0] = 41;
	numbers[1] = 7;
	host_expect("pointer to an int", exports_next(numbers) == numbers + 1 && numbers[0] == 42 && numbers[1] == 7);

	pair.first = 40;
	pair.second = 2;
	host_expect("pointer to a struct", exports_pair(&pair) == (void*)&pair && pair.first == 42 && pair.second == 2);

	host_expect("void*", exports_skip(bytes) == (void*)(bytes + 4));
}

int main(void)
{
	host_thread_id program;
	host_thread_id threads[HOST_THREADS];
	host_work work[HOST_THREADS + 1];
	char text[64];
	int sum, written, applied, built, builds, differed, index;
	double scaled;
	long long counted;

	printf("host: calls IL2X_Main on a thread of its own\n");
	fflush(stdout);

#if defined(_WIN32)
	host_ready_event = CreateEventA(0, 1, 0, 0);
#endif
	sprintf(host_ready_address, "%llu", (unsigned long long)(size_t)host_ready);
	if (!host_start(&program, host_program_thread, 0))
	{
		printf("host: the thread of the program was not started\n");
		return 1;
	}
	host_wait_until_ready();

	/* every exported function once, from the first thread */
	sum = exports_add(40, 2);
	scaled = exports_scale(1.5, 4.0f);
	written = exports_describe((unsigned char*)text, (int)sizeof(text), 1234567890123LL);
	applied = exports_apply(1 /* Operation.Multiply */, 6, 7, host_change);
	built = exports_build(HOST_BUILD_COUNT);
	host_values();

	/* and two of them from five threads at once */
	for (index = 0; index != HOST_THREADS + 1; ++index)
	{
		work[index].built = built;
		work[index].builds = 0;
		work[index].differed = 0;
	}
	for (index = 0; index != HOST_THREADS; ++index)
	{
		if (!host_start(&threads[index], host_calling_thread, &work[index + 1]))
		{
			printf("host: a calling thread was not started\n");
			return 1;
		}
	}
	host_call(&work[0]);
	for (index = 0; index != HOST_THREADS; ++index) host_join(threads[index]);

	counted = exports_count(0);
	builds = 0;
	differed = 0;
	for (index = 0; index != HOST_THREADS + 1; ++index)
	{
		builds += work[index].builds;
		differed += work[index].differed;
	}

	/* the first thread is done calling too */
	il2x_thread_detach();

	IL2X_Shutdown();
	host_join(program);

	printf("host: exports_add(40, 2) = %d\n", sum);
	printf("host: exports_scale(1.5, 4) = %.1f\n", scaled);
	printf("host: exports_describe wrote %d bytes: %s\n", written, text);
	printf("host: exports_apply(Multiply, 6, 7) and host_change = %d\n", applied);
	printf("host: %d of the other types of values came back wrong\n", host_wrong);
	printf("host: exports_build(%d) = %d, and %d of %d calls on %d threads gave something else\n", HOST_BUILD_COUNT, built, differed, builds, HOST_THREADS + 1);
	printf("host: exports_count says %d after %d calls on each of %d threads\n", (int)counted, HOST_CALLS, HOST_THREADS + 1);
	printf("host: IL2X_Main returned %d\n", host_result);
	fflush(stdout);
	return host_result;
}
