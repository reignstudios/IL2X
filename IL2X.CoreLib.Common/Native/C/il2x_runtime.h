/*
 * IL2X runtime: object model, exception handling and helpers used by generated C code.
 */
#ifndef IL2X_RUNTIME_H
#define IL2X_RUNTIME_H

#include "il2x_platform.h"
#include "il2x_gc.h"
#if defined(IL2X_PORTABLE_GC)
#include "il2x_gc_portable.h"
#endif

#include <setjmp.h>
#include <string.h>

/* ---- object model ---- */

/* once: C89 has no second typedef of a name, and both headers need this one */
#ifndef IL2X_TYPE_DECLARED
#define IL2X_TYPE_DECLARED
typedef struct il2x_type il2x_type;
#endif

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
#define IL2X_TYPE_ENUM          0x10
#define IL2X_TYPE_ABSTRACT      0x20
#define IL2X_TYPE_GENERIC       0x40 /* an instantiation of a generic type */
#define IL2X_TYPE_PRIMITIVE     0x80 /* bool, char, the integers and floating point numbers of fixed and native size */
#define IL2X_TYPE_NULLABLE      0x100 /* a System.Nullable<T>; elementType is T */
#define IL2X_TYPE_REFLECTABLE   0x200 /* info is the first member of an il2x_type_reflection */
#define IL2X_TYPE_SEALED        0x400 /* no type can derive from it; only set in programs that ask (System.Type.IsSealed) */
#define IL2X_TYPE_GENERIC_DEFINITION 0x800 /* a generic type without type arguments (typeof(List<>)), see il2x_generic.h; elementSize is the number of its type parameters */
#define IL2X_TYPE_CREATED       0x1000 /* the program has objects of the type; only set in programs that ask (RuntimeHelpers.GetUninitializedObject) */
#define IL2X_TYPE_FINALIZABLE   0x2000 /* a class with a finalizer: its objects are created with their finalizer still to run */
#define IL2X_TYPE_DYNAMIC       0x4000 /* a class whose objects say which interfaces they can be used through, or an interface they can be used through that way (il2x_dynamic_cast.h) */
#define IL2X_TYPE_DYNAMIC_IMPLEMENTATION 0x8000 /* an interface with the code that runs for such an object: methods for the interfaces it extends, and for itself as vtable */

/*
 * Bits 16 to 23 of the flags of a type are the index of the assembly that defined it (il2x_assembly.h).
 * Only set in programs that use System.Reflection.Assembly; 0 everywhere else.
 */
#define IL2X_TYPE_ASSEMBLY_SHIFT 16
#define IL2X_TYPE_ASSEMBLY_MASK  0x00FF0000UL
#define IL2X_TYPE_ASSEMBLY(type) (((type)->flags & IL2X_TYPE_ASSEMBLY_MASK) >> IL2X_TYPE_ASSEMBLY_SHIFT)

#define IL2X_ENUM_FLAGS    0x1 /* the enum has the [Flags] attribute */
#define IL2X_ENUM_UNSIGNED 0x2 /* the underlying type is unsigned */

#define IL2X_FIELD_PUBLIC   0x1
#define IL2X_FIELD_PRIVATE  0x2
#define IL2X_FIELD_INITONLY 0x4  /* readonly */
#define IL2X_FIELD_STATIC   0x8
#define IL2X_FIELD_LITERAL  0x10 /* const */

/* A field a type declares, for programs that list fields (System.Type.GetFields). */
typedef struct il2x_field
{
	const char* name;                      /* UTF-8, or 0 when names are stripped */
	const il2x_type* type;                 /* 0 for types without a runtime description (pointers) */
	il2x_u32 flags;                        /* IL2X_FIELD constants */
} il2x_field;

/*
 * What reflection (System.Type, System.Enum) needs to know about a type beyond its runtime description.
 * Only emitted for programs that create System.Type objects, and only for value types, types with a GUID,
 * delegate types with a factory, in programs that list fields, types with fields, and types whose static
 * constructor the program can run by reflection.
 */
