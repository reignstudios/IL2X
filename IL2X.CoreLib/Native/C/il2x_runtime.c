/*
 * IL2X runtime implementation. See il2x_runtime.h.
 *
 * Define IL2X_NO_STDIO to build without <stdio.h> (unhandled exceptions then end the program silently).
 */
#include "il2x_runtime.h"

#include <stdlib.h>
#include <string.h>
#include <math.h>

#ifndef IL2X_NO_STDIO
#include <stdio.h>
#endif

/* Exit code of a program that ends with an unhandled exception. */
#ifndef IL2X_UNHANDLED_EXCEPTION_EXIT_CODE
#define IL2X_UNHANDLED_EXCEPTION_EXIT_CODE 255
#endif

IL2X_THREAD_LOCAL il2x_exception_frame* il2x_exception_frame_top = 0;
IL2X_THREAD_LOCAL il2x_object* il2x_exception_current = 0;

/*
 * Collectors do not look into thread local storage, so this is not what keeps the object alive: the core
 * library holds the object of the main thread in a static field, and the entry function of every other
 * thread holds its object on the stack for as long as the thread runs.
 */
static IL2X_THREAD_LOCAL il2x_object* il2x_thread_object = 0;

il2x_object* il2x_thread_get_object(void)
{
	return il2x_thread_object;
}

void il2x_thread_set_object(il2x_object* thread)
{
	il2x_thread_object = thread;
}

/* ---- startup ---- */

#if defined(IL2X_THREADS)
void il2x_thread_shutdown(void); /* il2x_thread.c, which is part of every program that starts threads */
#endif

void il2x_runtime_init(void)
{
	il2x_gc_init();
}

void il2x_runtime_shutdown(void)
{
#if defined(IL2X_THREADS)
	il2x_thread_shutdown();
#endif
	il2x_gc_shutdown();
}

/* ---- locks ---- */

#if defined(IL2X_THREADS)
#if defined(_WIN32)

/* Declared here instead of including <windows.h>, see il2x_time.c. Slim locks need Windows Vista or later. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void __stdcall AcquireSRWLockExclusive(void* lock);
__declspec(dllimport) void __stdcall ReleaseSRWLockExclusive(void* lock);
__declspec(dllimport) int __stdcall SleepConditionVariableSRW(void* condition, void* lock, unsigned long milliseconds, unsigned long flags);
__declspec(dllimport) void __stdcall WakeAllConditionVariable(void* condition);
#endif

void il2x_mutex_lock(il2x_mutex* mutex)
{
	AcquireSRWLockExclusive((void*)mutex);
}

void il2x_mutex_unlock(il2x_mutex* mutex)
{
	ReleaseSRWLockExclusive((void*)mutex);
}

il2x_bool il2x_condition_wait(il2x_condition* condition, il2x_mutex* mutex, il2x_i32 timeoutMilliseconds)
{
	/* 0xFFFFFFFF is INFINITE */
	unsigned long timeout = timeoutMilliseconds < 0 ? 0xFFFFFFFFUL : (unsigned long)timeoutMilliseconds;
	return (il2x_bool)(SleepConditionVariableSRW((void*)condition, (void*)mutex, timeout, 0) != 0);
}

void il2x_condition_notify_all(il2x_condition* condition)
{
	WakeAllConditionVariable((void*)condition);
}

#else

#include <time.h>
#include <errno.h>

void il2x_mutex_lock(il2x_mutex* mutex)
{
	pthread_mutex_lock(&mutex->state);
}

void il2x_mutex_unlock(il2x_mutex* mutex)
{
	pthread_mutex_unlock(&mutex->state);
}

il2x_bool il2x_condition_wait(il2x_condition* condition, il2x_mutex* mutex, il2x_i32 timeoutMilliseconds)
{
	struct timespec end;

	if (timeoutMilliseconds < 0 || clock_gettime(CLOCK_REALTIME, &end) != 0)
	{
		pthread_cond_wait(&condition->state, &mutex->state);
		return 1;
	}

	end.tv_sec += (time_t)(timeoutMilliseconds / 1000);
	end.tv_nsec += (long)(timeoutMilliseconds % 1000) * 1000000L;
	if (end.tv_nsec >= 1000000000L)
	{
		end.tv_sec += 1;
		end.tv_nsec -= 1000000000L;
	}
	return (il2x_bool)(pthread_cond_timedwait(&condition->state, &mutex->state, &end) != ETIMEDOUT);
}

void il2x_condition_notify_all(il2x_condition* condition)
{
	pthread_cond_broadcast(&condition->state);
}

#endif
#endif

/* ---- static constructors ---- */

