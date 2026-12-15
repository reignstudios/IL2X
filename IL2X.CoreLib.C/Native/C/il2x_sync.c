/*
 * IL2X synchronization. See il2x_sync.h.
 *
 * Everything is kept in a table of stripes. What a function works on (the object of a monitor, the address
 * of a counter) picks a stripe by its address, and the lock of that stripe guards
 *
 *   - the monitors of the objects of the stripe that are in use,
 *   - the counters of the stripe, which live in managed objects,
 *   - the queue of the threads that wait for one of them.
 *
 * Addresses can be keys because objects never move: none of the supported collectors compacts the heap. A
 * moving collector would have to rehash the table (or monitors would have to move into the object header).
 *
 * A thread that waits is blocked in the operating system on a condition of its own (SleepConditionVariableSRW,
 * pthread_cond_wait), exactly like a thread in il2x_thread_join, and does not keep the collector from doing
 * its work: collectors that stop the world do so from outside. The Boehm collector suspends the thread
 * (SuspendThread on Windows; a signal on POSIX systems, which may end the wait early, hence the loops around
 * every wait) and scans its stack like the stack of any other thread.
 *
 * The locks and conditions are the ones of il2x_runtime.h. C89 has no clock for timeouts, so this file asks
 * the operating system for one:
 *
 *   Windows        QueryPerformanceCounter
 *   POSIX systems  clock_gettime
 *
 * Programs without threads (IL2X_THREADS is not defined) get the same table without locks and without the
 * code that waits.
 */
#include "il2x_sync.h"

/* A power of two. Two things in one stripe only share a lock that is held for a few instructions. */
#define IL2X_SYNC_STRIPES 128

/*
 * The monitor of an object, from the first thread that takes it until nobody holds or wants it any more.
 * Monitors are memory of the collector that the table refers to, so the object of a monitor in use stays
 * alive, and with it the meaning of its address, even when the program has dropped every reference to an
 * object it still holds the monitor of. Unused monitors are kept for the next object of their stripe.
 */
typedef struct il2x_sync_monitor
{
	struct il2x_sync_monitor* next; /* in the list of the monitors of the stripe that are in use, or of the unused ones */
	il2x_object* object;
	il2x_i32 owner;                 /* number of the thread that holds the monitor, 0 when it is free */
	il2x_i32 recursion;             /* how often the owner has taken it */
	il2x_i32 users;                 /* threads that wait to take the monitor or for a pulse */
} il2x_sync_monitor;

/* Precise PortableGC descriptor: only next and object hold managed / heap refs. */
static const il2x_u32 il2x_sync_monitor_gc_refs[] = {
	(il2x_u32)offsetof(il2x_sync_monitor, next),
	(il2x_u32)offsetof(il2x_sync_monitor, object)
};

#if defined(IL2X_THREADS)

#if defined(IL2X_THREAD_EMULATION)
#include "il2x_resumable.h"
#include <stdlib.h>
#include <stdio.h>

/* Cooperative wait phases stored on the logical thread. */
#define IL2X_SYNC_PHASE_NONE 0
#define IL2X_SYNC_PHASE_ENTER 1
#define IL2X_SYNC_PHASE_WAIT_PULSE 2
#define IL2X_SYNC_PHASE_WAIT_REENTER 3
#define IL2X_SYNC_PHASE_COUNT 4
#define IL2X_SYNC_PHASE_ANY 5
#define IL2X_SYNC_PHASE_STATIC_INIT 6
#endif

/* A thread that waits. OS builds: stack. Emulation: heap (survives park/return). */
typedef struct il2x_sync_waiter
{
	struct il2x_sync_waiter* next; /* in the queue of the stripe */
	const void* key;               /* what the thread waits for, see the keys below */
	il2x_i32 take;                 /* counters: what the thread is given from the counter when it is woken */
	il2x_bool woken;
#if defined(IL2X_THREAD_EMULATION)
	il2x_resumable_thread* thread;
#else
	il2x_condition condition;      /* notified when woken is set */
#endif
} il2x_sync_waiter;

/*
 * Keys: the address of a counter, and for a monitor the address of the monitor (threads that wait to take
 * it) or of its recursion field (threads that wait for a pulse).
 */
#define IL2X_MONITOR_ENTER_KEY(monitor) ((const void*)(monitor))
#define IL2X_MONITOR_PULSE_KEY(monitor) ((const void*)&(monitor)->recursion)

#endif

typedef struct il2x_sync_stripe
{
	il2x_sync_monitor* monitors;
	il2x_sync_monitor* unused;
#if defined(IL2X_THREADS)
	il2x_sync_waiter* first; /* the thread that has waited longest */
	il2x_sync_waiter* last;
	il2x_mutex mutex;
#endif
} il2x_sync_stripe;

#if defined(IL2X_THREADS)

/* locks cannot be assumed to be ready for use when they are all zero */
#define IL2X_SYNC_STRIPE_INIT { 0, 0, 0, 0, IL2X_MUTEX_INIT }
#define IL2X_SYNC_STRIPES_2 IL2X_SYNC_STRIPE_INIT, IL2X_SYNC_STRIPE_INIT
#define IL2X_SYNC_STRIPES_8 IL2X_SYNC_STRIPES_2, IL2X_SYNC_STRIPES_2, IL2X_SYNC_STRIPES_2, IL2X_SYNC_STRIPES_2
#define IL2X_SYNC_STRIPES_32 IL2X_SYNC_STRIPES_8, IL2X_SYNC_STRIPES_8, IL2X_SYNC_STRIPES_8, IL2X_SYNC_STRIPES_8

static il2x_sync_stripe il2x_sync_stripes[IL2X_SYNC_STRIPES] =
{
	IL2X_SYNC_STRIPES_32, IL2X_SYNC_STRIPES_32, IL2X_SYNC_STRIPES_32, IL2X_SYNC_STRIPES_32
};

