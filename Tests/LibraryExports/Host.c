/*
 * The host application of the LibraryExports tests: a C program that is linked with the test program, which
 * IL2X built as a library, and calls the methods the program exports. il2x_library.h declares the functions
 * every library has (IL2X_Main, IL2X_Shutdown, il2x_thread_detach). The exported methods are declared below,
 * by this file itself, from the signatures the methods have in Program.cs and Structs.cs.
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
 * A program of Emscripten that is built without threads has one thread (asm.js): there the host calls
 * IL2X_Main on it, and makes all its calls inside host_ready, the function Main of the program calls, since
 * that is the only time the host runs while Main does (HOST_ONE_THREAD). The first thread is then the thread
 * of the program and does not say that it is done calling.
 *
 * 'il2x test' builds this file with the compiler of the run (the LibraryHost item of the project).
 */
#include <stdio.h>
#include <stdlib.h>
#include <stddef.h>
#include "il2x_library.h"

#if defined(__EMSCRIPTEN__) && !defined(__EMSCRIPTEN_PTHREADS__)
#define HOST_ONE_THREAD
#endif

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

/*
 * The calling conventions of the exported methods. Only Windows on x86 has more than one: a method without
 * CallConvs has the convention of the system's own interfaces there (__stdcall), and one with CallConvCdecl
 * is __cdecl. Everywhere else there is one convention and nothing to write.
 */
#if defined(_WIN32) && (defined(_M_IX86) || defined(__i386__))
#define HOST_EXPORT __stdcall
#define HOST_CDECL __cdecl
#else
#define HOST_EXPORT
#define HOST_CDECL
#endif

/* ---- the exported methods of Program.cs, as this host declares them ---- */

int HOST_EXPORT exports_add(int left, int right);
double HOST_CDECL exports_scale(double value, float factor);
int HOST_EXPORT exports_describe(unsigned char* buffer, int size, long long number);
int HOST_EXPORT exports_build(int count);
long long HOST_EXPORT exports_count(int amount);
int HOST_EXPORT exports_apply(int operation, int left, int right, int (HOST_CDECL *change)(int));

signed char HOST_EXPORT exports_sbyte(signed char value);
unsigned char HOST_EXPORT exports_byte(unsigned char value);
short HOST_EXPORT exports_short(short value);
unsigned short HOST_EXPORT exports_ushort(unsigned short value);
unsigned int HOST_EXPORT exports_uint(unsigned int value);
long long HOST_EXPORT exports_long(long long value);
unsigned long long HOST_EXPORT exports_ulong(unsigned long long value);
float HOST_EXPORT exports_float(float value);
ptrdiff_t HOST_EXPORT exports_nint(ptrdiff_t value);
size_t HOST_EXPORT exports_nuint(size_t value);
unsigned char HOST_EXPORT exports_bool(unsigned char value);        /* bool: 0 or 1 */
unsigned short HOST_EXPORT exports_char(unsigned short value);      /* char: one UTF-16 unit */
int HOST_EXPORT exports_operation(int value);                       /* an enum of ints */
unsigned char HOST_EXPORT exports_switch(unsigned char value);      /* an enum of bytes */
int* HOST_EXPORT exports_next(int* value);
void* HOST_EXPORT exports_skip(void* value);

/* what the program reads through the pointer of exports_pair: two ints */
typedef struct host_pair
{
	int first;
	int second;
} host_pair;

host_pair* HOST_EXPORT exports_pair(host_pair* value);

/* ---- the structs of Structs.cs and the methods that take and return them by value ---- */

typedef struct host_vec2
{
	float x;
	float y;
} host_vec2;

typedef struct host_vec3
{
	float x;
	float y;
	float z;
} host_vec3;

typedef struct host_mixed
{
	int count;
	double scale;
} host_mixed;

typedef struct host_packed
{
	int a;
	short b;
	unsigned char c;
	signed char d;
	long long e;
} host_packed;

typedef struct host_large
{
	long long id;
	double x;
	double y;
	int kind;
	float weight;
	long long tag;
} host_large;

typedef struct host_segment
{
	host_vec2 from;
	host_vec2 to;
} host_segment;

typedef struct host_framed
{
	host_vec2 origin;
	host_mixed size;
	unsigned char flag;
} host_framed;