#if defined(IL2X_THREADS)

/*
 * A static constructor runs once, on the first thread that needs the type. Other threads that need the type
 * wait until it has finished, with the two exceptions .NET makes as well:
 *
 *   - The thread that runs the constructor needs the type again (a constructor that calls a method of its own
 *     class, two types that need each other): it carries on with what is initialized so far.
 *   - Waiting would never end because the thread running the constructor is itself waiting, directly or through
 *     other threads, for a constructor this thread runs: this thread carries on as well.
 */

typedef struct il2x_static_init_thread il2x_static_init_thread;

/* One static constructor that is running. Lives on the stack of the thread that runs it. */
typedef struct il2x_static_init_record
{
	struct il2x_static_init_record* next;     /* in the list of all running constructors */
	struct il2x_static_init_record* previous; /* constructor the same thread was running when it started this one */
	il2x_static_init_thread* owner;
	il2x_bool* flag;
	il2x_exception_frame* frame;              /* innermost protected region when the constructor started */
} il2x_static_init_record;

struct il2x_static_init_thread
{
	il2x_static_init_record* running; /* innermost constructor this thread runs */
	il2x_static_init_record* waiting; /* constructor of another thread this thread waits for */
};

static IL2X_THREAD_LOCAL il2x_static_init_thread il2x_static_init_self = { 0, 0 };

/* Guards the list and the fields of all records and threads. */
static il2x_mutex il2x_static_init_mutex = IL2X_MUTEX_INIT;
static il2x_condition il2x_static_init_finished = IL2X_CONDITION_INIT;
static il2x_static_init_record* il2x_static_init_running = 0;

#if defined(IL2X_STATIC_INIT_ATOMIC)
#define IL2X_STATIC_INIT_SET(flag) __atomic_store_n(flag, 1, __ATOMIC_RELEASE)
#else
/* either the processor keeps writes in order, or the flag is only read under the lock */
#define IL2X_STATIC_INIT_SET(flag) (*(flag) = 1)
#endif

#if !defined(IL2X_STATIC_INIT_ATOMIC) && !defined(IL2X_STATIC_INIT_ORDERED)
il2x_bool il2x_static_init_done(il2x_bool* flag)
{
	il2x_bool done;
	il2x_mutex_lock(&il2x_static_init_mutex);
	done = *flag;
	il2x_mutex_unlock(&il2x_static_init_mutex);
	return done;
}
#endif

/* Marks the innermost constructor of this thread as done and wakes the threads waiting for it. */
static void il2x_static_init_finish(void)
{
	il2x_static_init_thread* self = &il2x_static_init_self;
	il2x_static_init_record* record = self->running;
	il2x_static_init_record** link;

	il2x_mutex_lock(&il2x_static_init_mutex);
	for (link = &il2x_static_init_running; *link != record; link = &(*link)->next)
	{
	}
	*link = record->next;
	self->running = record->previous;
	IL2X_STATIC_INIT_SET(record->flag);
	il2x_condition_notify_all(&il2x_static_init_finished);
	il2x_mutex_unlock(&il2x_static_init_mutex);
}

void il2x_static_init(il2x_bool* flag, void (*constructor)(void))
{
	il2x_static_init_thread* self = &il2x_static_init_self;
	il2x_static_init_record record;
	il2x_static_init_record* other;
	il2x_static_init_thread* thread;

	il2x_mutex_lock(&il2x_static_init_mutex);
	while (1)
	{
		if (*flag)
		{
			il2x_mutex_unlock(&il2x_static_init_mutex);
			return;
		}

		for (other = il2x_static_init_running; other != 0 && other->flag != flag; other = other->next)
		{
		}
		if (other == 0) break;

		/* follow who waits for whom from the thread that runs the constructor: ending up here means a deadlock */
		for (thread = other->owner; thread != self && thread->waiting != 0; thread = thread->waiting->owner)
		{
		}
		if (thread == self)
		{
			il2x_mutex_unlock(&il2x_static_init_mutex);
			return;
		}

		self->waiting = other;
		il2x_condition_wait(&il2x_static_init_finished, &il2x_static_init_mutex, -1);
		self->waiting = 0;
	}

	record.next = il2x_static_init_running;
	record.previous = self->running;
	record.owner = self;
	record.flag = flag;
	record.frame = il2x_exception_frame_top;
	il2x_static_init_running = &record;
	self->running = &record;
	il2x_mutex_unlock(&il2x_static_init_mutex);

	constructor();
	il2x_static_init_finish();
}

#endif

/* ---- exceptions ---- */