#define IL2X_SYNC_LOCK(stripe) il2x_mutex_lock(&(stripe)->mutex)
#define IL2X_SYNC_UNLOCK(stripe) il2x_mutex_unlock(&(stripe)->mutex)

#else

static il2x_sync_stripe il2x_sync_stripes[IL2X_SYNC_STRIPES];

#define IL2X_SYNC_LOCK(stripe) ((void)(stripe))
#define IL2X_SYNC_UNLOCK(stripe) ((void)(stripe))

#endif

/* The stripes hold the only references to the monitors: collectors that are told where to look learn about them here. */
static il2x_bool il2x_sync_rooted = 0;

static il2x_sync_stripe* il2x_sync_stripe_of(const void* key)
{
	/* the lowest bits are the same for every object, and fields of one object may well share a stripe */
	size_t address = (size_t)key;
	return &il2x_sync_stripes[((address >> 4) ^ (address >> 11) ^ (address >> 18)) & (IL2X_SYNC_STRIPES - 1)];
}

#if defined(IL2X_THREADS)

/*
 * Guards what is not part of a stripe: the numbers of threads, il2x_sync_rooted and the tickets of the
 * threads that wait for one of several counters. Taken after the lock of a stripe, never before.
 */
static il2x_mutex il2x_sync_mutex = IL2X_MUTEX_INIT;

/* ---- threads ---- */

/* Threads are numbered from 1 in the order they first take a monitor. */
#if defined(IL2X_THREAD_EMULATION)
static il2x_i32 il2x_sync_last_thread = 0;

static il2x_i32 il2x_sync_self(void)
{
	il2x_resumable_thread* t = il2x_resumable_current();
	if (t == 0)
	{
		il2x_resumable_init();
		t = il2x_resumable_current();
	}
	if (t != 0 && t->sync_id == 0)
		t->sync_id = ++il2x_sync_last_thread;
	return t != 0 ? t->sync_id : 1;
}
#else
static IL2X_THREAD_LOCAL il2x_i32 il2x_sync_thread = 0;
static il2x_i32 il2x_sync_last_thread = 0;

static il2x_i32 il2x_sync_self(void)
{
	if (il2x_sync_thread == 0)
	{
		il2x_mutex_lock(&il2x_sync_mutex);
		il2x_sync_thread = ++il2x_sync_last_thread;
		il2x_mutex_unlock(&il2x_sync_mutex);
	}
	return il2x_sync_thread;
}
#endif

/* ---- the operating system ---- */

#if defined(_WIN32)

/* Declared here instead of including <windows.h>, see il2x_time.c. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) int __stdcall QueryPerformanceCounter(il2x_i64* count);
__declspec(dllimport) int __stdcall QueryPerformanceFrequency(il2x_i64* frequency);
#endif

/* Microseconds on a clock that never goes backwards. */
static il2x_i64 il2x_sync_clock(void)
{
	il2x_i64 count = 0;
	il2x_i64 frequency = 0;

	QueryPerformanceCounter((void*)&count);
	QueryPerformanceFrequency((void*)&frequency);
	if (frequency <= 0) frequency = 1;
	return count / frequency * 1000000 + count % frequency * 1000000 / frequency;
}

/* conditions of this system are ready for use when they are zero, and hold nothing that would have to be released */
#define IL2X_SYNC_CONDITION_INIT(condition) ((condition)->state = 0)
#define IL2X_SYNC_CONDITION_DESTROY(condition) ((void)0)

#elif defined(IL2X_THREAD_EMULATION)

/* Same clock as Sleep/Join deadlines (emscripten_get_now), in microseconds. */
static il2x_i64 il2x_sync_clock(void)
{
	return il2x_emulation_now_ms() * IL2X_I64_C(1000);
}

#define IL2X_SYNC_CONDITION_INIT(condition) ((void)(condition))
#define IL2X_SYNC_CONDITION_DESTROY(condition) ((void)(condition))

#else

/* il2x_platform.h asks for these declarations (_POSIX_C_SOURCE) when the compiler runs in strict ISO C mode */
#include <time.h>

static il2x_i64 il2x_sync_clock(void)
{
	struct timespec now;
#if defined(CLOCK_MONOTONIC)
	if (clock_gettime(CLOCK_MONOTONIC, &now) != 0)
#endif
	{
		if (clock_gettime(CLOCK_REALTIME, &now) != 0) return 0;
	}
	return (il2x_i64)now.tv_sec * 1000000 + (il2x_i64)(now.tv_nsec / 1000);
}

#define IL2X_SYNC_CONDITION_INIT(condition) ((void)pthread_cond_init(&(condition)->state, 0))
#define IL2X_SYNC_CONDITION_DESTROY(condition) ((void)pthread_cond_destroy(&(condition)->state))

#endif

/* ---- waiting ---- */

/* The reading of the clock at which a wait that starts now is over; -1 for a wait without limit. */
static il2x_i64 il2x_sync_deadline(il2x_i32 timeoutMilliseconds)
{
	return timeoutMilliseconds < 0 ? -1 : il2x_sync_clock() + (il2x_i64)timeoutMilliseconds * 1000;
}

#if defined(IL2X_THREAD_EMULATION)
static void il2x_sync_unlink_waiter(il2x_sync_stripe* stripe, il2x_sync_waiter* waiter)
{
	il2x_sync_waiter** link;
	il2x_sync_waiter* previous = 0;

	for (link = &stripe->first; *link != 0 && *link != waiter; link = &(*link)->next)
		previous = *link;
	if (*link != waiter) return;
	*link = waiter->next;
	if (stripe->last == waiter) stripe->last = previous;
}