host_vec2 HOST_EXPORT exports_vec2(host_vec2 value);
host_vec3 HOST_EXPORT exports_vec3(host_vec3 value);
host_mixed HOST_EXPORT exports_mixed(host_mixed value);
host_packed HOST_EXPORT exports_packed(host_packed value);
host_large HOST_EXPORT exports_large(host_large value);
host_segment HOST_EXPORT exports_segment(host_segment value);
host_framed HOST_EXPORT exports_framed(host_framed value);
host_large HOST_EXPORT exports_combine(host_vec3 first, host_mixed second);
double HOST_CDECL exports_weigh(int before, host_vec2 point, long long between, host_packed packed, float after);
host_vec3 HOST_EXPORT exports_transform(host_vec3 (HOST_CDECL *function)(host_vec3, int), host_vec3 value);
host_large HOST_EXPORT exports_relay(host_large (HOST_CDECL *function)(host_large, host_mixed), host_large value, host_mixed other);

#if defined(HOST_ONE_THREAD)
#define HOST_THREADS 0
#else
#define HOST_THREADS 4       /* besides the first one */
#endif
#define HOST_CALLS 20000     /* of exports_count on each thread */
#define HOST_BUILD_EVERY 1000
#define HOST_BUILD_COUNT 20

static char host_program[] = "LibraryExports";
static char host_ready_address[32];
static int host_result = -1;

/* ---- the program says that Main runs ---- */

static void host_calls(void);

#if defined(HOST_ONE_THREAD)
#elif defined(_WIN32)
static void* host_ready_event;
#else
static pthread_mutex_t host_ready_lock = PTHREAD_MUTEX_INITIALIZER;
static pthread_cond_t host_ready_changed = PTHREAD_COND_INITIALIZER;
static int host_is_ready = 0;
#endif

/* called by Main of the program, on the thread IL2X_Main was called on */
static void HOST_CDECL host_ready(void)
{
#if defined(HOST_ONE_THREAD)
	host_calls();
#elif defined(_WIN32)
	SetEvent(host_ready_event);
#else
	pthread_mutex_lock(&host_ready_lock);
	host_is_ready = 1;
	pthread_cond_signal(&host_ready_changed);
	pthread_mutex_unlock(&host_ready_lock);
#endif
}

#if !defined(HOST_ONE_THREAD)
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
#endif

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
static int HOST_CDECL host_change(int value)
{
	return value + 1;
}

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
	host_expect("pointer to a struct", exports_pair(&pair) == &pair && pair.first == 42 && pair.second == 2);

	host_expect("void*", exports_skip(bytes) == (void*)(bytes + 4));
}

/* ---- structs by value ---- */

static int host_structs_wrong = 0;

/* says which struct came back wrong, with the fields as they arrived */
static void host_struct_expect(const char* function, int right, const char* arrived)
{
	if (right) return;
	++host_structs_wrong;
	printf("host: %s returned %s\n", function, arrived);
}

/* functions of the host that the program calls with structs (exports_transform, exports_relay) */
static host_vec3 HOST_CDECL host_shift(host_vec3 value, int amount)
{
	host_vec3 result;
	result.x = value.x + (float)amount;
	result.y = value.y + (float)(amount * 2);
	result.z = value.z + (float)(amount * 3);
	return result;
}

static host_large HOST_CDECL host_merge(host_large value, host_mixed other)
{
	host_large result;
	result.id = value.id + other.count;
	result.x = value.x + other.scale;
	result.y = value.y * 2;
	result.kind = value.kind + 4;
	result.weight = value.weight + 5;
	result.tag = value.tag;
	return result;
}

