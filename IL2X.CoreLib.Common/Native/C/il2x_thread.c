/*
 * IL2X threads. C89 has no threads, so this file talks to the operating system:
 *
 *   Windows        CreateThread
 *   POSIX systems  pthread_create
 *   Asm.js emu     logical threads + resumable scheduler (IL2X_THREAD_EMULATION)
 *
 * Other platforms add their own block for il2x_thread_create below, together with locks in il2x_runtime.c
 * and thread local storage in il2x_platform.h.
 */
#include "il2x_thread.h"

#if defined(IL2X_THREAD_EMULATION)
#include "il2x_resumable.h"
#include <stdio.h>
#include <stdlib.h>
#endif

/* What a new thread needs to get going. Lives on the stack of the thread that starts it, which waits until done is set. */
typedef struct il2x_thread_start_info
{
	il2x_object* thread;
	void (*run)(il2x_object* thread);
	il2x_bool attached;
	il2x_bool done;
} il2x_thread_start_info;

/* Guards the fields of all Thread objects that are passed to the functions of this file, and the counter. */
static il2x_mutex il2x_thread_mutex = IL2X_MUTEX_INIT;

/* Notified when a thread has started, has finished or stopped being a foreground thread. */
static il2x_condition il2x_thread_changed = IL2X_CONDITION_INIT;

/* Number of running threads that keep the program alive, not counting the main thread. */
static il2x_i32 il2x_thread_foreground_count = 0;

#if !defined(IL2X_THREAD_EMULATION)
/*
 * Runs a started thread below its stack marker. Until info->done the Thread object is kept alive by the
 * starting thread, which waits with info (and so info->thread) on its own stack; after that by the local
 * of il2x_thread_main. The start function and its argument are fields of the Thread object.
 */
static void il2x_thread_main(il2x_thread_start_info* info, const volatile void* stack_marker)
{
	/*
	 * From here on the collector finds the references on the stack of this thread. This copy of the reference
	 * to the Thread object is the one that keeps the object alive while the thread runs.
	 */
#if defined(IL2X_GC_STRESS_ATTACH_RACE) || defined(IL2X_GC_STRESS_ATTACH_RACE_OLD)
	/* Proof hook: land attach during an in-flight STW (see il2x_gc_stress_wait_for_stw). */
	il2x_gc_stress_wait_for_stw();
#endif
	il2x_bool attached = il2x_gc_thread_attach_below(stack_marker);
	il2x_object* thread = info->thread;
	void (*run)(il2x_object*) = info->run;
#if defined(IL2X_GC_ENTRY_FRAME_CHECK)
	volatile char entry_local = 0;
	if (attached) il2x_gc_stress_check_entry_frame(&entry_local);
#endif

	il2x_thread_set_object(thread);

	il2x_mutex_lock(&il2x_thread_mutex);
	info->attached = attached;
	info->done = 1;
	il2x_condition_notify_all(&il2x_thread_changed);
	il2x_mutex_unlock(&il2x_thread_mutex);

	/* info is gone now: the starting thread carries on */
	if (!attached) return;

	run(thread);
	il2x_thread_set_object(0);
#if defined(IL2X_THREAD_STATICS)
	il2x_thread_statics_release();
#endif
	il2x_gc_thread_detach();
}

/*
 * First function of every thread but the main one. Holds no managed reference; the marker is the stack end
 * the collector may use. il2x_thread_main is reached through a volatile function pointer, so it is never
 * inlined here and all of its frame and those below lie below the marker.
 */
static void il2x_thread_outer(il2x_thread_start_info* info)
{
	typedef void (*il2x_thread_main_fn)(il2x_thread_start_info*, const volatile void*);
	static volatile il2x_thread_main_fn main_fn = il2x_thread_main;
	volatile char stack_marker = 0;
	(*main_fn)(info, &stack_marker);
}

#endif /* !IL2X_THREAD_EMULATION */

/* ---- the operating system ---- */

#if defined(_WIN32)

