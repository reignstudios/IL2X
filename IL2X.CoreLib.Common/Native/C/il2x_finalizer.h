/*
 * IL2X finalizers: who runs the finalizers the collector has found due (il2x_gc.h), and when.
 *
 * Only a program that creates objects of a class with a finalizer has any of this: the compiler builds it
 * with IL2X_FINALIZERS. In every other program the functions the core library calls from code that is in
 * every program (GC.Collect, GC.SuppressFinalize, ...) are nothing at all.
 *
 * An object of such a class (IL2X_TYPE_FINALIZABLE) is created with its finalizer still to run
 * (il2x_new_object). Who runs the finalizers is set once, before Main, by the core library:
 *
 *   - il2x_finalizers_on_thread, in a program that can start threads: a thread of the core library, which
 *     is started the first time a finalizer is due and woken through the counter 'wake' (il2x_sync.h) every
 *     time after that. The thread takes the objects with il2x_finalizers_next and says with
 *     il2x_finalizers_idle that it found none; it waits for the counter when that returns true.
 *   - il2x_finalizers_on_main_thread, in a program that cannot: the runtime calls 'run' on the main thread,
 *     which runs the finalizers that are due. That happens before an object with a finalizer is created
 *     and after a collection the program asked for (il2x_collect), both unless the thread holds a lock,
 *     and in il2x_finalizers_busy, where the program waits for them and gets them run inside a lock too
 *     ('run' is told which it is). It never happens while a finalizer is running. An exception that leaves
 *     a finalizer ends the program, like an unhandled one.
 *
 * il2x_finalizers_busy is what GC.WaitForPendingFinalizers waits for: whether a finalizer is due or
 * running that the calling thread can wait for. Every time that may have changed a counter is raised, so a
 * thread waits with il2x_sync_any_wait.
 */
#ifndef IL2X_FINALIZER_H
#define IL2X_FINALIZER_H

#include "il2x_runtime.h"

#if defined(IL2X_FINALIZERS)

void il2x_finalizers_on_main_thread(il2x_fnptr run);
void il2x_finalizers_on_thread(il2x_object* thread, il2x_fnptr run, il2x_bool* started, il2x_bool* background, il2x_i32* wake);
il2x_object* il2x_finalizers_next(void);
il2x_bool il2x_finalizers_idle(void);
il2x_bool il2x_finalizers_busy(void);

/* GC.SuppressFinalize and GC.ReRegisterForFinalize: nothing for an object of a class without a finalizer. */
void il2x_finalizer_suppress(il2x_object* object);
void il2x_finalizer_register(il2x_object* object);

/* GC.Collect: a collection, after which the finalizers it found are run or their thread is told. */
void il2x_collect(void);

#else

#define il2x_finalizers_busy() ((il2x_bool)0)
#define il2x_finalizer_suppress(object) ((void)(object))
#define il2x_finalizer_register(object) ((void)(object))
#define il2x_collect() il2x_gc_collect()

#endif

#endif