static void host_structs(void)
{
	char arrived[256];
	host_vec2 vec2, vec2Back;
	host_vec3 vec3, vec3Back;
	host_mixed mixed, mixedBack;
	host_packed packed, packedBack;
	host_large large, largeBack;
	host_segment segment, segmentBack;
	host_framed framed, framedBack;
	double weight;

	vec2.x = 1.5f;
	vec2.y = -2.25f;
	vec2Back = exports_vec2(vec2);
	sprintf(arrived, "{ %g, %g }", vec2Back.x, vec2Back.y);
	host_struct_expect("exports_vec2", vec2Back.x == 2.5f && vec2Back.y == -0.25f, arrived);

	vec3.x = 10.0f;
	vec3.y = 20.5f;
	vec3.z = -30.0f;
	vec3Back = exports_vec3(vec3);
	sprintf(arrived, "{ %g, %g, %g }", vec3Back.x, vec3Back.y, vec3Back.z);
	host_struct_expect("exports_vec3", vec3Back.x == 11.0f && vec3Back.y == 22.5f && vec3Back.z == -27.0f, arrived);

	mixed.count = -7;
	mixed.scale = 1.0e100;
	mixedBack = exports_mixed(mixed);
	sprintf(arrived, "{ %d, %g }", mixedBack.count, mixedBack.scale);
	host_struct_expect("exports_mixed", mixedBack.count == -6 && mixedBack.scale == 1.0e100 + 2, arrived);
	mixed.scale = 0.5;
	mixedBack = exports_mixed(mixed);
	sprintf(arrived, "{ %d, %g }", mixedBack.count, mixedBack.scale);
	host_struct_expect("exports_mixed", mixedBack.count == -6 && mixedBack.scale == 2.5, arrived);

	packed.a = -2000000000;
	packed.b = -30000;
	packed.c = 250;
	packed.d = -100;
	packed.e = -9007199254740993LL;
	packedBack = exports_packed(packed);
	sprintf(arrived, "{ %d, %d, %d, %d, %lld }", packedBack.a, packedBack.b, packedBack.c, packedBack.d, packedBack.e);
	host_struct_expect("exports_packed", packedBack.a == -1999999999 && packedBack.b == -29998 && packedBack.c == 253 && packedBack.d == -96
		&& packedBack.e == -9007199254740988LL, arrived);

	large.id = 1234567890123LL;
	large.x = 0.25;
	large.y = -8.5;
	large.kind = 77;
	large.weight = 3.5f;
	large.tag = -5LL;
	largeBack = exports_large(large);
	sprintf(arrived, "{ %lld, %g, %g, %d, %g, %lld }", largeBack.id, largeBack.x, largeBack.y, largeBack.kind, largeBack.weight, largeBack.tag);
	host_struct_expect("exports_large", largeBack.id == 1234567890124LL && largeBack.x == 2.25 && largeBack.y == -5.5 && largeBack.kind == 81
		&& largeBack.weight == 8.5f && largeBack.tag == 1LL, arrived);

	segment.from.x = 1.0f;
	segment.from.y = 2.0f;
	segment.to.x = 3.0f;
	segment.to.y = 4.0f;
	segmentBack = exports_segment(segment);
	sprintf(arrived, "{ { %g, %g }, { %g, %g } }", segmentBack.from.x, segmentBack.from.y, segmentBack.to.x, segmentBack.to.y);
	host_struct_expect("exports_segment", segmentBack.from.x == 2.0f && segmentBack.from.y == 4.0f && segmentBack.to.x == 6.0f
		&& segmentBack.to.y == 8.0f, arrived);

	framed.origin.x = 0.5f;
	framed.origin.y = 0.75f;
	framed.size.count = 1000000;
	framed.size.scale = -1.5;
	framed.flag = 200;
	framedBack = exports_framed(framed);
	sprintf(arrived, "{ { %g, %g }, { %d, %g }, %d }", framedBack.origin.x, framedBack.origin.y, framedBack.size.count, framedBack.size.scale, framedBack.flag);
	host_struct_expect("exports_framed", framedBack.origin.x == 1.5f && framedBack.origin.y == 2.75f && framedBack.size.count == 1000003
		&& framedBack.size.scale == 2.5 && framedBack.flag == 205, arrived);

	/* two structs in, a third one out */
	mixed.count = 21;
	mixed.scale = 4.0;
	largeBack = exports_combine(vec3, mixed);
	sprintf(arrived, "{ %lld, %g, %g, %d, %g, %lld }", largeBack.id, largeBack.x, largeBack.y, largeBack.kind, largeBack.weight, largeBack.tag);
	host_struct_expect("exports_combine", largeBack.id == 21LL && largeBack.x == 10.0 && largeBack.y == 24.5 && largeBack.kind == 42
		&& largeBack.weight == -30.0f && largeBack.tag == 4000LL, arrived);

	/* structs between numbers */
	packed.a = 1;
	packed.b = 2;
	packed.c = 3;
	packed.d = 4;
	packed.e = 5;
	vec2.x = 6.0f;
	vec2.y = 7.0f;
	weight = exports_weigh(8, vec2, 9LL, packed, 10.0f);
	sprintf(arrived, "%g", weight);
	host_struct_expect("exports_weigh", weight == 8 + 6 * 2.0 + 7 * 3.0 + 9 * 5.0 + 1 * 7.0 + 2 * 11.0 + 3 * 13.0 + 4 * 17.0 + 5 * 19.0 + 10 * 23.0, arrived);

	/* the program calls functions of the host with structs */
	vec3Back = exports_transform(host_shift, vec3);
	sprintf(arrived, "{ %g, %g, %g }", vec3Back.x, vec3Back.y, vec3Back.z);
	host_struct_expect("exports_transform", vec3Back.x == 21.0f && vec3Back.y == 42.5f && vec3Back.z == 3.0f, arrived);

	largeBack = exports_relay(host_merge, large, mixed);
	sprintf(arrived, "{ %lld, %g, %g, %d, %g, %lld }", largeBack.id, largeBack.x, largeBack.y, largeBack.kind, largeBack.weight, largeBack.tag);
	host_struct_expect("exports_relay", largeBack.id == 1234567890145LL && largeBack.x == 4.25 && largeBack.y == -17.0 && largeBack.kind == 81
		&& largeBack.weight == 8.5f && largeBack.tag == 1LL, arrived);
}