static int il2x_sync_waiter_queued(il2x_sync_stripe* stripe, il2x_sync_waiter* waiter)
{
	il2x_sync_waiter* w;
	for (w = stripe->first; w != 0; w = w->next)
		if (w == waiter) return 1;
	return 0;
}

static void il2x_sync_link_waiter(il2x_sync_stripe* stripe, il2x_sync_waiter* waiter)
{
	if (il2x_sync_waiter_queued(stripe, waiter)) return;
	waiter->next = 0;
	if (stripe->last != 0) stripe->last->next = waiter;
	else stripe->first = waiter;
	stripe->last = waiter;
}

static void il2x_sync_free_waiter(il2x_resumable_thread* t, il2x_sync_waiter* waiter)
{
	if (t != 0 && t->sync_waiter == waiter) t->sync_waiter = 0;
	free(waiter);
}
#endif

/*
 * Puts the calling thread at the end of the queue of the stripe and waits until another thread wakes it or
 * the time is over. Called with the lock of the stripe held, which is released while the thread waits. The
 * result tells whether the thread was woken; a thread that was not is no longer in the queue.
 *
 * Under IL2X_THREAD_EMULATION: parks via the scheduler (sets blocked sticky). Caller must return immediately
 * when il2x_emulation_blocked_pending() is set — the waiter stays queued on the heap.
 */
static il2x_bool il2x_sync_block(il2x_sync_stripe* stripe, il2x_sync_waiter* waiter, il2x_i64 deadline)
{
#if defined(IL2X_THREAD_EMULATION)
	il2x_resumable_thread* t = il2x_resumable_current();
	il2x_i64 deadline_ms;

	if (t == 0)
	{
		fputs("IL2X: sync_block without logical thread\n", stderr);
		exit(1);
	}

	if (waiter->woken)
	{
		/* Consume the wake. Leaving woken set spins Enter forever when another
		 * thread unfairly took the monitor before we re-acquired (nested locks). */
		waiter->woken = 0;
		return 1;
	}

	if (t->sync_timed_out || (deadline >= 0 && il2x_sync_clock() >= deadline))
	{
		il2x_sync_unlink_waiter(stripe, waiter);
		t->sync_timed_out = 0;
		return 0;
	}

	waiter->thread = t;
	waiter->woken = 0;
	il2x_sync_link_waiter(stripe, waiter);
	t->sync_waiter = waiter;

	deadline_ms = deadline < 0 ? -1 : deadline / 1000;
	il2x_emulation_park_sync(deadline_ms);
	return 0;
#else
	il2x_sync_waiter** link;
	il2x_sync_waiter* previous;
	il2x_i64 remaining;

	waiter->next = 0;
	waiter->woken = 0;
	IL2X_SYNC_CONDITION_INIT(&waiter->condition);
	if (stripe->last != 0) stripe->last->next = waiter;
	else stripe->first = waiter;
	stripe->last = waiter;

	/* waits can end without a notification */
	while (!waiter->woken)
	{
		if (deadline < 0)
		{
			il2x_condition_wait(&waiter->condition, &stripe->mutex, -1);
			continue;
		}

		remaining = deadline - il2x_sync_clock();
		if (remaining <= 0) break;
		remaining = (remaining + 999) / 1000;
		il2x_condition_wait(&waiter->condition, &stripe->mutex, remaining > 0x3FFFFFFF ? 0x3FFFFFFF : (il2x_i32)remaining);
	}
	IL2X_SYNC_CONDITION_DESTROY(&waiter->condition);

	if (!waiter->woken)
	{
		previous = 0;
		for (link = &stripe->first; *link != waiter; link = &(*link)->next) previous = *link;
		*link = waiter->next;
		if (stripe->last == waiter) stripe->last = previous;
	}
	return waiter->woken;
#endif
}

/*
 * Wakes the threads that have waited longest for the key: at most 'limit' of them, all of them when the
 * limit is negative. Called with the lock of the stripe held.
 */
static void il2x_sync_wake(il2x_sync_stripe* stripe, const void* key, il2x_i32 limit)
{
	il2x_sync_waiter** link = &stripe->first;
	il2x_sync_waiter* previous = 0;
	il2x_sync_waiter* waiter;

	while (limit != 0 && (waiter = *link) != 0)
	{
		if (waiter->key != key)
		{
			previous = waiter;
			link = &waiter->next;
			continue;
		}

		*link = waiter->next;
		if (stripe->last == waiter) stripe->last = previous;
		waiter->woken = 1;
#if defined(IL2X_THREAD_EMULATION)
		if (waiter->thread != 0) il2x_emulation_wake_thread(waiter->thread);
#else
		il2x_condition_notify_all(&waiter->condition);
#endif
		if (limit > 0) --limit;
	}
}

#else

#define il2x_sync_self() 1

#endif

/* ---- monitors ---- */

static il2x_sync_monitor* il2x_monitor_find(il2x_sync_stripe* stripe, il2x_object* object)
{
	il2x_sync_monitor* monitor;
	for (monitor = stripe->monitors; monitor != 0 && monitor->object != object; monitor = monitor->next)
	{
	}
	return monitor;
}