static void il2x_unhandled_exception(il2x_object* exception)
{
#ifndef IL2X_NO_STDIO
	const char* name = exception->type->name;
	fflush(stdout);
	fputs("Unhandled exception. ", stderr);
	fputs(name != 0 ? name : "(type names are stripped)", stderr);
	fputc('\n', stderr);
	fflush(stderr);
#else
	(void)exception;
#endif
	exit(IL2X_UNHANDLED_EXCEPTION_EXIT_CODE);
}

void il2x_throw(il2x_object* exception)
{
	il2x_exception_frame* frame;

	/* throwing null raises NullReferenceException; the helper re-enters il2x_throw and does not return */
	if (exception == 0) il2x_throw_null_reference();

	frame = il2x_exception_frame_top;
	if (frame == 0) il2x_unhandled_exception(exception);

#if defined(IL2X_THREADS)
	/*
	 * Static constructors that started inside the protected region the exception unwinds to are left by it.
	 * Like without threads they count as done, so threads waiting for them carry on.
	 */
	while (il2x_static_init_self.running != 0 && il2x_static_init_self.running->frame == frame) il2x_static_init_finish();
#endif

	il2x_exception_frame_top = frame->previous;
	il2x_exception_current = exception;
	longjmp(frame->context, 1);
}

/* ---- allocation ---- */

void* il2x_allocate(size_t size, int noReferences)
{
	void* memory = noReferences ? il2x_gc_alloc_atomic(size) : il2x_gc_alloc(size);
	if (memory == 0) il2x_throw_out_of_memory();
	return memory;
}

il2x_object* il2x_new_object(const il2x_type* type)
{
	il2x_object* object = (il2x_object*)il2x_allocate(type->size, (type->flags & IL2X_TYPE_NO_REFERENCES) != 0);
	object->type = type;
	return object;
}

il2x_array* il2x_new_array(const il2x_type* arrayType, il2x_native_int length)
{
	il2x_array* array;
	size_t maxLength;

	if (length < 0) il2x_throw_overflow();

	/* lengths are limited to what fits in the header and what can be allocated without overflowing size_t */
	maxLength = ((size_t)-1 - sizeof(il2x_array_header)) / (arrayType->elementSize != 0 ? arrayType->elementSize : 1);
	if (maxLength > 0x7FFFFFFF) maxLength = 0x7FFFFFFF;
	if ((size_t)length > maxLength) il2x_throw_out_of_memory();

	array = (il2x_array*)il2x_allocate(
		sizeof(il2x_array_header) + (size_t)length * arrayType->elementSize,
		(arrayType->flags & IL2X_TYPE_NO_REFERENCES) != 0);
	array->object.type = arrayType;
	array->length = (il2x_i32)length;
	return array;
}

/* ---- type checks ---- */

il2x_object* il2x_is_instance_of_class(il2x_object* object, const il2x_type* type)
{
	const il2x_type* current;
	if (object == 0) return 0;
	for (current = object->type; current != 0; current = current->baseType)
	{
		if (current == type) return object;
	}
	return 0;
}

il2x_object* il2x_is_instance_of_interface(il2x_object* object, const il2x_type* interfaceType)
{
	const il2x_type* type;
	il2x_u32 i;
	if (object == 0) return 0;
	type = object->type;
	for (i = 0; i != type->interfaceCount; ++i)
	{
		if (type->interfaces[i].interfaceType == interfaceType) return object;
	}
	return 0;
}

il2x_object* il2x_is_instance_of_exact(il2x_object* object, const il2x_type* type)
{
	return (object != 0 && object->type == type) ? object : 0;
}

il2x_object* il2x_cast_class(il2x_object* object, const il2x_type* type)
{
	if (object != 0 && il2x_is_instance_of_class(object, type) == 0) il2x_throw_invalid_cast();
	return object;
}

il2x_object* il2x_cast_interface(il2x_object* object, const il2x_type* interfaceType)
{
	if (object != 0 && il2x_is_instance_of_interface(object, interfaceType) == 0) il2x_throw_invalid_cast();
	return object;
}

il2x_object* il2x_cast_exact(il2x_object* object, const il2x_type* type)
{
	if (object != 0 && object->type != type) il2x_throw_invalid_cast();
	return object;
}

il2x_object* il2x_unbox(il2x_object* object, const il2x_type* type)
{
	if (object == 0) il2x_throw_null_reference();
	if (object->type != type) il2x_throw_invalid_cast();
	return object;
}

const il2x_fnptr* il2x_interface_methods(il2x_object* object, const il2x_type* interfaceType)
{
	const il2x_type* type;
	il2x_u32 i;
	if (object == 0) il2x_throw_null_reference();
	type = object->type;
	for (i = 0; i != type->interfaceCount; ++i)
	{
		if (type->interfaces[i].interfaceType == interfaceType) return type->interfaces[i].methods;
	}
	il2x_throw_invalid_cast();
	return 0;
}