typedef struct il2x_type_info
{
	il2x_u32 valueSize;                    /* size of a value outside of a box; 0 for reference types */
	il2x_u32 valueOffset;                  /* where the value starts in its box */
	il2x_u32 enumCount;                    /* enums: the named members in declaration order */
	const char* const* enumNames;
	const il2x_i64* enumValues;            /* sign extended, zero extended for unsigned underlying types */
	il2x_u32 enumFlags;                    /* IL2X_ENUM constants */
	const char* guid;                      /* text of the GuidAttribute, or 0 */
	il2x_fnptr delegateFactory;            /* delegate types: 'D* (void* function)', a delegate that calls a native function; 0 when there is none */
	il2x_u32 fieldCount;                   /* the fields the type declares, in declaration order; only in programs that list fields */
	const il2x_field* fields;
	il2x_fnptr initializer;                /* 'void (void)': runs the static constructor if it has not run yet; 0 when there is none */
} il2x_type_info;

/*
 * What a program that was published with reflectable assemblies or types (--reflect) keeps of such a type.
 * The info of a type with IL2X_TYPE_REFLECTABLE is the first member of one of these.
 */
typedef struct il2x_type_reflection
{
	il2x_type_info info;
	il2x_fnptr activator;                  /* 'object (object[] args, bool nonPublic)': creates an object with the constructor that takes the arguments */
} il2x_type_reflection;

/* Runtime description of a managed type. Instances are constant data emitted by the compiler. */
struct il2x_type
{
	const il2x_type* baseType;
	const il2x_type* elementType;          /* of an array; the T of a System.Nullable<T>; the underlying type of an enum */
	const char* name;                      /* full name in UTF-8, or 0 when names are stripped */
	il2x_u32 size;                         /* allocation size of an instance (boxed size for value types) */
	il2x_u32 elementSize;                  /* of an array; the number of type parameters of a generic type definition */
	il2x_u32 flags;
	il2x_u32 interfaceCount;
	const il2x_interface_map* interfaces;  /* every implemented interface, inherited ones included; then, behind an entry without a type, those the type can be used through by variance */
	const il2x_fnptr* vtable;
	const il2x_type_info* info;            /* 0 when the program does not need it */
	/*
	 * PortableGC only (zeroed for other collectors): precise managed-reference offsets.
	 * For classes/arrays-as-objects: offsets from the object start. For value types: offsets within the
	 * unboxed value; gc_box_offset is offsetof(Boxed, value) when scanning a boxed instance.
	 * For array types: offsets within one element (mark walks each element).
	 */
	il2x_u32 gc_ref_count;
	const il2x_u32* gc_ref_offsets;
	il2x_u32 gc_box_offset;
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

/*
 * Multi-dimensional arrays (T[,], see il2x_mdarray.h) are arrays as well: the same header, where length is the
 * number of all elements, but the lengths of the dimensions lie between the header and the elements. What is
 * common to both kinds is in the description of the array type: its size is the offset of the first element
 * and the bits IL2X_TYPE_RANK_MASK of its flags hold the number of dimensions (0 for T[]).
 */
#define IL2X_TYPE_RANK_SHIFT 24
#define IL2X_TYPE_RANK_MASK  0xFF000000UL

/* The first element of an array of either kind as il2x_u8*; the array must not be null. */
#define IL2X_ARRAY_ELEMENTS(array) ((il2x_u8*)(array) + ((const il2x_array*)(array))->object.type->size)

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
	void* gc_shadow; /* PortableGC shadow-stack top at setjmp; other backends leave 0 */
	/* The method's try-locals struct (its struct locals and parameters that a handler can observe), or unset.
	   Publishing its address through the frame chain makes that memory escaped: the compiler has to store
	   current values before every call and reload them after setjmp returns, without volatile. */
	void* locals;
} il2x_exception_frame;

/* Every thread has its own chain of frames. */
extern IL2X_THREAD_LOCAL il2x_exception_frame* il2x_exception_frame_top;

/* The exception being dispatched; valid when a setjmp of an exception frame returns non zero. */
extern IL2X_THREAD_LOCAL il2x_object* il2x_exception_current;

#define IL2X_EXCEPTION_FRAME_PUSH(frame) ((frame).previous = il2x_exception_frame_top, (frame).gc_shadow = il2x_gc_shadow_checkpoint(), il2x_exception_frame_top = &(frame))
#define IL2X_EXCEPTION_FRAME_POP(frame) (il2x_exception_frame_top = (frame).previous)