/* A free monitor for the object; 0 when there is no memory for one. */
static il2x_sync_monitor* il2x_monitor_create(il2x_sync_stripe* stripe, il2x_object* object)
{
	il2x_sync_monitor* monitor = stripe->unused;
	int fresh_alloc = 0;

	if (monitor != 0)
	{
		stripe->unused = monitor->next;
	}
	else
	{
		monitor = (il2x_sync_monitor*)il2x_gc_alloc_raw(
			sizeof(il2x_sync_monitor),
			il2x_sync_monitor_gc_refs,
			(il2x_u32)(sizeof(il2x_sync_monitor_gc_refs) / sizeof(il2x_sync_monitor_gc_refs[0])));
		if (monitor == 0) return 0;
		fresh_alloc = 1;

#if defined(IL2X_THREADS)
		il2x_mutex_lock(&il2x_sync_mutex);
#endif
		if (!il2x_sync_rooted)
		{
			il2x_sync_rooted = 1;
			il2x_gc_add_roots(il2x_sync_stripes, il2x_sync_stripes + IL2X_SYNC_STRIPES);
		}
#if defined(IL2X_THREADS)
		il2x_mutex_unlock(&il2x_sync_mutex);
#endif
	}

	monitor->object = object;
	monitor->owner = 0;
	monitor->recursion = 0;
	monitor->users = 0;
	monitor->next = stripe->monitors;
	stripe->monitors = monitor;
#if defined(IL2X_PORTABLE_GC)
	/* Stripe table roots the monitor list; drop the alloc retain so depth stays nesting-bounded. */
	if (fresh_alloc) il2x_gc_publish(0, 0, (void*)monitor);
#endif
	return monitor;
}

/* Called when nobody holds or wants the monitor any more: the object is as it was before it was first locked. */
static void il2x_monitor_release(il2x_sync_stripe* stripe, il2x_sync_monitor* monitor)
{
	il2x_sync_monitor** link;
	for (link = &stripe->monitors; *link != monitor; link = &(*link)->next)
	{
	}
	*link = monitor->next;

	monitor->object = 0;
	monitor->next = stripe->unused;
	stripe->unused = monitor;
}

il2x_i32 il2x_monitor_enter(il2x_object* object, il2x_i32 timeoutMilliseconds)
{
	il2x_sync_stripe* stripe = il2x_sync_stripe_of(object);
	il2x_i32 self = il2x_sync_self();
	il2x_sync_monitor* monitor;
	il2x_i32 result = IL2X_SYNC_OK;
#if defined(IL2X_THREADS)
#if defined(IL2X_THREAD_EMULATION)
	il2x_sync_waiter* waiter = 0;
	il2x_resumable_thread* self_t = il2x_resumable_current();
#else
	il2x_sync_waiter waiter;
#endif
	il2x_i64 deadline;
#endif

	IL2X_SYNC_LOCK(stripe);
	monitor = il2x_monitor_find(stripe, object);
	if (monitor == 0) monitor = il2x_monitor_create(stripe, object);

	if (monitor == 0)
	{
		result = IL2X_SYNC_OUT_OF_MEMORY;
	}
	else if (monitor->owner == 0)
	{
		monitor->owner = self;
		monitor->recursion = 1;
#if defined(IL2X_THREAD_EMULATION)
		if (self_t != 0 && self_t->sync_phase == IL2X_SYNC_PHASE_ENTER && self_t->sync_waiter != 0)
		{
			il2x_sync_free_waiter(self_t, (il2x_sync_waiter*)self_t->sync_waiter);
			self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
			if (monitor->users > 0) --monitor->users;
		}
#endif
	}
	else if (monitor->owner == self)
	{
		++monitor->recursion;
	}
	else if (timeoutMilliseconds == 0)
	{
		result = IL2X_SYNC_TIMEOUT;
	}
	else
	{
		/* without threads there is no other owner */
#if defined(IL2X_THREADS)
#if defined(IL2X_THREAD_EMULATION)
		if (self_t != 0 && self_t->sync_phase == IL2X_SYNC_PHASE_ENTER && self_t->sync_waiter != 0)
		{
			waiter = (il2x_sync_waiter*)self_t->sync_waiter;
			deadline = self_t->sync_deadline_us;
		}
		else
		{
			deadline = il2x_sync_deadline(timeoutMilliseconds);
			waiter = (il2x_sync_waiter*)calloc(1, sizeof(il2x_sync_waiter));
			if (waiter == 0)
			{
				result = IL2X_SYNC_OUT_OF_MEMORY;
				goto enter_done;
			}
			waiter->key = IL2X_MONITOR_ENTER_KEY(monitor);
			waiter->take = 0;
			++monitor->users;
			if (self_t != 0)
			{
				self_t->sync_phase = IL2X_SYNC_PHASE_ENTER;
				self_t->sync_deadline_us = deadline;
			}
		}

		while (monitor->owner != 0)
		{
			if (il2x_sync_block(stripe, waiter, deadline))
				continue;
			if (il2x_emulation_blocked_pending())
			{
				IL2X_SYNC_UNLOCK(stripe);
				return IL2X_SYNC_OK;
			}
			if (monitor->owner != 0)
			{
				result = IL2X_SYNC_TIMEOUT;
				break;
			}
		}

		--monitor->users;
		il2x_sync_free_waiter(self_t, waiter);
		if (self_t != 0) self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
		if (result == IL2X_SYNC_OK)
		{
			monitor->owner = self;
			monitor->recursion = 1;
		}
#else
		deadline = il2x_sync_deadline(timeoutMilliseconds);
		waiter.key = IL2X_MONITOR_ENTER_KEY(monitor);
		waiter.take = 0;
		++monitor->users;

		/*
		 * A thread that gives the monitor up wakes one of the threads that wait for it, but the monitor
		 * goes to whoever asks first, which may be a thread that never waited. Monitors of .NET are not
		 * fair either, and handing the monitor over would cost a switch of threads per lock under load.
		 */
		while (monitor->owner != 0)
		{
			if (!il2x_sync_block(stripe, &waiter, deadline) && monitor->owner != 0)
			{
				result = IL2X_SYNC_TIMEOUT;
				break;
			}
		}

		--monitor->users;
		if (result == IL2X_SYNC_OK)
		{
			monitor->owner = self;
			monitor->recursion = 1;
		}
#endif
#else
		result = IL2X_SYNC_TIMEOUT;
#endif
	}
#if defined(IL2X_THREAD_EMULATION)
enter_done:
#endif
	IL2X_SYNC_UNLOCK(stripe);
	return result;
}