/* Declared here instead of including <windows.h>, see il2x_time.c. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall CreateThread(void* attributes, size_t stackSize, unsigned long (__stdcall *start)(void*), void* parameter, unsigned long flags, unsigned long* id);
__declspec(dllimport) int __stdcall CloseHandle(void* handle);
#endif

static unsigned long __stdcall il2x_thread_entry(void* parameter)
{
	il2x_thread_outer((il2x_thread_start_info*)parameter);
	return 0;
}

static il2x_bool il2x_thread_create(il2x_thread_start_info* info, il2x_i32 stackSize)
{
	/* 0x00010000 is STACK_SIZE_PARAM_IS_A_RESERVATION: the size is the room for the stack, not what is committed up front */
	void* handle = CreateThread(0, stackSize > 0 ? (size_t)stackSize : 0, il2x_thread_entry, info, stackSize > 0 ? 0x00010000UL : 0UL, 0);
	if (handle == 0) return 0;

	/* nothing waits for the thread through its handle */
	CloseHandle(handle);
	return 1;
}

#elif defined(IL2X_THREAD_EMULATION)

/* Logical threads are created in il2x_thread_start; no OS create. */
static il2x_bool il2x_thread_create(il2x_thread_start_info* info, il2x_i32 stackSize)
{
	(void)info;
	(void)stackSize;
	return 0;
}

#else

/* Stacks are at least this large by default, as on Windows; some C libraries default to much less. */
#define IL2X_THREAD_MIN_DEFAULT_STACK ((size_t)1024 * 1024)

static void* il2x_thread_entry(void* parameter)
{
	il2x_thread_outer((il2x_thread_start_info*)parameter);
	return 0;
}

static il2x_bool il2x_thread_create(il2x_thread_start_info* info, il2x_i32 stackSize)
{
	pthread_attr_t attributes;
	pthread_t id;
	size_t size = 0;
	int result;

	if (pthread_attr_init(&attributes) != 0) return 0;

	/* nothing waits for the thread through its id */
	pthread_attr_setdetachstate(&attributes, PTHREAD_CREATE_DETACHED);

	if (stackSize > 0) size = (size_t)stackSize;
#if defined(__native_client__)
	/*
	 * NaCl newlib defaults to 512 KiB. Forcing 1 MiB after Boehm has mapped its heap can make
	 * pthread_create fail under sel_ldr (OutOfMemoryException in managed Thread.Start).
	 */
	else size = 0;
#elif defined(__EMSCRIPTEN__) && !defined(__EMSCRIPTEN_PTHREADS__)
	/* asm.js / single-threaded Wasm: no pthread_attr_getstacksize in the link. */
	else size = IL2X_THREAD_MIN_DEFAULT_STACK;
#else
	else if (pthread_attr_getstacksize(&attributes, &size) != 0 || size >= IL2X_THREAD_MIN_DEFAULT_STACK) size = 0;
	else size = IL2X_THREAD_MIN_DEFAULT_STACK;
#endif

	/* sizes the system does not accept leave its default in place */
	if (size != 0) pthread_attr_setstacksize(&attributes, size);

	result = pthread_create(&id, &attributes, il2x_thread_entry, info);
	pthread_attr_destroy(&attributes);
	return (il2x_bool)(result == 0);
}

#endif

/* ---- the state of threads ---- */

#if defined(IL2X_THREAD_EMULATION)

il2x_i32 il2x_thread_start(il2x_object* thread, il2x_fnptr run, il2x_i32 stackSize, il2x_bool* started, il2x_bool* background)
{
	il2x_resumable_thread* starter;
	il2x_resumable_thread* worker;
	size_t cap;

	il2x_resumable_init();
	il2x_mutex_lock(&il2x_thread_mutex);
	if (*started)
	{
		il2x_mutex_unlock(&il2x_thread_mutex);
		return IL2X_THREAD_START_AGAIN;
	}
	*started = 1;
	if (!*background) ++il2x_thread_foreground_count;
	il2x_mutex_unlock(&il2x_thread_mutex);

	cap = stackSize > 0 ? (size_t)stackSize : IL2X_RESUMABLE_DEFAULT_STACK;
	worker = il2x_emulation_thread_create(cap);
	if (worker == 0)
	{
		il2x_mutex_lock(&il2x_thread_mutex);
		*started = 0;
		if (!*background) --il2x_thread_foreground_count;
		il2x_condition_notify_all(&il2x_thread_changed);
		il2x_mutex_unlock(&il2x_thread_mutex);
		return IL2X_THREAD_START_FAILED;
	}

	starter = il2x_resumable_current();
	il2x_emulation_switch(worker);
	/*
	 * The entry frame below holds the Thread object, but Run roots it only when it first runs.
	 * A starter that drops the object (ThreadPool, a thread started at the end of Main) would
	 * let a collection in between free it.
	 */
	il2x_gc_emulation_retain(thread);
	/* Managed-entry stub for Thread.Run only pushes the resumable frame. */
	il2x_emulation_set_bootstrap(1);
	((void (*)(il2x_object*))run)(thread);
	il2x_emulation_set_bootstrap(0);
	il2x_thread_set_object(thread);
	worker->thread_object = thread;
	worker->background_flag = background;
	worker->is_background = *background ? 1 : 0;
	worker->alive = 1;
	il2x_emulation_enqueue(worker);
	il2x_emulation_switch(starter);
	return IL2X_THREAD_START_OK;
}