/* ---- arithmetic ---- */

/*
 * Division overflow (minimum / -1) throws OverflowException like .NET does.
 * The remainder of that operation is defined as 0 here; .NET leaves it platform dependent.
 */

il2x_i32 il2x_div_i32(il2x_i32 left, il2x_i32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1)
	{
		if (left == (-2147483647 - 1)) il2x_throw_overflow();
		return -left;
	}
	return left / right;
}

il2x_i32 il2x_rem_i32(il2x_i32 left, il2x_i32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1) return 0;
	return left % right;
}

il2x_u32 il2x_div_u32(il2x_u32 left, il2x_u32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left / right;
}

il2x_u32 il2x_rem_u32(il2x_u32 left, il2x_u32 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left % right;
}

il2x_i64 il2x_div_i64(il2x_i64 left, il2x_i64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1)
	{
		if (left == (-IL2X_I64_C(9223372036854775807) - 1)) il2x_throw_overflow();
		return -left;
	}
	return left / right;
}

il2x_i64 il2x_rem_i64(il2x_i64 left, il2x_i64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	if (right == -1) return 0;
	return left % right;
}

il2x_u64 il2x_div_u64(il2x_u64 left, il2x_u64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left / right;
}

il2x_u64 il2x_rem_u64(il2x_u64 left, il2x_u64 right)
{
	if (right == 0) il2x_throw_divide_by_zero();
	return left % right;
}

il2x_f64 il2x_rem_f64(il2x_f64 left, il2x_f64 right)
{
	return fmod(left, right);
}

/* volatile keeps compilers from folding (and rejecting) the divisions by zero */
static volatile il2x_f64 il2x_f64_zero = 0.0;

il2x_f64 il2x_f64_nan(void)
{
	return il2x_f64_zero / il2x_f64_zero;
}

il2x_f64 il2x_f64_infinity(void)
{
	return 1.0 / il2x_f64_zero;
}

/* memcpy is the one way of reinterpreting a value that is valid C for every compiler and aliasing rule */

il2x_i64 il2x_f64_to_bits(il2x_f64 value)
{
	il2x_i64 bits;
	memcpy(&bits, &value, sizeof(bits));
	return bits;
}

il2x_f64 il2x_f64_from_bits(il2x_i64 bits)
{
	il2x_f64 value;
	memcpy(&value, &bits, sizeof(value));
	return value;
}

il2x_i32 il2x_f32_to_bits(il2x_f32 value)
{
	il2x_i32 bits;
	memcpy(&bits, &value, sizeof(bits));
	return bits;
}

il2x_f32 il2x_f32_from_bits(il2x_i32 bits)
{
	il2x_f32 value;
	memcpy(&value, &bits, sizeof(value));
	return value;
}

/* ---- helpers behind IL2X.Runtime.RuntimeNative ---- */

const char* il2x_object_type_name(il2x_object* object)
{
	const char* name = object->type->name;
	return name != 0 ? name : "";
}

il2x_i32 il2x_object_hash_code(il2x_object* object)
{
	/* objects never move, so the address identifies the object; the low alignment bits carry no information */
	size_t address = (size_t)object;
	return (il2x_i32)((address >> 3) ^ (address >> 19));
}

il2x_bool il2x_array_copy(il2x_array* source, il2x_i32 sourceIndex, il2x_array* destination, il2x_i32 destinationIndex, il2x_i32 length)
{
	size_t elementSize;
	if (source->object.type != destination->object.type) return 0;

	elementSize = source->object.type->elementSize;
	memmove(
		IL2X_ARRAY_DATA(il2x_u8, destination) + (size_t)destinationIndex * elementSize,
		IL2X_ARRAY_DATA(il2x_u8, source) + (size_t)sourceIndex * elementSize,
		(size_t)length * elementSize);
	return 1;
}

il2x_array* il2x_array_clone(il2x_array* array)
{
	il2x_array* clone = il2x_new_array(array->object.type, array->length);
	memcpy(IL2X_ARRAY_DATA(il2x_u8, clone), IL2X_ARRAY_DATA(il2x_u8, array), (size_t)array->length * array->object.type->elementSize);
	return clone;
}

void il2x_array_clear(il2x_array* array, il2x_i32 index, il2x_i32 length)
{
	size_t elementSize = array->object.type->elementSize;
	memset(IL2X_ARRAY_DATA(il2x_u8, array) + (size_t)index * elementSize, 0, (size_t)length * elementSize);
}