/* what the calls returned, for main to print when the program has ended */
static char host_text[64];
static int host_sum, host_written, host_applied, host_built, host_builds, host_differed;
static double host_scaled;
static long long host_counted;

/*
 * Every call of the host, made while Main of the program runs: on the first thread while the program runs
 * on its own, or inside host_ready where the host has one thread. At the end it asks the program to end.
 */
static void host_calls(void)
{
	host_thread_id threads[HOST_THREADS + 1];
	host_work work[HOST_THREADS + 1];
	int index;

	/* every exported function once, from the first thread */
	host_sum = exports_add(40, 2);
	host_scaled = exports_scale(1.5, 4.0f);
	host_written = exports_describe((unsigned char*)host_text, (int)sizeof(host_text), 1234567890123LL);
	host_applied = exports_apply(1 /* Operation.Multiply */, 6, 7, host_change);
	host_built = exports_build(HOST_BUILD_COUNT);
	host_values();
	host_structs();

	/* and two of them from five threads at once */
	for (index = 0; index != HOST_THREADS + 1; ++index)
	{
		work[index].built = host_built;
		work[index].builds = 0;
		work[index].differed = 0;
	}
	for (index = 0; index != HOST_THREADS; ++index)
	{
		if (!host_start(&threads[index], host_calling_thread, &work[index + 1]))
		{
			printf("host: a calling thread was not started\n");
			exit(1);
		}
	}
	host_call(&work[0]);
	for (index = 0; index != HOST_THREADS; ++index) host_join(threads[index]);

	host_counted = exports_count(0);
	host_builds = 0;
	host_differed = 0;
	for (index = 0; index != HOST_THREADS + 1; ++index)
	{
		host_builds += work[index].builds;
		host_differed += work[index].differed;
	}

#if !defined(HOST_ONE_THREAD)
	/* the first thread is done calling too */
	il2x_thread_detach();
#endif

	IL2X_Shutdown();
}

int main(void)
{
#if !defined(HOST_ONE_THREAD)
	host_thread_id program;
#endif

#if defined(HOST_ONE_THREAD)
	printf("host: calls IL2X_Main on its only thread\n");
#else
	printf("host: calls IL2X_Main on a thread of its own\n");
#endif
	fflush(stdout);

#if defined(_WIN32)
	host_ready_event = CreateEventA(0, 1, 0, 0);
#endif
	sprintf(host_ready_address, "%llu", (unsigned long long)(size_t)host_ready);
#if defined(HOST_ONE_THREAD)
	/* Main of the program calls host_ready, which makes the calls and asks the program to end */
	host_program_thread(0);
#else
	if (!host_start(&program, host_program_thread, 0))
	{
		printf("host: the thread of the program was not started\n");
		return 1;
	}
	host_wait_until_ready();
	host_calls();
	host_join(program);
#endif

	printf("host: exports_add(40, 2) = %d\n", host_sum);
	printf("host: exports_scale(1.5, 4) = %.1f\n", host_scaled);
	printf("host: exports_describe wrote %d bytes: %s\n", host_written, host_text);
	printf("host: exports_apply(Multiply, 6, 7) and host_change = %d\n", host_applied);
	printf("host: %d of the other types of values came back wrong\n", host_wrong);
	printf("host: %d of the calls with structs by value came back wrong\n", host_structs_wrong);
	printf("host: exports_build(%d) = %d, and %d of %d calls on %d threads gave something else\n", HOST_BUILD_COUNT, host_built, host_differed, host_builds, HOST_THREADS + 1);
	printf("host: exports_count says %d after %d calls on each of %d threads\n", (int)host_counted, HOST_CALLS, HOST_THREADS + 1);
	printf("host: IL2X_Main returned %d\n", host_result);
	fflush(stdout);
	return host_result;
}
