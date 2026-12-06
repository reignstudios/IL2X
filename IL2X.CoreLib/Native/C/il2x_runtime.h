/*
 * IL2X runtime: object model, exception handling and helpers used by generated C code.
 */
#ifndef IL2X_RUNTIME_H
#define IL2X_RUNTIME_H

#include "il2x_platform.h"
#include "il2x_gc.h"

#include <setjmp.h>
#include <string.h>

/* ---- object model ---- */

typedef struct il2x_type il2x_type;

/* Untyped function pointer; cast back to the real signature before calling. */
typedef void (*il2x_fnptr)(void);

/* Header every managed object starts with. */
typedef struct il2x_object
{
	const il2x_type* type;
} il2x_object;

/* Methods a type provides for one of the interfaces it implements. */
typedef struct il2x_interface_map
{
	const il2x_type* interfaceType;
	const il2x_fnptr* methods;
} il2x_interface_map;

#define IL2X_TYPE_NO_REFERENCES 0x1 /* instances never hold references to managed objects */
#define IL2X_TYPE_VALUE_TYPE    0x2
#define IL2X_TYPE_INTERFACE     0x4
#define IL2X_TYPE_ARRAY         0x8

/* Runtime description of a managed type. Instances are constant data emitted by the compiler. */
struct il2x_type
{
	const il2x_type* baseType;
	const il2x_type* elementType;          /* arrays only */
	const char* name;                      /* full name in UTF-8, or 0 when names are stripped */
	il2x_u32 size;                         /* allocation size of an instance (boxed size for value types) */
	il2x_u32 elementSize;                  /* arrays only */
	il2x_u32 flags;
	il2x_u32 interfaceCount;
	const il2x_interface_map* interfaces;  /* every implemented interface, inherited ones included */
	const il2x_fnptr* vtable;
};

/* Single dimensional zero based array. The elements follow the header. */
typedef struct il2x_array
{
	il2x_object object;
	il2x_i32 length;
} il2x_array;

/* Pads the array header so elements of any type are correctly aligned behind it. */
typedef union il2x_array_header
{
	il2x_array array;
	il2x_i64 alignInteger;
	double alignDouble;
	void* alignPointer;
	il2x_fnptr alignFunction;
} il2x_array_header;

#define IL2X_ARRAY_DATA(elementType, array) ((elementType*)((il2x_u8*)(array) + sizeof(il2x_array_header)))

/* ---- checks (operands are evaluated more than once, the compiler only passes side effect free operands) ---- */

#define IL2X_NULL_CHECK(pointer) ((pointer) != 0 ? (pointer) : (il2x_throw_null_reference(), (pointer)))

#define IL2X_ARRAY_INDEX_CHECK(array, index) \
	((il2x_native_uint)(index) < (il2x_native_uint)(array)->length ? (index) : (il2x_throw_index_out_of_range(), (index)))

/* Null check of the array followed by the index check, in the order .NET performs them. */
#define IL2X_ARRAY_NULL_INDEX_CHECK(array, index) \
	((array) != 0 ? IL2X_ARRAY_INDEX_CHECK(array, index) : (il2x_throw_null_reference(), (index)))

/* Type description of an object, and its virtual method table. */
#define IL2X_OBJECT_TYPE(object) (((il2x_object*)(object))->type)
#define IL2X_VTABLE(object) (IL2X_OBJECT_TYPE(object)->vtable)

/* ---- exceptions ---- */

/* One frame per active protected region. Frames are linked from the innermost region outwards. */
typedef struct il2x_exception_frame
{
	struct il2x_exception_frame* previous;
	jmp_buf context;
} il2x_exception_frame;

/* Every thread has its own chain of frames. */
extern IL2X_THREAD_LOCAL il2x_exception_frame* il2x_exception_frame_top;

/* The exception being dispatched; valid when a setjmp of an exception frame returns non zero. */
extern IL2X_THREAD_LOCAL il2x_object* il2x_exception_current;