#if defined(IL2X_SETJMP_PER_CALL)
/*
 * One setjmp for each call of a function, whatever number of protected regions it has and however often it
 * enters them (asm.js). The fastcomp compiler has no setjmp of its own: a function that calls setjmp keeps a
 * table with an entry for every setjmp it has run, which it searches from the start and which grows until the
 * function returns, and after every call that can throw it writes a jump to every setjmp call of the function
 * together with the copies of the variables each of those jumps needs. A region entered n times in one call
 * costs n * n / 2 steps that way, and a function with several regions grows with calls x regions.
 *
 * So a function runs setjmp once, when it starts, for a context of its own, and a frame is armed by copying
 * that context into it. Every frame of the call then unwinds to the same place, and il2x_throw says which
 * frame it unwound to. Copying a jmp_buf is good for Emscripten, whose jmp_buf holds the number of a setjmp
 * and no stack or register contents.
 */
extern IL2X_THREAD_LOCAL il2x_exception_frame* il2x_exception_frame_landed;
#define IL2X_EXCEPTION_FRAME_ARM(frame, call_context) ((void)memcpy((frame).context, (call_context), sizeof(jmp_buf)))
#endif

/* Unwinds to the innermost exception frame, which is popped. Ends the program when there is none. */
IL2X_NORETURN void il2x_throw(il2x_object* exception);

/*
 * A call from native code into the program: a delegate that was turned into a function pointer, or an
 * [UnmanagedCallersOnly] method. The function native code calls holds no managed references; it calls
 * il2x_callback_enter, then the function that does the work, then il2x_callback_leave, with a frame of its
 * own stack (IL2X.Runtime.CallbackFrame in generated code, which is at least as large).
 *
 * Between the two the thread runs compiled code as far as the collector is concerned (il2x_gc_callback_enter).
 *
 * The exception frames of the code that called out to native code are out of reach for that time: an
 * exception that nothing inside the call catches ends the program as an unhandled one, as in .NET Native
 * AOT. It is not passed on to the handlers of that code, because the native functions in between cannot
 * be unwound: jumping over them leaves their work half done, and over a callback of Windows (a window
 * procedure) it ends the process without a word. (.NET with its JIT passes it on, on Windows only, where
 * the system unwinds native functions.)
 */
typedef struct il2x_callback_frame
{
	il2x_exception_frame* exception_frame;
	il2x_gc_callback gc;
} il2x_callback_frame;

void il2x_callback_enter(void* frame);
void il2x_callback_leave(void* frame);

/*
 * The message an exception was created with as UTF-16 text, or 0 when it has none. The generated program sets
 * the function at startup; the report of an unhandled exception shows the message behind the type name.
 * Deviation from .NET: it is the text given to the constructor, not what the Message property returns (no
 * managed code runs for the report), and there is no stack trace.
 */
typedef const il2x_char* (*il2x_exception_message_function)(il2x_object* exception, il2x_i32* length);
extern il2x_exception_message_function il2x_exception_message;

/*
 * Managed throw helpers (IL2X.Runtime.ThrowHelper in IL2X.CoreLib.C). They never return, and saying so matters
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
 *     if (!IL2X_STATIC_INIT_DONE(flag)) run();
 *     void run(void) { IL2X_STATIC_INIT(flag, failure, constructor, name); }
 *
 * Without threads the flag is set before the constructor runs, so a constructor that needs its own type again
 * carries on with what is initialized so far, like in .NET. With threads il2x_static_init also makes sure that
 * the constructor runs once and that other threads wait until it has finished; there the flag is only set when
 * the constructor is done.
 *
 * A constructor that ends with an exception has failed, and the type with it: 'failure', a variable of the
 * type, then holds the TypeInitializationException every access to the type throws from there on, and the
 * flag stays unset. 'name' is the name of the type for that exception, or 0.
 *
 * il2x_static_init returns 0, or the exception to throw when the constructor has failed, at this access or at
 * an earlier one. Where exceptions are thrown with il2x_throw it does not return from the access that fails:
 * il2x_throw, on its way out of the constructor, marks the type as failed and goes on with the
 * TypeInitializationException. Code that throws in another way (the LLVM target) catches what the constructor
 * throws in the function it passes as 'constructor', and calls il2x_static_init_failed there.
 */