il2x_i32 il2x_monitor_exit(il2x_object* object)
{
	il2x_sync_stripe* stripe = il2x_sync_stripe_of(object);
	il2x_i32 self = il2x_sync_self();
	il2x_sync_monitor* monitor;
	il2x_i32 result = IL2X_SYNC_OK;

	IL2X_SYNC_LOCK(stripe);
	monitor = il2x_monitor_find(stripe, object);
	if (monitor == 0 || monitor->owner != self)
	{
		result = IL2X_SYNC_NOT_OWNER;
	}
	else if (--monitor->recursion == 0)
	{
		monitor->owner = 0;
		if (monitor->users == 0) il2x_monitor_release(stripe, monitor);
#if defined(IL2X_THREADS)
		else il2x_sync_wake(stripe, IL2X_MONITOR_ENTER_KEY(monitor), 1);
#endif
	}
	IL2X_SYNC_UNLOCK(stripe);
	return result;
}

il2x_bool il2x_monitor_is_entered(il2x_object* object)
{
	il2x_sync_stripe* stripe = il2x_sync_stripe_of(object);
	il2x_i32 self = il2x_sync_self();
	il2x_sync_monitor* monitor;
	il2x_bool result;

	IL2X_SYNC_LOCK(stripe);
	monitor = il2x_monitor_find(stripe, object);
	result = (il2x_bool)(monitor != 0 && monitor->owner == self);
	IL2X_SYNC_UNLOCK(stripe);
	return result;
}

#if defined(IL2X_FINALIZERS)
/* a monitor is in the table of its stripe only while it is held or waited for, so there is little to look at */
il2x_bool il2x_monitor_any_entered(void)
{
	il2x_i32 self = il2x_sync_self();
	il2x_bool result = 0;
	int i;

	for (i = 0; i != IL2X_SYNC_STRIPES && !result; ++i)
	{
		il2x_sync_stripe* stripe = &il2x_sync_stripes[i];
		il2x_sync_monitor* monitor;
		IL2X_SYNC_LOCK(stripe);
		for (monitor = stripe->monitors; monitor != 0 && !result; monitor = monitor->next)
		{
			result = (il2x_bool)(monitor->owner == self);
		}
		IL2X_SYNC_UNLOCK(stripe);
	}
	return result;
}
#endif

