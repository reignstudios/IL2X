/*
 * IL2X finalizers. See il2x_finalizer.h.
 */
#include "il2x_finalizer.h"

#if defined(IL2X_FINALIZERS)

#include "il2x_sync.h"
#if defined(IL2X_THREADS)
#include "il2x_thread.h"
#endif

/* Raised whenever il2x_finalizers_busy may have become false. */
static il2x_i32 il2x_finalizers_done = 0;

/* ---- on the main thread ---- */

static void (*il2x_finalizers_run)(il2x_bool) = 0;
static il2x_bool il2x_finalizers_running = 0;

void il2x_finalizers_on_main_thread(il2x_fnptr run)
{
	il2x_finalizers_run = (void (*)(il2x_bool))run;
}

/* asked: the program waits for its finalizers here (il2x_finalizers_busy), so they run inside a lock too */
static void il2x_finalizers_run_on_main_thread(il2x_bool asked)
{
	il2x_exception_frame* frames;

	if (il2x_finalizers_running || !il2x_thread_is_main() || !il2x_gc_finalizer_pending()) return;

	/* no handler of the code that is interrupted here is one for an exception of a finalizer */
	il2x_finalizers_running = 1;
	frames = il2x_exception_frame_top;
	il2x_exception_frame_top = 0;
	il2x_finalizers_run(asked);
	il2x_exception_frame_top = frames;
	il2x_finalizers_running = 0;
}

/* ---- on a thread of their own ---- */

#if defined(IL2X_THREADS)

static il2x_mutex il2x_finalizers_mutex = IL2X_MUTEX_INIT;
static il2x_object* il2x_finalizers_thread = 0; /* kept alive by the core library */
static il2x_fnptr il2x_finalizers_thread_run = 0;
static il2x_bool* il2x_finalizers_thread_started = 0;
static il2x_bool* il2x_finalizers_thread_background = 0;
static il2x_i32* il2x_finalizers_thread_wake = 0;
static il2x_bool il2x_finalizers_working = 0; /* the thread may be running a finalizer; guarded by the mutex */

void il2x_finalizers_on_thread(il2x_object* thread, il2x_fnptr run, il2x_bool* started, il2x_bool* background, il2x_i32* wake)
{
	il2x_finalizers_thread_run = run;
	il2x_finalizers_thread_started = started;
	il2x_finalizers_thread_background = background;
	il2x_finalizers_thread_wake = wake;
	il2x_finalizers_thread = thread;
}

void il2x_finalizers_wake(void)
{
	if (il2x_finalizers_thread == 0) return;
	il2x_gc_finalizers_due = 0;

	/* two threads may get here at once: the thread is only started by one of them */
	if (!*il2x_finalizers_thread_started)
	{
		il2x_thread_start(il2x_finalizers_thread, il2x_finalizers_thread_run, 0, il2x_finalizers_thread_started, il2x_finalizers_thread_background);
	}
	il2x_sync_count_set(il2x_finalizers_thread_wake, 1);
}

il2x_object* il2x_finalizers_next(void)
{
	il2x_object* object;

	/* before the object leaves the queue, so that a thread that waits never sees neither */
	il2x_mutex_lock(&il2x_finalizers_mutex);
	il2x_finalizers_working = 1;
	il2x_mutex_unlock(&il2x_finalizers_mutex);

	object = (il2x_object*)il2x_gc_finalizer_take();
	return object;
}

il2x_bool il2x_finalizers_idle(void)
{
	il2x_mutex_lock(&il2x_finalizers_mutex);
	il2x_finalizers_working = 0;
	il2x_mutex_unlock(&il2x_finalizers_mutex);

	/* the threads that wait look again; one that finds more to do for this thread wakes it */
	il2x_sync_count_set(&il2x_finalizers_done, 1);
	return (il2x_bool)!il2x_gc_finalizer_pending();
}

#endif

/* ---- both ---- */

static void il2x_finalizers_see_to(il2x_bool asked)
{
	if (il2x_finalizers_run != 0) il2x_finalizers_run_on_main_thread(asked);
#if defined(IL2X_THREADS)
	else if (il2x_gc_finalizers_due) il2x_finalizers_wake();
#endif
}

void il2x_finalizers_poll(void)
{
	il2x_finalizers_see_to(0);
}

il2x_bool il2x_finalizers_busy(void)
{
	il2x_finalizers_see_to(1);
#if defined(IL2X_THREADS)
	if (il2x_finalizers_thread != 0 && il2x_thread_get_object() != il2x_finalizers_thread)
	{
		il2x_bool working;
		il2x_mutex_lock(&il2x_finalizers_mutex);
		working = il2x_finalizers_working;
		il2x_mutex_unlock(&il2x_finalizers_mutex);
		if (working) return 1;
		if (!il2x_gc_finalizer_pending()) return 0;

		/* due and its thread is idle: that is a collection nobody has told the thread about yet */
		il2x_finalizers_wake();
		return 1;
	}
#endif
	return 0;
}

void il2x_finalizer_suppress(il2x_object* object)
{
	if ((object->type->flags & IL2X_TYPE_FINALIZABLE) != 0) il2x_gc_finalizer_remove(object);
}

void il2x_finalizer_register(il2x_object* object)
{
	if ((object->type->flags & IL2X_TYPE_FINALIZABLE) != 0) il2x_gc_finalizer_add(object);
}

void il2x_collect(void)
{
	il2x_gc_collect();
	il2x_finalizers_poll();
}

#endif