il2x_object* il2x_static_init(il2x_bool* flag, il2x_object** failure, void (*constructor)(void), const char* name);
#define IL2X_STATIC_INIT(flag, failure, constructor, name) \
	do \
	{ \
		il2x_object* il2x_static_init_result = il2x_static_init(&(flag), &(failure), constructor, name); \
		if (il2x_static_init_result != 0) il2x_throw(il2x_static_init_result); \
	} while (0)

/*
 * The innermost static constructor this thread runs has ended with an exception: the type has failed, and
 * 'exception' is what accesses to it throw from here on.
 */
void il2x_static_init_failed(il2x_object* exception);

/*
 * The exception for a type whose static constructor has thrown 'exception': a TypeInitializationException
 * with the name of the type ('name', UTF-8, or 0) and 'exception' inside it. A function of the core library
 * (IL2X.Runtime.ThrowHelper).
 */
il2x_object* il2x_static_init_failure(void* name, il2x_object* exception);

#if !defined(IL2X_THREADS)
#define IL2X_STATIC_INIT_DONE(flag) (flag)
#else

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
/* The running thread is the one that called il2x_runtime_init. Always true in a program without threads. */
#if defined(IL2X_THREADS)
il2x_bool il2x_thread_is_main(void);
#else
#define il2x_thread_is_main() ((il2x_bool)1)
#endif
void il2x_thread_set_object(il2x_object* thread);

/*
 * Thread static fields ([ThreadStatic]).
 *
 * All thread static fields of a program lie in one block of memory per thread, each at an offset that
 * il2x_thread_static_add hands out when the program starts (the generated startup code calls it once per
 * field, before any other code of the program runs). A thread gets its block, zeroed, the first time it
 * touches such a field, and the block is released when the thread ends. The collector takes every word of
 * a block for a possible reference (il2x_gc_alloc_roots).
 *
 * il2x_thread_static(offset) is the address of the field at that offset for the running thread; generated
 * code reads and writes the field through it. A field is aligned to 16 bytes when it is that large, to 8
 * otherwise.
 *
 * Only a program that has such fields is built with IL2X_THREAD_STATICS; any other has none of this.
 *
 * A thread that native code started and that was called on keeps its block until the program ends.
 */
#if defined(IL2X_THREAD_STATICS)
extern IL2X_THREAD_LOCAL char* il2x_thread_statics;
size_t il2x_thread_static_add(size_t size);
char* il2x_thread_statics_create(void);
void il2x_thread_statics_release(void);
#define il2x_thread_static(offset) ((il2x_thread_statics != 0 ? il2x_thread_statics : il2x_thread_statics_create()) + (offset))
#endif

#if defined(IL2X_THREADS)

/*
 * Locks and conditions the runtime itself is built on. Variables with static storage are initialized with
 * IL2X_MUTEX_INIT and IL2X_CONDITION_INIT and never destroyed. A mutex cannot be locked twice by one thread.
 */
#if defined(_WIN32) && IL2X_WINDOWS_HAS(0x0601)
typedef struct il2x_mutex { void* state; } il2x_mutex;         /* a slim reader/writer lock */
typedef struct il2x_condition { void* state; } il2x_condition; /* a condition variable */
#define IL2X_MUTEX_INIT { 0 }
#define IL2X_CONDITION_INIT { 0 }
#elif defined(_WIN32)
/*
 * Windows XP and Vista have no slim lock that can be tried (TryAcquireSRWLockExclusive is of Windows 7), and
 * Windows XP has none at all: the lock is a critical section there. It has no value a variable with static
 * storage can start with, so it is made when the lock is first taken (ready: 0 not made, 1 being made,
 * 2 made). The members of section are those of CRITICAL_SECTION, which the runtime does not include.
 */
