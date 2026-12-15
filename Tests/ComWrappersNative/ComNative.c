/*
 * The native code of the ComWrappersNative test: a COM object written in C, and functions that use a COM
 * object the way native code does, through its tables of functions, with QueryInterface and reference counts.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project). For the expected output the same file is built as a DLL,
 * which the program loads when it runs on .NET:
 *   cl /LD /DCOM_NATIVE_DLL ComNative.c
 */
#include <stddef.h>
#include <stdlib.h>
#include <string.h>

#if defined(COM_NATIVE_DLL)
#define COM_API __declspec(dllexport)
#else
#define COM_API
#endif

/* the functions of a COM object are stdcall where that is a calling convention of its own */
#if defined(_WIN32) && defined(_M_IX86)
#define COM_CALL __stdcall
#else
#define COM_CALL
#endif

#define COM_OK 0
#define COM_NO_INTERFACE ((int)0x80004002)
#define COM_INVALID_ARGUMENT ((int)0x80070057)
#define COM_KEPT_MAX 256

typedef struct com_id
{
	unsigned int a;
	unsigned short b;
	unsigned short c;
	unsigned char d[8];
} com_id;

static const com_id id_unknown = { 0x00000000u, 0x0000, 0x0000, { 0xC0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x46 } };
static const com_id id_counter = { 0x5D2A4C10u, 0x91B7, 0x4E0D, { 0xA3, 0x56, 0x0B, 0x1E, 0x6F, 0x2C, 0x70, 0x01 } };
static const com_id id_named = { 0x5D2A4C10u, 0x91B7, 0x4E0D, { 0xA3, 0x56, 0x0B, 0x1E, 0x6F, 0x2C, 0x70, 0x02 } };
static const com_id id_sink = { 0x5D2A4C10u, 0x91B7, 0x4E0D, { 0xA3, 0x56, 0x0B, 0x1E, 0x6F, 0x2C, 0x70, 0x03 } };

static int same_id(const com_id* left, const com_id* right)
{
	return memcmp(left, right, sizeof(com_id)) == 0;
}

/* ---- the interfaces: an interface pointer points at a pointer to one of these tables ---- */

typedef struct unknown_functions
{
	int (COM_CALL *query)(void* self, const com_id* id, void** result);
	unsigned int (COM_CALL *add_ref)(void* self);
	unsigned int (COM_CALL *release)(void* self);
} unknown_functions;

typedef struct counter_functions
{
	unknown_functions unknown;
	int (COM_CALL *next)(void* self, int* result);
	int (COM_CALL *add)(void* self, int amount, int* result);
} counter_functions;

typedef struct named_functions
{
	unknown_functions unknown;
	int (COM_CALL *length)(void* self, int* result);
	int (COM_CALL *letter)(void* self, int index, unsigned short* result);
} named_functions;

typedef struct sink_functions
{
	unknown_functions unknown;
	int (COM_CALL *take)(void* self, void* counter, int* result);
} sink_functions;

#define UNKNOWN_OF(pointer) (*(const unknown_functions**)(pointer))
#define COUNTER_OF(pointer) (*(const counter_functions**)(pointer))
#define NAMED_OF(pointer) (*(const named_functions**)(pointer))
#define SINK_OF(pointer) (*(const sink_functions**)(pointer))

/* ---- a COM object written in C: a counter with a name ---- */

typedef struct native_counter
{
	const counter_functions* counter; /* its ICounter pointer, which is its IUnknown too */
	const named_functions* named;     /* its INamed pointer */
	unsigned int references;
	int value;
} native_counter;

static const char native_name[] = "native";
static int live;

static native_counter* of_named(void* self)
{
	return (native_counter*)((char*)self - offsetof(native_counter, named));
}

static int COM_CALL counter_query(void* self, const com_id* id, void** result)
{
	native_counter* object = (native_counter*)self;
	if (same_id(id, &id_unknown) || same_id(id, &id_counter)) *result = &object->counter;
	else if (same_id(id, &id_named)) *result = &object->named;
	else
	{
		*result = 0;
		return COM_NO_INTERFACE;
	}
	object->references++;
	return COM_OK;
}

static unsigned int COM_CALL counter_add_ref(void* self)
{
	return ++((native_counter*)self)->references;
}

static unsigned int COM_CALL counter_release(void* self)
{
	native_counter* object = (native_counter*)self;
	unsigned int references = --object->references;
	if (references == 0)
	{
		live--;
		free(object);
	}
	return references;
}

static int COM_CALL counter_next(void* self, int* result)
{
	*result = ++((native_counter*)self)->value;
	return COM_OK;
}

static int COM_CALL counter_add(void* self, int amount, int* result)
{
	native_counter* object = (native_counter*)self;
	if (amount < 0) return COM_INVALID_ARGUMENT;
	object->value += amount;
	*result = object->value;
	return COM_OK;
}

static int COM_CALL named_query(void* self, const com_id* id, void** result)
{
	return counter_query(of_named(self), id, result);
}

static unsigned int COM_CALL named_add_ref(void* self)
{
	return counter_add_ref(of_named(self));
}

static unsigned int COM_CALL named_release(void* self)
{
	return counter_release(of_named(self));
}

static int COM_CALL named_length(void* self, int* result)
{
	(void)self;
	*result = (int)(sizeof(native_name) - 1);
	return COM_OK;
}

