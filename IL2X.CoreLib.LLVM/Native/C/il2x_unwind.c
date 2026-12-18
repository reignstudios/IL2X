#include "il2x_unwind.h"

#include <stdlib.h>

/*
 * The code of an exception of IL2X: what the Microsoft compilers use for exceptions of a language (0xE0
 * and three letters, here "ILX"). A handler of the program only takes exceptions with this code; an
 * access violation or an exception of C++ passes through it.
 */
#define IL2X_UNWIND_CODE 0xE0494C58UL

/* EXCEPTION_NONCONTINUABLE: no handler may say that the program goes on behind the throw */
#define IL2X_UNWIND_NONCONTINUABLE 1UL

/* Declared here instead of including <windows.h>, see il2x_time.c. The layouts are those of Win64. */
typedef struct il2x_unwind_record
{
	unsigned long code;
	unsigned long flags;
	struct il2x_unwind_record* record;
	void* address;
	unsigned long count;
	il2x_native_uint information[15];
} il2x_unwind_record;

typedef struct il2x_unwind_pointers
{
	il2x_unwind_record* record;
	void* context;
} il2x_unwind_pointers;

typedef char il2x_unwind_record_layout[offsetof(il2x_unwind_record, information) == 32 && sizeof(unsigned long) == 4 ? 1 : -1];

#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void __stdcall RaiseException(unsigned long code, unsigned long flags, unsigned long count, const il2x_native_uint* arguments);
#endif

volatile il2x_bool il2x_unwind_handlers_run = 1;

/* the exception a static constructor threw, until il2x_static_init has returned (il2x_unwind_keep) */
static IL2X_THREAD_LOCAL il2x_object* il2x_unwind_kept = 0;

void il2x_unwind_throw(il2x_object* exception)
{
	il2x_native_uint arguments[1];

	/* the helper throws the NullReferenceException and does not return */
	if (exception == 0) il2x_throw_null_reference();

#if defined(IL2X_PORTABLE_GC)
	/* the object stays alive whatever the code that runs on the way to the handler does with the stack */
	il2x_gc_set_thrown(exception);
#endif
	arguments[0] = (il2x_native_uint)exception;
	RaiseException(IL2X_UNWIND_CODE, IL2X_UNWIND_NONCONTINUABLE, 1, arguments);
	abort();
}

/* the object of an exception of IL2X, or null for any other exception of the system */
static il2x_object* il2x_unwind_object(void* information)
{
	il2x_unwind_record* record = ((il2x_unwind_pointers*)information)->record;
	if (record->code != IL2X_UNWIND_CODE || record->count != 1) return 0;
	return (il2x_object*)record->information[0];
}

/*
 * The catch takes the exception. The handler reads it here when the stack is unwound; the finally blocks
 * that run before that put back what they found here (the code generated for them does).
 */
static int il2x_unwind_take(il2x_object* exception)
{
	il2x_exception_current = exception;
	return 1;
}

int il2x_unwind_catch_all(void* information, void* frame)
{
	il2x_object* exception = il2x_unwind_object(information);
	(void)frame;
	return exception != 0 ? il2x_unwind_take(exception) : 0;
}

int il2x_unwind_catch_class(void* information, const il2x_type* type)
{
	il2x_object* exception = il2x_unwind_object(information);
	return exception != 0 && il2x_is_instance_of_class(exception, type) != 0 ? il2x_unwind_take(exception) : 0;
}

int il2x_unwind_catch_interface(void* information, const il2x_type* type)
{
	il2x_object* exception = il2x_unwind_object(information);
	return exception != 0 && il2x_is_instance_of_interface(exception, type) != 0 ? il2x_unwind_take(exception) : 0;
}

il2x_object* il2x_unwind_caught(void)
{
	il2x_object* exception = il2x_exception_current;
	/* what il2x_throw does before it jumps: the functions the exception left no longer retain anything */
	il2x_gc_unwind_shadow(0);
	return exception;
}

void il2x_unwind_unhandled(void)
{
	il2x_object* exception = il2x_unwind_caught();
	/* without a frame to jump to, il2x_throw reports the exception and ends the program */
	il2x_exception_frame_top = 0;
	il2x_throw(exception);
}

void il2x_unwind_keep(void)
{
	il2x_object* exception = il2x_unwind_caught();
	il2x_unwind_kept = exception;
#if defined(IL2X_PORTABLE_GC)
	/* nothing on the stack refers to the object while il2x_static_init finishes */
	il2x_gc_set_thrown(exception);
#endif
}

void il2x_unwind_throw_kept(void)
{
	il2x_object* exception = il2x_unwind_kept;
	if (exception == 0) return;
	il2x_unwind_kept = 0;
	il2x_unwind_throw(exception);
}