typedef struct il2x_mutex
{
	il2x_i32 ready;
	struct { void* debug; long lock_count; long recursion_count; void* owner; void* semaphore; size_t spin_count; } section;
} il2x_mutex;
/* Vista: a condition variable. Windows XP: the threads that wait, see il2x_runtime.c. */
typedef struct il2x_condition { void* state; } il2x_condition;
#define IL2X_MUTEX_INIT { 0 }
#define IL2X_CONDITION_INIT { 0 }
#elif defined(IL2X_THREAD_EMULATION)
/* Asm.js: one OS thread; locks are no-ops until cooperative waits replace them. */
typedef struct il2x_mutex { int unused; } il2x_mutex;
typedef struct il2x_condition { int unused; } il2x_condition;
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
 * Raw mutex: same representation as il2x_mutex, but lock/unlock never enter a GC blocking region or safepoint.
 * Use only for GC-internal locks that no mutator may hold across a safepoint (e.g. the PortableGC heap lock).
 * Holding a raw mutex across a safepoint is a bug; parking (blocking_leave) while holding one deadlocks STW.
 */
typedef il2x_mutex il2x_raw_mutex;
#define IL2X_RAW_MUTEX_INIT IL2X_MUTEX_INIT
void il2x_raw_mutex_lock(il2x_raw_mutex* mutex);
void il2x_raw_mutex_unlock(il2x_raw_mutex* mutex);
/* Returns non-zero when the lock was taken. */
int il2x_raw_mutex_try_lock(il2x_raw_mutex* mutex);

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

/*
 * Finalizers (il2x_finalizer.h), in a program that has them. il2x_new_object calls the first before it
 * creates an object with a finalizer, and il2x_allocate the second when a collection has found finalizers
 * to run.
 */
#if defined(IL2X_FINALIZERS)
void il2x_finalizers_poll(void);
#if defined(IL2X_THREADS)
void il2x_finalizers_wake(void);
#endif
#endif

/* ---- type checks: the is_instance functions return the object or 0, the cast functions throw InvalidCastException ---- */

il2x_object* il2x_is_instance_of_class(il2x_object* object, const il2x_type* type);
il2x_object* il2x_is_instance_of_interface(il2x_object* object, const il2x_type* interfaceType);
il2x_object* il2x_is_instance_of_exact(il2x_object* object, const il2x_type* type);

/* An array type of references: the object is an array of it, or of something its elements are (array covariance). */
il2x_object* il2x_is_instance_of_array(il2x_object* object, const il2x_type* arrayType);
il2x_object* il2x_cast_array(il2x_object* object, const il2x_type* arrayType);

/*
 * Whether everything of 'type' is a 'target': the same type, a base class, an interface it implements or,
 * for arrays of references, an array of something the elements are (array covariance).
 */
il2x_bool il2x_type_is_a(const il2x_type* type, const il2x_type* target);

il2x_object* il2x_cast_class(il2x_object* object, const il2x_type* type);
il2x_object* il2x_cast_interface(il2x_object* object, const il2x_type* interfaceType);
il2x_object* il2x_cast_exact(il2x_object* object, const il2x_type* type);

/* Checks that object is a boxed value of exactly the given type: NullReferenceException or InvalidCastException otherwise. */
il2x_object* il2x_unbox(il2x_object* object, const il2x_type* type);

/* Method table object provides for the interface; object must implement it. */
const il2x_fnptr* il2x_interface_methods(il2x_object* object, const il2x_type* interfaceType);

/*
 * In a program with objects that say when a call runs what implements an interface for them
 * (il2x_dynamic_cast.h): one method of that table, for a call through an interface such an object can be
 * used through. Throws EntryPointNotFoundException when what the object names has no body for the method.
 */
#if defined(IL2X_DYNAMIC_CASTS)
il2x_fnptr il2x_dynamic_cast_method(il2x_object* object, const il2x_type* interfaceType, il2x_u32 slot);
#endif

/*
 * ---- memory on the stack (localloc, 'stackalloc') ----
 * Lives until the function returns. Not part of C89, but every supported compiler has it; a compiler without
 * gets memory of the garbage collector instead, which the collector releases some time after the function returned.
 */
#if defined(IL2X_GNU_EXTENSIONS)
#define IL2X_STACK_ALLOC(size) __builtin_alloca(size)
#elif defined(IL2X_COMPILER_MSVC)
#include <malloc.h>
#define IL2X_STACK_ALLOC(size) _alloca(size)
#else
#define IL2X_STACK_ALLOC(size) il2x_allocate((size), 0)
#endif

/* The size is evaluated twice; the compiler only passes side effect free operands. */
#define IL2X_STACK_ALLOC_ZEROED(size) memset(IL2X_STACK_ALLOC(size), 0, (size))