il2x_i32 il2x_monitor_wait(il2x_object* object, il2x_i32 timeoutMilliseconds)
{
	il2x_sync_stripe* stripe = il2x_sync_stripe_of(object);
	il2x_i32 self = il2x_sync_self();
	il2x_sync_monitor* monitor;
	il2x_i32 result;
#if defined(IL2X_THREADS)
#if defined(IL2X_THREAD_EMULATION)
	il2x_sync_waiter* waiter;
	il2x_resumable_thread* self_t = il2x_resumable_current();
	il2x_i32 recursion;
	il2x_i64 deadline;
#else
	il2x_sync_waiter waiter;
	il2x_i32 recursion;
#endif
#endif

	IL2X_SYNC_LOCK(stripe);
	monitor = il2x_monitor_find(stripe, object);

#if defined(IL2X_THREAD_EMULATION)
	/* Resume after park: restore monitor pointer and continue the wait state machine. */
	if (self_t != 0
		&& (self_t->sync_phase == IL2X_SYNC_PHASE_WAIT_PULSE || self_t->sync_phase == IL2X_SYNC_PHASE_WAIT_REENTER)
		&& self_t->sync_waiter != 0)
	{
		waiter = (il2x_sync_waiter*)self_t->sync_waiter;
		recursion = self_t->sync_saved_recursion;
		if (monitor == 0) monitor = il2x_monitor_find(stripe, object);
		if (monitor == 0)
		{
			il2x_sync_free_waiter(self_t, waiter);
			self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
			IL2X_SYNC_UNLOCK(stripe);
			return IL2X_SYNC_NOT_OWNER;
		}

		if (self_t->sync_phase == IL2X_SYNC_PHASE_WAIT_PULSE)
		{
			if (waiter->woken)
				self_t->sync_pulse_result = IL2X_SYNC_OK;
			else if (self_t->sync_timed_out
				|| (self_t->sync_deadline_us >= 0 && il2x_sync_clock() >= self_t->sync_deadline_us))
			{
				il2x_sync_unlink_waiter(stripe, waiter);
				self_t->sync_timed_out = 0;
				self_t->sync_pulse_result = IL2X_SYNC_TIMEOUT;
			}
			else if (!il2x_sync_block(stripe, waiter, self_t->sync_deadline_us))
			{
				if (il2x_emulation_blocked_pending())
				{
					IL2X_SYNC_UNLOCK(stripe);
					return IL2X_SYNC_OK;
				}
				self_t->sync_pulse_result = IL2X_SYNC_TIMEOUT;
			}
			else
				self_t->sync_pulse_result = IL2X_SYNC_OK;

			/* Move to re-enter the monitor. */
			waiter->key = IL2X_MONITOR_ENTER_KEY(monitor);
			waiter->woken = 0;
			self_t->sync_phase = IL2X_SYNC_PHASE_WAIT_REENTER;
			self_t->sync_deadline_us = -1;
		}

		while (monitor->owner != 0)
		{
			if (il2x_sync_block(stripe, waiter, -1))
				continue;
			if (il2x_emulation_blocked_pending())
			{
				IL2X_SYNC_UNLOCK(stripe);
				return IL2X_SYNC_OK;
			}
		}

		--monitor->users;
		monitor->owner = self;
		monitor->recursion = recursion;
		result = self_t->sync_pulse_result;
		il2x_sync_free_waiter(self_t, waiter);
		self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
		IL2X_SYNC_UNLOCK(stripe);
		return result;
	}
#endif

	if (monitor == 0 || monitor->owner != self)
	{
		result = IL2X_SYNC_NOT_OWNER;
	}
	else
	{
#if defined(IL2X_THREADS)
#if defined(IL2X_THREAD_EMULATION)
		recursion = monitor->recursion;
		monitor->owner = 0;
		monitor->recursion = 0;
		++monitor->users;
		il2x_sync_wake(stripe, IL2X_MONITOR_ENTER_KEY(monitor), 1);

		waiter = (il2x_sync_waiter*)calloc(1, sizeof(il2x_sync_waiter));
		if (waiter == 0)
		{
			monitor->owner = self;
			monitor->recursion = recursion;
			--monitor->users;
			IL2X_SYNC_UNLOCK(stripe);
			return IL2X_SYNC_OUT_OF_MEMORY;
		}
		waiter->key = IL2X_MONITOR_PULSE_KEY(monitor);
		waiter->take = 0;
		deadline = il2x_sync_deadline(timeoutMilliseconds);
		if (self_t != 0)
		{
			self_t->sync_phase = IL2X_SYNC_PHASE_WAIT_PULSE;
			self_t->sync_saved_recursion = recursion;
			self_t->sync_pulse_result = IL2X_SYNC_OK;
			self_t->sync_deadline_us = deadline;
		}
		if (!il2x_sync_block(stripe, waiter, deadline))
		{
			if (il2x_emulation_blocked_pending())
			{
				IL2X_SYNC_UNLOCK(stripe);
				return IL2X_SYNC_OK;
			}
			/* timed out before parking (zero remaining) */
			self_t->sync_pulse_result = IL2X_SYNC_TIMEOUT;
			waiter->key = IL2X_MONITOR_ENTER_KEY(monitor);
			waiter->woken = 0;
			self_t->sync_phase = IL2X_SYNC_PHASE_WAIT_REENTER;
			while (monitor->owner != 0)
			{
				if (il2x_sync_block(stripe, waiter, -1)) continue;
				if (il2x_emulation_blocked_pending())
				{
					IL2X_SYNC_UNLOCK(stripe);
					return IL2X_SYNC_OK;
				}
			}
			--monitor->users;
			monitor->owner = self;
			monitor->recursion = recursion;
			result = IL2X_SYNC_TIMEOUT;
			il2x_sync_free_waiter(self_t, waiter);
			self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
			IL2X_SYNC_UNLOCK(stripe);
			return result;
		}
		/* woken immediately (should be rare) */
		self_t->sync_pulse_result = IL2X_SYNC_OK;
		waiter->key = IL2X_MONITOR_ENTER_KEY(monitor);
		waiter->woken = 0;
		self_t->sync_phase = IL2X_SYNC_PHASE_WAIT_REENTER;
		while (monitor->owner != 0)
		{
			if (il2x_sync_block(stripe, waiter, -1)) continue;
			if (il2x_emulation_blocked_pending())
			{
				IL2X_SYNC_UNLOCK(stripe);
				return IL2X_SYNC_OK;
			}
		}
		--monitor->users;
		monitor->owner = self;
		monitor->recursion = recursion;
		result = IL2X_SYNC_OK;
		il2x_sync_free_waiter(self_t, waiter);
		self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
#else
		/* the monitor is free while this thread waits, and stays in the table because the thread uses it */
		recursion = monitor->recursion;
		monitor->owner = 0;
		monitor->recursion = 0;
		++monitor->users;
		il2x_sync_wake(stripe, IL2X_MONITOR_ENTER_KEY(monitor), 1);

		waiter.key = IL2X_MONITOR_PULSE_KEY(monitor);
		waiter.take = 0;
		result = il2x_sync_block(stripe, &waiter, il2x_sync_deadline(timeoutMilliseconds)) ? IL2X_SYNC_OK : IL2X_SYNC_TIMEOUT;

		/* pulsed or not, the thread only carries on with the monitor */
		waiter.key = IL2X_MONITOR_ENTER_KEY(monitor);
		while (monitor->owner != 0) il2x_sync_block(stripe, &waiter, -1);

		--monitor->users;
		monitor->owner = self;
		monitor->recursion = recursion;
#endif
#else
		(void)timeoutMilliseconds;
		result = IL2X_SYNC_ALONE;
#endif
	}
	IL2X_SYNC_UNLOCK(stripe);
	return result;
}

il2x_i32 il2x_monitor_pulse(il2x_object* object, il2x_bool all)
{
	il2x_sync_stripe* stripe = il2x_sync_stripe_of(object);
	il2x_i32 self = il2x_sync_self();
	il2x_sync_monitor* monitor;
	il2x_i32 result = IL2X_SYNC_OK;

	IL2X_SYNC_LOCK(stripe);
	monitor = il2x_monitor_find(stripe, object);
	if (monitor == 0 || monitor->owner != self) result = IL2X_SYNC_NOT_OWNER;
#if defined(IL2X_THREADS)
	/* the woken threads still have to take the monitor, which this thread holds */
	else il2x_sync_wake(stripe, IL2X_MONITOR_PULSE_KEY(monitor), all ? -1 : 1);
#else
	(void)all;
#endif
	IL2X_SYNC_UNLOCK(stripe);
	return result;
}

/* ---- waiting for one of several counters ---- */

#if defined(IL2X_THREADS)

static il2x_condition il2x_sync_any_changed = IL2X_CONDITION_INIT;

/*
 * Number of threads between il2x_sync_any_begin and il2x_sync_any_end. Written under il2x_sync_mutex and read
 * under the lock of a stripe: a thread that raises a counter after one of these threads has looked at the
 * counter (under the same lock of the stripe) sees that thread counted, and tells it.
 */