void il2x_thread_finish(il2x_bool* finished, il2x_bool* background)
{
	il2x_resumable_thread* self = il2x_resumable_current();
#if defined(IL2X_THREAD_STATICS)
	/* before the thread counts as finished: what its thread static fields hold is free once Join returns */
	il2x_thread_statics_release();
#endif
	il2x_mutex_lock(&il2x_thread_mutex);
	*finished = 1;
	if (!*background) --il2x_thread_foreground_count;
	if (self != 0)
	{
		self->is_background = 1; /* finished threads do not keep the process */
		self->background_flag = 0;
	}
	il2x_condition_notify_all(&il2x_thread_changed);
	il2x_mutex_unlock(&il2x_thread_mutex);
	il2x_emulation_wake_join(finished);
}

il2x_bool il2x_thread_join(il2x_bool* finished, il2x_i32 timeoutMilliseconds)
{
	il2x_resumable_thread* t;

	if (*finished) return 1;
	if (timeoutMilliseconds == 0) return 0;

	t = il2x_resumable_current();
	/* Timed Join: deadline wake sets join_timer_expired so we do not re-park. */
	if (t != 0 && t->join_timer_expired)
	{
		t->join_timer_expired = 0;
		return *finished;
	}

	/* Park; emit re-enters this call after the scheduler wakes the waiter. */
	if (il2x_emulation_park_join(finished, timeoutMilliseconds))
		return 0;
	return *finished;
}

il2x_bool il2x_thread_is_alive(il2x_bool* started, il2x_bool* finished)
{
	il2x_bool result;
	il2x_mutex_lock(&il2x_thread_mutex);
	result = (il2x_bool)(*started && !*finished);
	il2x_mutex_unlock(&il2x_thread_mutex);
	return result;
}

void il2x_thread_set_background(il2x_bool* background, il2x_bool* started, il2x_bool* finished, il2x_bool value)
{
	il2x_mutex_lock(&il2x_thread_mutex);
	if ((*background != 0) != (value != 0))
	{
		*background = (il2x_bool)(value != 0);
		if (*started && !*finished)
		{
			il2x_thread_foreground_count += value ? -1 : 1;
			il2x_condition_notify_all(&il2x_thread_changed);
		}
	}
	il2x_mutex_unlock(&il2x_thread_mutex);
	/*
	 * Update the logical thread that owns this Thread._background field — not the caller.
	 * IsBackground is often set from main / a pool starter before or after Start.
	 */
	if (*started && !*finished)
		il2x_emulation_set_thread_background(background, value ? 1 : 0);
}

void il2x_thread_shutdown(void)
{
	/*
	 * Wait until no alive worker logical thread is still foreground. Main is excluded
	 * (same as native il2x_thread_foreground_count). Prefer per-thread / managed
	 * IsBackground over the counter alone: a missed Finish would leave the counter
	 * high while only background Sleep loops remain.
	 *
	 * scheduler_run returns once only background work remains (see resumable.c), so a
	 * permanent background Sleep loop cannot pin us here forever.
	 */
	while (il2x_emulation_any_foreground_alive() || il2x_thread_foreground_count > 0)
	{
		/*
		 * Counter and per-thread flags can disagree briefly. Either side saying
		 * "no foreground keepers" is enough to stop waiting: a permanent
		 * background Sleep must not pin process exit when the counter is already 0
		 * (Threading's infinite Sleep(10) after Main), and a missed Finish that
		 * left the counter high is cleared when every alive worker is background.
		 */
		if (!il2x_emulation_any_foreground_alive())
		{
			il2x_thread_foreground_count = 0;
			break;
		}
		if (il2x_thread_foreground_count <= 0)
			break;
		il2x_emulation_scheduler_run();
		if (!il2x_emulation_any_foreground_alive())
		{
			il2x_thread_foreground_count = 0;
			break;
		}
		if (il2x_thread_foreground_count <= 0)
			break;
		if (il2x_emulation_any_timer_waiters())
		{
			il2x_emulation_idle_until_deadline();
			il2x_emulation_wake_due_timers();
			continue;
		}
		if (!il2x_emulation_any_ready())
		{
			fputs("IL2X: deadlock waiting for foreground threads\n", stderr);
			exit(1);
		}
	}
}