/* ---- arithmetic with managed semantics ---- */

/* Checked arithmetic: OverflowException when the result does not fit the type. */
il2x_i32 il2x_add_ovf_i32(il2x_i32 left, il2x_i32 right);
il2x_i32 il2x_sub_ovf_i32(il2x_i32 left, il2x_i32 right);
il2x_i32 il2x_mul_ovf_i32(il2x_i32 left, il2x_i32 right);
il2x_u32 il2x_add_ovf_u32(il2x_u32 left, il2x_u32 right);
il2x_u32 il2x_sub_ovf_u32(il2x_u32 left, il2x_u32 right);
il2x_u32 il2x_mul_ovf_u32(il2x_u32 left, il2x_u32 right);
il2x_i64 il2x_add_ovf_i64(il2x_i64 left, il2x_i64 right);
il2x_i64 il2x_sub_ovf_i64(il2x_i64 left, il2x_i64 right);
il2x_i64 il2x_mul_ovf_i64(il2x_i64 left, il2x_i64 right);
il2x_u64 il2x_add_ovf_u64(il2x_u64 left, il2x_u64 right);
il2x_u64 il2x_sub_ovf_u64(il2x_u64 left, il2x_u64 right);
il2x_u64 il2x_mul_ovf_u64(il2x_u64 left, il2x_u64 right);
il2x_native_int il2x_add_ovf_native_int(il2x_native_int left, il2x_native_int right);
il2x_native_int il2x_sub_ovf_native_int(il2x_native_int left, il2x_native_int right);
il2x_native_int il2x_mul_ovf_native_int(il2x_native_int left, il2x_native_int right);
il2x_native_uint il2x_add_ovf_native_uint(il2x_native_uint left, il2x_native_uint right);
il2x_native_uint il2x_sub_ovf_native_uint(il2x_native_uint left, il2x_native_uint right);
il2x_native_uint il2x_mul_ovf_native_uint(il2x_native_uint left, il2x_native_uint right);

/*
 * Checked conversions: return the value when it fits the integer type named by the range (after truncating
 * a floating point value towards zero) and throw OverflowException otherwise. The caller casts the result.
 */
#define IL2X_CONV_I1 0
#define IL2X_CONV_U1 1
#define IL2X_CONV_I2 2
#define IL2X_CONV_U2 3
#define IL2X_CONV_I4 4
#define IL2X_CONV_U4 5
#define IL2X_CONV_I8 6
#define IL2X_CONV_U8 7
#define IL2X_CONV_I 8
#define IL2X_CONV_U 9
il2x_i64 il2x_conv_ovf_i64(il2x_i64 value, int range);
il2x_u64 il2x_conv_ovf_u64(il2x_u64 value, int range);
il2x_f64 il2x_conv_ovf_f64(il2x_f64 value, int range);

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
il2x_f32 il2x_f32_nan(void);
il2x_f64 il2x_f64_infinity(void);

/* The IEEE 754 bit pattern of a floating point value and back (System.BitConverter). */
il2x_i64 il2x_f64_to_bits(il2x_f64 value);
il2x_f64 il2x_f64_from_bits(il2x_i64 bits);
il2x_i32 il2x_f32_to_bits(il2x_f32 value);
il2x_f32 il2x_f32_from_bits(il2x_i32 bits);

/* ---- helpers behind IL2X.Runtime.RuntimeNative ---- */

const char* il2x_object_type_name(il2x_object* object);
il2x_i32 il2x_object_hash_code(il2x_object* object);
il2x_object* il2x_object_clone(il2x_object* object);
const il2x_type* il2x_object_type(il2x_object* object);

/*
 * GC.KeepAlive: uses the reference in a way no C compiler can remove, so it stays in a register or on the
 * stack, where a collector that scans those finds it, until this call.
 */
void il2x_keep_alive(il2x_object* object);
il2x_bool il2x_array_copy(il2x_array* source, il2x_i32 sourceIndex, il2x_array* destination, il2x_i32 destinationIndex, il2x_i32 length);
il2x_array* il2x_array_clone(il2x_array* array);
void il2x_array_clear(il2x_array* array, il2x_i32 index, il2x_i32 length);

#endif