static volatile il2x_i32 il2x_sync_any_waiters = 0;

/* Advances whenever a counter is raised while a thread is counted. */
static il2x_i32 il2x_sync_any_ticket = 0;

/* Called without the lock of a stripe. */
static void il2x_sync_any_notify(void)
{
	il2x_mutex_lock(&il2x_sync_mutex);
	il2x_sync_any_ticket = (il2x_sync_any_ticket + 1) & 0x7FFFFFFF;
#if defined(IL2X_THREAD_EMULATION)
	il2x_emulation_wake_sync_any();
#else
	il2x_condition_notify_all(&il2x_sync_any_changed);
#endif
	il2x_mutex_unlock(&il2x_sync_mutex);
}

il2x_i32 il2x_sync_any_begin(void)
{
	il2x_i32 ticket;

	il2x_mutex_lock(&il2x_sync_mutex);
	++il2x_sync_any_waiters;
	ticket = il2x_sync_any_ticket;
	il2x_mutex_unlock(&il2x_sync_mutex);
	return ticket;
}

il2x_i32 il2x_sync_any_wait(il2x_i32 ticket, il2x_i32 timeoutMilliseconds)
{
	il2x_i64 deadline = il2x_sync_deadline(timeoutMilliseconds);
#if defined(IL2X_THREAD_EMULATION)
	il2x_resumable_thread* self_t = il2x_resumable_current();
	il2x_i64 deadline_ms;

	il2x_mutex_lock(&il2x_sync_mutex);
	if (self_t != 0 && self_t->sync_phase == IL2X_SYNC_PHASE_ANY)
	{
		deadline = self_t->sync_deadline_us;
		if (il2x_sync_any_ticket != self_t->sync_any_ticket)
		{
			ticket = il2x_sync_any_ticket;
			self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
			il2x_mutex_unlock(&il2x_sync_mutex);
			return ticket;
		}
		if (self_t->sync_timed_out || (deadline >= 0 && il2x_sync_clock() >= deadline))
		{
			self_t->sync_timed_out = 0;
			self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
			ticket = il2x_sync_any_ticket;
			il2x_mutex_unlock(&il2x_sync_mutex);
			return ticket;
		}
	}
	else if (self_t != 0)
	{
		self_t->sync_phase = IL2X_SYNC_PHASE_ANY;
		self_t->sync_any_ticket = ticket;
		self_t->sync_deadline_us = deadline;
	}

	if (il2x_sync_any_ticket != ticket)
	{
		ticket = il2x_sync_any_ticket;
		if (self_t != 0) self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
		il2x_mutex_unlock(&il2x_sync_mutex);
		return ticket;
	}

	deadline_ms = deadline < 0 ? -1 : deadline / 1000;
	/*
	 * Arm WAIT_SYNC before unlock so a concurrent CountAdd/notify cannot miss this waiter
	 * (OS path holds the mutex across condition_wait; unlocking then parking races).
	 */
	il2x_emulation_park_sync(deadline_ms);
	il2x_mutex_unlock(&il2x_sync_mutex);
	return ticket;
#else
	il2x_i64 remaining;

	il2x_mutex_lock(&il2x_sync_mutex);
	while (il2x_sync_any_ticket == ticket)
	{
		if (deadline < 0)
		{
			il2x_condition_wait(&il2x_sync_any_changed, &il2x_sync_mutex, -1);
			continue;
		}

		remaining = deadline - il2x_sync_clock();
		if (remaining <= 0) break;
		remaining = (remaining + 999) / 1000;
		il2x_condition_wait(&il2x_sync_any_changed, &il2x_sync_mutex, remaining > 0x3FFFFFFF ? 0x3FFFFFFF : (il2x_i32)remaining);
	}
	ticket = il2x_sync_any_ticket;
	il2x_mutex_unlock(&il2x_sync_mutex);
	return ticket;
#endif
}

void il2x_sync_any_end(void)
{
	il2x_mutex_lock(&il2x_sync_mutex);
	--il2x_sync_any_waiters;
	il2x_mutex_unlock(&il2x_sync_mutex);
}

#else

il2x_i32 il2x_sync_any_begin(void)
{
	return 0;
}

il2x_i32 il2x_sync_any_wait(il2x_i32 ticket, il2x_i32 timeoutMilliseconds)
{
	(void)ticket;
	(void)timeoutMilliseconds;
	return -1;
}

void il2x_sync_any_end(void)
{
}

#endif

/* ---- counters ---- */

#if defined(IL2X_THREADS)

/*
 * Gives the threads that wait for the counter what they wait for, oldest first, for as long as the counter
 * is positive. A thread is handed its share here, by the thread that raises the counter, so no thread that
 * arrives later can take it away: events and semaphores are fair, like the ones of the operating systems, and
 * an event that is set and reset right away still lets everyone go who waited for it.
 */
static void il2x_sync_count_serve(il2x_sync_stripe* stripe, il2x_i32* count)
{
	il2x_sync_waiter** link = &stripe->first;
	il2x_sync_waiter* previous = 0;
	il2x_sync_waiter* waiter;

	while (*count > 0 && (waiter = *link) != 0)
	{
		if (waiter->key != (const void*)count)
		{
			previous = waiter;
			link = &waiter->next;
			continue;
		}

		*link = waiter->next;
		if (stripe->last == waiter) stripe->last = previous;
		*count -= waiter->take;
		waiter->woken = 1;
#if defined(IL2X_THREAD_EMULATION)
		if (waiter->thread != 0) il2x_emulation_wake_thread(waiter->thread);
#else
		il2x_condition_notify_all(&waiter->condition);
#endif
	}
}

#endif