#else /* !IL2X_THREAD_EMULATION */

il2x_i32 il2x_thread_start(il2x_object* thread, il2x_fnptr run, il2x_i32 stackSize, il2x_bool* started, il2x_bool* background)
{
	il2x_thread_start_info info;
	il2x_bool created;

	/* from here on the thread counts as running: il2x_thread_set_background keeps the counter right */
	il2x_mutex_lock(&il2x_thread_mutex);
	if (*started)
	{
		il2x_mutex_unlock(&il2x_thread_mutex);
		return IL2X_THREAD_START_AGAIN;
	}
	*started = 1;
	if (!*background) ++il2x_thread_foreground_count;
	il2x_mutex_unlock(&il2x_thread_mutex);

	info.thread = thread;
	info.run = (void (*)(il2x_object*))run;
	info.attached = 0;
	info.done = 0;
	created = il2x_thread_create(&info, stackSize);

	il2x_mutex_lock(&il2x_thread_mutex);
	if (created)
	{
		while (!info.done) il2x_condition_wait(&il2x_thread_changed, &il2x_thread_mutex, -1);
		created = info.attached;
	}
	if (!created)
	{
		/* the thread never ran: it can be started again, and it does not keep the program alive */
		*started = 0;
		if (!*background) --il2x_thread_foreground_count;
		il2x_condition_notify_all(&il2x_thread_changed);
	}
	il2x_mutex_unlock(&il2x_thread_mutex);

	return created ? IL2X_THREAD_START_OK : IL2X_THREAD_START_FAILED;
}

void il2x_thread_finish(il2x_bool* finished, il2x_bool* background)
{
#if defined(IL2X_THREAD_STATICS)
	/* before the thread counts as finished: what its thread static fields hold is free once Join returns */
	il2x_thread_statics_release();
#endif
	il2x_mutex_lock(&il2x_thread_mutex);
	*finished = 1;
	if (!*background) --il2x_thread_foreground_count;
	il2x_condition_notify_all(&il2x_thread_changed);
	il2x_mutex_unlock(&il2x_thread_mutex);
}

il2x_bool il2x_thread_join(il2x_bool* finished, il2x_i32 timeoutMilliseconds)
{
	il2x_bool result;

	il2x_mutex_lock(&il2x_thread_mutex);
	if (timeoutMilliseconds < 0)
	{
		while (!*finished) il2x_condition_wait(&il2x_thread_changed, &il2x_thread_mutex, -1);
	}
	else if (!*finished && timeoutMilliseconds != 0)
	{
		il2x_condition_wait(&il2x_thread_changed, &il2x_thread_mutex, timeoutMilliseconds);
	}
	result = *finished;
	il2x_mutex_unlock(&il2x_thread_mutex);
	return result;
}

il2x_bool il2x_thread_is_alive(il2x_bool* started, il2x_bool* finished)
{
	il2x_bool result;

	il2x_mutex_lock(&il2x_thread_mutex);
	result = (il2x_bool)(*started && !*finished);
	il2x_mutex_unlock(&il2x_thread_mutex);
	return result;
}

void il2x_thread_set_background(il2x_bool* background, il2x_bool* started, il2x_bool* finished, il2x_bool value)
{
	il2x_mutex_lock(&il2x_thread_mutex);
	if ((*background != 0) != (value != 0))
	{
		*background = (il2x_bool)(value != 0);
		if (*started && !*finished)
		{
			il2x_thread_foreground_count += value ? -1 : 1;
			il2x_condition_notify_all(&il2x_thread_changed);
		}
	}
	il2x_mutex_unlock(&il2x_thread_mutex);
}

void il2x_thread_shutdown(void)
{
	il2x_mutex_lock(&il2x_thread_mutex);
	while (il2x_thread_foreground_count > 0) il2x_condition_wait(&il2x_thread_changed, &il2x_thread_mutex, -1);
	il2x_mutex_unlock(&il2x_thread_mutex);
}

#endif /* !IL2X_THREAD_EMULATION */