static int COM_CALL named_letter(void* self, int index, unsigned short* result)
{
	(void)self;
	if (index < 0 || index >= (int)(sizeof(native_name) - 1)) return COM_INVALID_ARGUMENT;
	*result = (unsigned short)native_name[index];
	return COM_OK;
}

static const counter_functions counter_table = { { counter_query, counter_add_ref, counter_release }, counter_next, counter_add };
static const named_functions named_table = { { named_query, named_add_ref, named_release }, named_length, named_letter };

/* A counter of C that starts at a number; the caller gets its IUnknown with one reference. */
COM_API void* com_native_create(int start)
{
	native_counter* object = (native_counter*)malloc(sizeof(native_counter));
	object->counter = &counter_table;
	object->named = &named_table;
	object->references = 1;
	object->value = start;
	live++;
	return &object->counter;
}

/* How many counters of C exist. */
COM_API int com_native_live(void)
{
	return live;
}

/* The reference count of a counter of C, from any of its interface pointers. */
COM_API int com_native_references(void* pointer)
{
	native_counter* object = *(void**)pointer == (void*)&named_table ? of_named(pointer) : (native_counter*)pointer;
	return (int)object->references;
}

/* ---- native code that uses a COM object ---- */

/* Asks for an interface and gives the reference back; the answer of QueryInterface. */
COM_API int com_native_query(void* unknown, const com_id* id)
{
	void* found = 0;
	int hr = UNKNOWN_OF(unknown)->query(unknown, id, &found);
	if (hr == COM_OK) UNKNOWN_OF(found)->release(found);
	else if (found != 0) return -1;
	return hr;
}

/* Whether two interface pointers belong to one object: both have the same IUnknown. */
COM_API int com_native_same(void* left, void* right)
{
	void* first = 0;
	void* second = 0;
	int same;
	if (UNKNOWN_OF(left)->query(left, &id_unknown, &first) != COM_OK) return -1;
	if (UNKNOWN_OF(right)->query(right, &id_unknown, &second) != COM_OK)
	{
		UNKNOWN_OF(first)->release(first);
		return -1;
	}
	same = first == second;
	UNKNOWN_OF(first)->release(first);
	UNKNOWN_OF(second)->release(second);
	return same;
}

/* Uses a COM object as a counter: Next so many times, then Add. The last number goes to result. */
COM_API int com_native_drive(void* unknown, int rounds, int amount, int* result)
{
	void* counter = 0;
	int i;
	int hr = UNKNOWN_OF(unknown)->query(unknown, &id_counter, &counter);
	if (hr != COM_OK) return hr;

	for (i = 0; i < rounds && hr == COM_OK; i++) hr = COUNTER_OF(counter)->next(counter, result);
	if (hr == COM_OK) hr = COUNTER_OF(counter)->add(counter, amount, result);
	UNKNOWN_OF(counter)->release(counter);
	return hr;
}

/* Reads the name of a COM object into a buffer; returns the number of letters, or what failed. */
COM_API int com_native_spell(void* unknown, unsigned short* buffer, int capacity)
{
	void* named = 0;
	int length = 0;
	int i;
	int hr = UNKNOWN_OF(unknown)->query(unknown, &id_named, &named);
	if (hr != COM_OK) return hr;

	hr = NAMED_OF(named)->length(named, &length);
	if (length > capacity) length = capacity;
	for (i = 0; i < length && hr == COM_OK; i++) hr = NAMED_OF(named)->letter(named, i, &buffer[i]);
	UNKNOWN_OF(named)->release(named);
	return hr == COM_OK ? length : hr;
}

/* The same pointer, with a reference for the caller. */
COM_API void* com_native_echo(void* unknown)
{
	UNKNOWN_OF(unknown)->add_ref(unknown);
	return unknown;
}

/* ---- native code that keeps COM objects ---- */

static void* kept[COM_KEPT_MAX];
static int kept_count;

/* Keeps a COM object with a reference of its own; returns the reference count AddRef gave. */
COM_API int com_native_keep(void* unknown)
{
	if (kept_count == COM_KEPT_MAX) return -1;
	kept[kept_count++] = unknown;
	return (int)UNKNOWN_OF(unknown)->add_ref(unknown);
}

/* Uses every kept object as a counter once; returns the sum of the numbers, or -1 when a call failed. */
COM_API int com_native_drive_kept(int amount)
{
	int sum = 0;
	int i;
	for (i = 0; i < kept_count; i++)
	{
		int result = 0;
		if (com_native_drive(kept[i], 1, amount, &result) != COM_OK) return -1;
		sum += result;
	}
	return sum;
}

/* Gives the references of the kept objects back; returns the sum of the counts Release gave. */
COM_API int com_native_drop(void)
{
	int sum = 0;
	int i;
	for (i = 0; i < kept_count; i++) sum += (int)UNKNOWN_OF(kept[i])->release(kept[i]);
	kept_count = 0;
	return sum;
}

/* ---- native code that hands an object of its own to a COM object ---- */

/* Makes a counter of C and gives it to a COM object that takes counters; what that returns goes to result. */
COM_API int com_native_feed(void* unknown, int start, int* result)
{
	void* sink = 0;
	void* counter;
	int hr = UNKNOWN_OF(unknown)->query(unknown, &id_sink, &sink);
	if (hr != COM_OK) return hr;

	counter = com_native_create(start);
	hr = SINK_OF(sink)->take(sink, counter, result);
	UNKNOWN_OF(counter)->release(counter);
	UNKNOWN_OF(sink)->release(sink);
	return hr;
}