#define IL2X_EXCEPTION_FRAME_PUSH(frame) ((frame).previous = il2x_exception_frame_top, il2x_exception_frame_top = &(frame))
#define IL2X_EXCEPTION_FRAME_POP(frame) (il2x_exception_frame_top = (frame).previous)

/* Unwinds to the innermost exception frame, which is popped. Ends the program when there is none. */
IL2X_NORETURN void il2x_throw(il2x_object* exception);

/*
 * Managed throw helpers (IL2X.Runtime.ThrowHelper in IL2X.CoreLib). They never return, and saying so matters
 * for the code around every check: a C compiler that expects them to return keeps values in memory across the
 * call that could stay in registers (all vector registers, for one).
 */
IL2X_NORETURN void il2x_throw_null_reference(void);
IL2X_NORETURN void il2x_throw_index_out_of_range(void);
IL2X_NORETURN void il2x_throw_invalid_cast(void);
IL2X_NORETURN void il2x_throw_divide_by_zero(void);
IL2X_NORETURN void il2x_throw_overflow(void);
IL2X_NORETURN void il2x_throw_out_of_memory(void);

/* ---- startup ---- */

void il2x_runtime_init(void);
void il2x_runtime_shutdown(void);

/* ---- static constructors ---- */

/*
 * Generated code keeps one flag per type with a static constructor and tests it before the type is used:
 *
 *     if (!IL2X_STATIC_INIT_DONE(flag)) run();     with     void run(void) { IL2X_STATIC_INIT(flag, constructor); }
 *
 * Without threads the flag is set before the constructor runs, so a constructor that needs its own type again
 * carries on with what is initialized so far, like in .NET. With threads il2x_static_init also makes sure that
 * the constructor runs once and that other threads wait until it has finished; there the flag is only set when
 * the constructor is done.
 */
#if !defined(IL2X_THREADS)
#define IL2X_STATIC_INIT_DONE(flag) (flag)
#define IL2X_STATIC_INIT(flag, constructor) ((flag) = 1, constructor())
#else
void il2x_static_init(il2x_bool* flag, void (*constructor)(void));
#define IL2X_STATIC_INIT(flag, constructor) il2x_static_init(&(flag), constructor)

/* What the constructor wrote has to be visible to a thread that sees the flag set. */
#if defined(IL2X_GNU_EXTENSIONS) && (defined(__clang__) || __GNUC__ > 4 || (__GNUC__ == 4 && __GNUC_MINOR__ >= 7))
#define IL2X_STATIC_INIT_ATOMIC 1
#define IL2X_STATIC_INIT_DONE(flag) __atomic_load_n(&(flag), __ATOMIC_ACQUIRE)
#elif defined(IL2X_COMPILER_MSVC) && (defined(_M_IX86) || defined(_M_X64))
/* these processors never reorder reads with other reads, or writes with other writes */
#define IL2X_STATIC_INIT_ORDERED 1
#define IL2X_STATIC_INIT_DONE(flag) (flag)
#else
/* reads the flag under the lock it is written under: correct everywhere, and slow */
il2x_bool il2x_static_init_done(il2x_bool* flag);
#define IL2X_STATIC_INIT_DONE(flag) il2x_static_init_done(&(flag))
#endif
#endif

/* ---- threads ---- */

/* The System.Threading.Thread object of the running thread; 0 until the core library has created it. */
il2x_object* il2x_thread_get_object(void);
void il2x_thread_set_object(il2x_object* thread);

#if defined(IL2X_THREADS)

/*
 * Locks and conditions the runtime itself is built on. Variables with static storage are initialized with
 * IL2X_MUTEX_INIT and IL2X_CONDITION_INIT and never destroyed. A mutex cannot be locked twice by one thread.
 */
#if defined(_WIN32)
typedef struct il2x_mutex { void* state; } il2x_mutex;         /* a slim reader/writer lock */
typedef struct il2x_condition { void* state; } il2x_condition; /* a condition variable */
#define IL2X_MUTEX_INIT { 0 }
#define IL2X_CONDITION_INIT { 0 }
#else
#include <pthread.h>
typedef struct il2x_mutex { pthread_mutex_t state; } il2x_mutex;
typedef struct il2x_condition { pthread_cond_t state; } il2x_condition;
#define IL2X_MUTEX_INIT { PTHREAD_MUTEX_INITIALIZER }
#define IL2X_CONDITION_INIT { PTHREAD_COND_INITIALIZER }
#endif