il2x_i32 il2x_sync_count_wait(il2x_i32* count, il2x_i32 take, il2x_i32 timeoutMilliseconds)
{
	il2x_sync_stripe* stripe = il2x_sync_stripe_of(count);
	il2x_i32 result = IL2X_SYNC_OK;
#if defined(IL2X_THREADS)
#if defined(IL2X_THREAD_EMULATION)
	il2x_sync_waiter* waiter = 0;
	il2x_resumable_thread* self_t = il2x_resumable_current();
	il2x_i64 deadline;
#else
	il2x_sync_waiter waiter;
#endif
#endif

	IL2X_SYNC_LOCK(stripe);
#if defined(IL2X_THREAD_EMULATION)
	if (self_t != 0 && self_t->sync_phase == IL2X_SYNC_PHASE_COUNT && self_t->sync_waiter != 0)
	{
		waiter = (il2x_sync_waiter*)self_t->sync_waiter;
		if (waiter->woken)
		{
			/* share already taken by serve */
			il2x_sync_free_waiter(self_t, waiter);
			self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
			IL2X_SYNC_UNLOCK(stripe);
			return IL2X_SYNC_OK;
		}
		deadline = self_t->sync_deadline_us;
		if (!il2x_sync_block(stripe, waiter, deadline))
		{
			if (il2x_emulation_blocked_pending())
			{
				IL2X_SYNC_UNLOCK(stripe);
				return IL2X_SYNC_OK;
			}
			il2x_sync_free_waiter(self_t, waiter);
			self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
			IL2X_SYNC_UNLOCK(stripe);
			return IL2X_SYNC_TIMEOUT;
		}
		il2x_sync_free_waiter(self_t, waiter);
		self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
		IL2X_SYNC_UNLOCK(stripe);
		return IL2X_SYNC_OK;
	}
#endif
	if (*count > 0)
	{
		*count -= take;
#if defined(IL2X_THREAD_EMULATION)
		if (self_t != 0 && self_t->sync_phase == IL2X_SYNC_PHASE_COUNT && self_t->sync_waiter != 0)
		{
			il2x_sync_free_waiter(self_t, (il2x_sync_waiter*)self_t->sync_waiter);
			self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
		}
#endif
	}
	else if (timeoutMilliseconds == 0)
	{
		result = IL2X_SYNC_TIMEOUT;
	}
	else
	{
#if defined(IL2X_THREADS)
#if defined(IL2X_THREAD_EMULATION)
		deadline = il2x_sync_deadline(timeoutMilliseconds);
		waiter = (il2x_sync_waiter*)calloc(1, sizeof(il2x_sync_waiter));
		if (waiter == 0)
		{
			IL2X_SYNC_UNLOCK(stripe);
			return IL2X_SYNC_OUT_OF_MEMORY;
		}
		waiter->key = count;
		waiter->take = take;
		if (self_t != 0)
		{
			self_t->sync_phase = IL2X_SYNC_PHASE_COUNT;
			self_t->sync_deadline_us = deadline;
		}
		if (!il2x_sync_block(stripe, waiter, deadline))
		{
			if (il2x_emulation_blocked_pending())
			{
				IL2X_SYNC_UNLOCK(stripe);
				return IL2X_SYNC_OK;
			}
			il2x_sync_free_waiter(self_t, waiter);
			if (self_t != 0) self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
			result = IL2X_SYNC_TIMEOUT;
		}
		else
		{
			il2x_sync_free_waiter(self_t, waiter);
			if (self_t != 0) self_t->sync_phase = IL2X_SYNC_PHASE_NONE;
		}
#else
		/* a thread that is woken has been given its share */
		waiter.key = count;
		waiter.take = take;
		if (!il2x_sync_block(stripe, &waiter, il2x_sync_deadline(timeoutMilliseconds))) result = IL2X_SYNC_TIMEOUT;
#endif
#else
		result = IL2X_SYNC_ALONE;
#endif
	}
	IL2X_SYNC_UNLOCK(stripe);
	return result;
}

il2x_i32 il2x_sync_count_add(il2x_i32* count, il2x_i32 value, il2x_i32 maximum)
{
	il2x_sync_stripe* stripe = il2x_sync_stripe_of(count);
	il2x_i32 previous;
#if defined(IL2X_THREADS)
	il2x_bool notify = 0;
#endif

	IL2X_SYNC_LOCK(stripe);
	previous = *count;
	if (value > maximum - previous)
	{
		previous = -1;
	}
	else
	{
		*count = previous + value;
#if defined(IL2X_THREADS)
		il2x_sync_count_serve(stripe, count);
		notify = (il2x_bool)(il2x_sync_any_waiters != 0);
#endif
	}
	IL2X_SYNC_UNLOCK(stripe);

#if defined(IL2X_THREADS)
	if (notify) il2x_sync_any_notify();
#endif
	return previous;
}

void il2x_sync_count_set(il2x_i32* count, il2x_i32 value)
{
	il2x_sync_stripe* stripe = il2x_sync_stripe_of(count);
#if defined(IL2X_THREADS)
	il2x_bool notify = 0;
#endif

	IL2X_SYNC_LOCK(stripe);
	*count = value;
#if defined(IL2X_THREADS)
	if (value > 0)
	{
		il2x_sync_count_serve(stripe, count);
		notify = (il2x_bool)(il2x_sync_any_waiters != 0);
	}
#endif
	IL2X_SYNC_UNLOCK(stripe);

#if defined(IL2X_THREADS)
	if (notify) il2x_sync_any_notify();
#endif
}

il2x_i32 il2x_sync_count_get(il2x_i32* count)
{
	il2x_sync_stripe* stripe = il2x_sync_stripe_of(count);
	il2x_i32 value;

	IL2X_SYNC_LOCK(stripe);
	value = *count;
	IL2X_SYNC_UNLOCK(stripe);
	return value;
}