void il2x_mutex_lock(il2x_mutex* mutex);
void il2x_mutex_unlock(il2x_mutex* mutex);

/*
 * Releases the mutex, waits until the condition is notified and takes the mutex again. Waits can end without
 * a notification, so callers test what they are waiting for in a loop. A negative timeout waits without limit;
 * the result is 0 when the time ran out.
 */
il2x_bool il2x_condition_wait(il2x_condition* condition, il2x_mutex* mutex, il2x_i32 timeoutMilliseconds);
void il2x_condition_notify_all(il2x_condition* condition);

#endif

/* ---- allocation ---- */

/* Allocates zeroed GC memory; throws OutOfMemoryException on failure. */
void* il2x_allocate(size_t size, int noReferences);

il2x_object* il2x_new_object(const il2x_type* type);
il2x_array* il2x_new_array(const il2x_type* arrayType, il2x_native_int length);

/* ---- type checks: the is_instance functions return the object or 0, the cast functions throw InvalidCastException ---- */

il2x_object* il2x_is_instance_of_class(il2x_object* object, const il2x_type* type);
il2x_object* il2x_is_instance_of_interface(il2x_object* object, const il2x_type* interfaceType);
il2x_object* il2x_is_instance_of_exact(il2x_object* object, const il2x_type* type);

il2x_object* il2x_cast_class(il2x_object* object, const il2x_type* type);
il2x_object* il2x_cast_interface(il2x_object* object, const il2x_type* interfaceType);
il2x_object* il2x_cast_exact(il2x_object* object, const il2x_type* type);

/* Checks that object is a boxed value of exactly the given type: NullReferenceException or InvalidCastException otherwise. */
il2x_object* il2x_unbox(il2x_object* object, const il2x_type* type);

/* Method table object provides for the interface; object must implement it. */
const il2x_fnptr* il2x_interface_methods(il2x_object* object, const il2x_type* interfaceType);

/* ---- arithmetic with managed semantics ---- */

il2x_i32 il2x_div_i32(il2x_i32 left, il2x_i32 right);
il2x_i32 il2x_rem_i32(il2x_i32 left, il2x_i32 right);
il2x_u32 il2x_div_u32(il2x_u32 left, il2x_u32 right);
il2x_u32 il2x_rem_u32(il2x_u32 left, il2x_u32 right);
il2x_i64 il2x_div_i64(il2x_i64 left, il2x_i64 right);
il2x_i64 il2x_rem_i64(il2x_i64 left, il2x_i64 right);
il2x_u64 il2x_div_u64(il2x_u64 left, il2x_u64 right);
il2x_u64 il2x_rem_u64(il2x_u64 left, il2x_u64 right);
il2x_f64 il2x_rem_f64(il2x_f64 left, il2x_f64 right);

/* C89 has no portable constants for these. */
il2x_f64 il2x_f64_nan(void);
il2x_f64 il2x_f64_infinity(void);

/* The IEEE 754 bit pattern of a floating point value and back (System.BitConverter). */
il2x_i64 il2x_f64_to_bits(il2x_f64 value);
il2x_f64 il2x_f64_from_bits(il2x_i64 bits);
il2x_i32 il2x_f32_to_bits(il2x_f32 value);
il2x_f32 il2x_f32_from_bits(il2x_i32 bits);

/* ---- helpers behind IL2X.Runtime.RuntimeNative ---- */

const char* il2x_object_type_name(il2x_object* object);
il2x_i32 il2x_object_hash_code(il2x_object* object);
il2x_bool il2x_array_copy(il2x_array* source, il2x_i32 sourceIndex, il2x_array* destination, il2x_i32 destinationIndex, il2x_i32 length);
il2x_array* il2x_array_clone(il2x_array* array);
void il2x_array_clear(il2x_array* array, il2x_i32 index, il2x_i32 length);

#endif
