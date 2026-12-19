#include "il2x_resumable.h"

#if defined(IL2X_THREAD_EMULATION)

#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>

#if defined(__EMSCRIPTEN__)
#include <emscripten.h>
#endif

#ifndef IL2X_UNHANDLED_EXCEPTION_EXIT_CODE
#define IL2X_UNHANDLED_EXCEPTION_EXIT_CODE 255
#endif

static il2x_resumable_thread il2x_resumable_main_thread;
static il2x_resumable_thread* il2x_resumable_self = 0;
static il2x_resumable_thread* il2x_emulation_all = 0;
static il2x_resumable_thread* il2x_emulation_ready_head = 0;
static il2x_resumable_thread* il2x_emulation_ready_tail = 0;
static int il2x_emulation_blocked_sticky = 0;
static int il2x_emulation_bootstrap_flag = 0;

il2x_i64 il2x_emulation_now_ms(void)
{
#if defined(__EMSCRIPTEN__)
	return (il2x_i64)emscripten_get_now();
#else
	return (il2x_i64)(clock() * 1000 / (CLOCKS_PER_SEC > 0 ? CLOCKS_PER_SEC : 1));
#endif
}

void il2x_resumable_init(void)
{
	if (il2x_resumable_main_thread.stack != 0) return;
	il2x_resumable_main_thread.stack = (char*)malloc(IL2X_RESUMABLE_DEFAULT_STACK);
	if (il2x_resumable_main_thread.stack == 0)
	{
		fputs("IL2X: resumable thread stack allocation failed\n", stderr);
		exit(1);
	}
	il2x_resumable_main_thread.stack_cap = IL2X_RESUMABLE_DEFAULT_STACK;
	il2x_resumable_main_thread.stack_used = 0;
	il2x_resumable_main_thread.top = 0;
	il2x_resumable_main_thread.alive = 1;
	il2x_resumable_main_thread.ready = 0;
	il2x_resumable_main_thread.in_queue = 0;
	il2x_resumable_main_thread.driver_depth = 0;
	il2x_resumable_main_thread.wait = IL2X_EMU_WAIT_NONE;
	il2x_resumable_main_thread.join_finished = 0;
	il2x_resumable_main_thread.join_timer_expired = 0;
	il2x_resumable_main_thread.deadline_ms = -1;
	il2x_resumable_main_thread.sync_id = 0;
	il2x_resumable_main_thread.sync_waiter = 0;
	il2x_resumable_main_thread.sync_timed_out = 0;
	il2x_resumable_main_thread.sync_phase = 0;
	il2x_resumable_main_thread.thread_object = 0;
	il2x_resumable_main_thread.saved_exc_frame = 0;
	il2x_resumable_main_thread.saved_exc_current = 0;
	/* Main already attached in il2x_gc_init; bind that mutator to the logical main thread. */
	il2x_resumable_main_thread.gc_thread = il2x_gc_emulation_current();
	if (il2x_resumable_main_thread.gc_thread == 0)
	{
		(void)il2x_gc_thread_attach();
		il2x_resumable_main_thread.gc_thread = il2x_gc_emulation_current();
	}
	il2x_resumable_main_thread.all_next = il2x_emulation_all;
	il2x_resumable_main_thread.q_next = 0;
	il2x_emulation_all = &il2x_resumable_main_thread;
	il2x_resumable_self = &il2x_resumable_main_thread;
	il2x_gc_emulation_switch(0, il2x_resumable_main_thread.gc_thread);
}

il2x_resumable_thread* il2x_resumable_current(void)
{
	return il2x_resumable_self;
}

void il2x_resumable_set_current(il2x_resumable_thread* thread)
{
	il2x_resumable_self = thread;
}

il2x_resumable_frame* il2x_resumable_push(il2x_resumable_fn fn, size_t bytes)
{
	il2x_resumable_thread* t = il2x_resumable_self;
	il2x_resumable_frame* frame;
	/*
	 * Align frames to 8 bytes so il2x_f64 / il2x_i64 fields (and asm.js HEAPF64) are
	 * safely aligned. Pointer-size alignment alone leaves doubles at 4-mod-8 offsets.
	 */
	size_t align = 8;
	size_t used;

	if (t == 0 || t->stack == 0)
	{
		fputs("IL2X: resumable push without init\n", stderr);
		exit(1);
	}
	used = (t->stack_used + align - 1) & ~(align - 1);
	if (bytes < sizeof(il2x_resumable_frame)) bytes = sizeof(il2x_resumable_frame);
	if (used + bytes > t->stack_cap)
	{
		fputs("IL2X: resumable stack overflow\n", stderr);
		exit(1);
	}
	frame = (il2x_resumable_frame*)(t->stack + used);
	memset(frame, 0, bytes);
	frame->fn = fn;
	frame->pc = 0;
	frame->caller = t->top;
	t->top = frame;
	t->stack_used = used + bytes;
	return frame;
}

void* il2x_resumable_stack_alloc(size_t bytes, int zeroed)
{
	il2x_resumable_thread* t = il2x_resumable_self;
	size_t used;
	void* block;

	if (t == 0 || t->stack == 0)
	{
		fputs("IL2X: resumable stack allocation without init\n", stderr);
		exit(1);
	}
	/* 16: what malloc gives, and what code that asks for memory for vectors expects */
	used = (t->stack_used + 15) & ~(size_t)15;
	if (bytes > t->stack_cap || used > t->stack_cap - bytes)
	{
		fputs("IL2X: resumable stack overflow\n", stderr);
		exit(1);
	}
	block = t->stack + used;
	if (zeroed) memset(block, 0, bytes);
	t->stack_used = used + bytes;
	return block;
}

void il2x_resumable_pop(void)
{
	il2x_resumable_thread* t = il2x_resumable_self;
	il2x_resumable_frame* frame;
	if (t == 0 || t->top == 0) return;
	frame = t->top;
	t->top = frame->caller;
	t->stack_used = (size_t)((char*)frame - t->stack);
	/*
	 * A frame that returns pops its own shadow frame. One that an exception left did not: its
	 * shadow frame must not stay linked, the next push reuses this memory.
	 */
	il2x_gc_emulation_trim_shadow(frame, t->stack + t->stack_cap);
}

static void il2x_emulation_save_tls(il2x_resumable_thread* t)
{
	if (t == 0) return;
	t->thread_object = il2x_thread_get_object();
#if defined(IL2X_THREAD_STATICS)
	t->thread_statics = il2x_thread_statics;
#endif
	t->saved_exc_frame = il2x_exception_frame_top;
	t->saved_exc_current = il2x_exception_current;
}

static void il2x_emulation_load_tls(il2x_resumable_thread* t)
{
	if (t == 0) return;
	il2x_thread_set_object(t->thread_object);
#if defined(IL2X_THREAD_STATICS)
	il2x_thread_statics = t->thread_statics;
#endif
	il2x_exception_frame_top = t->saved_exc_frame;
	il2x_exception_current = t->saved_exc_current;
}

void il2x_emulation_switch(il2x_resumable_thread* thread)
{
	il2x_resumable_thread* previous = il2x_resumable_self;
	if (previous == thread) return;
	il2x_emulation_save_tls(previous);
	il2x_gc_emulation_switch(
		previous != 0 ? previous->gc_thread : 0,
		thread != 0 ? thread->gc_thread : 0);
	il2x_resumable_self = thread;
	il2x_emulation_load_tls(thread);
}

il2x_resumable_thread* il2x_emulation_thread_create(size_t stack_cap)
{
	il2x_resumable_thread* t;

	il2x_resumable_init();
	t = (il2x_resumable_thread*)calloc(1, sizeof(il2x_resumable_thread));
	if (t == 0) return 0;
	if (stack_cap == 0) stack_cap = IL2X_RESUMABLE_DEFAULT_STACK;
	t->stack = (char*)malloc(stack_cap);
	if (t->stack == 0)
	{
		free(t);
		return 0;
	}
	t->stack_cap = stack_cap;
	t->alive = 1;
	t->deadline_ms = -1;
	/* Own PortableGC mutator + shadow chain; STW walks it while this thread is parked. */
	t->gc_thread = il2x_gc_emulation_create_mutator();
	if (t->gc_thread == 0)
	{
		free(t->stack);
		free(t);
		return 0;
	}
	t->all_next = il2x_emulation_all;
	il2x_emulation_all = t;
	return t;
}

void il2x_emulation_enqueue(il2x_resumable_thread* thread)
{
	if (thread == 0) return;
	/*
	 * A parked Sleep/Join/SYNC thread must not be marked ready by a stray enqueue; only the
	 * matching wake_* / wake_due_timers path clears wait then enqueues.
	 */
	if (thread->wait == IL2X_EMU_WAIT_SLEEP
		|| thread->wait == IL2X_EMU_WAIT_JOIN
		|| thread->wait == IL2X_EMU_WAIT_SYNC)
		return;
	thread->ready = 1;
	/* Driver threads are retried by il2x_resumable_invoke — never nested in the scheduler. */
	if (thread->driver_depth > 0) return;
	if (thread->in_queue) return;
	thread->in_queue = 1;
	thread->q_next = 0;
	if (il2x_emulation_ready_tail != 0) il2x_emulation_ready_tail->q_next = thread;
	else il2x_emulation_ready_head = thread;
	il2x_emulation_ready_tail = thread;
}

static il2x_resumable_thread* il2x_emulation_dequeue(void)
{
	il2x_resumable_thread* t = il2x_emulation_ready_head;
	if (t == 0) return 0;
	il2x_emulation_ready_head = t->q_next;
	if (il2x_emulation_ready_head == 0) il2x_emulation_ready_tail = 0;
	t->q_next = 0;
	t->in_queue = 0;
	return t;
}

int il2x_emulation_any_ready(void)
{
	il2x_resumable_thread* t;
	if (il2x_emulation_ready_head != 0) return 1;
	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		if (t->alive && t->ready && t->driver_depth > 0) return 1;
	}
	return 0;
}

int il2x_emulation_any_timer_waiters(void)
{
	il2x_resumable_thread* t;
	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		if (!t->alive) continue;
		/*
		 * Do not skip on ready: invoke drivers may keep ready=1 from an earlier enqueue
		 * while wait is still SLEEP/JOIN/SYNC (enqueue sets ready without clearing wait).
		 * Skipping them starves WaitHandles volatile spins that look for Sleep peers.
		 */
		if ((t->wait == IL2X_EMU_WAIT_SLEEP || t->wait == IL2X_EMU_WAIT_JOIN || t->wait == IL2X_EMU_WAIT_SYNC)
			&& t->deadline_ms >= 0)
			return 1;
	}
	return 0;
}

/*
 * Sleep/Join with a finite deadline — used for idle clock busy-wait. Not Monitor.Wait SYNC
 * timers: yielding the Pulse holder for those starves Monitors.
 */
static int il2x_emulation_any_sleep_join_timers(void)
{
	il2x_resumable_thread* t;
	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		if (!t->alive) continue;
		if ((t->wait == IL2X_EMU_WAIT_SLEEP || t->wait == IL2X_EMU_WAIT_JOIN) && t->deadline_ms >= 0)
			return 1;
	}
	return 0;
}

/*
 * Milliseconds until the soonest Sleep/Join/SYNC deadline, or -1 if none.
 * Used so short Timer/Monitor.Wait SYNC deadlines still idle under Yield spin
 * (Async CancelAfter), while long TryEnter SYNC waits do not starve Thread.Start
 * (Monitors Sleep(20)+Set).
 */
static il2x_i64 il2x_emulation_soonest_timer_gap_ms(void)
{
	il2x_resumable_thread* t;
	il2x_i64 now = il2x_emulation_now_ms();
	il2x_i64 next = -1;
	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		il2x_i64 gap;
		if (!t->alive) continue;
		if (t->deadline_ms < 0) continue;
		if (t->wait != IL2X_EMU_WAIT_JOIN && t->wait != IL2X_EMU_WAIT_SLEEP && t->wait != IL2X_EMU_WAIT_SYNC)
			continue;
		gap = t->deadline_ms - now;
		if (gap < 0) gap = 0;
		if (next < 0 || gap < next) next = gap;
	}
	return next;
}

/* Idle for near-term timers even when Yield spinners exist; skip long SYNC-only gaps. */
#define IL2X_EMU_NEAR_TIMER_MS 250

/*
 * Wake due timers. Sleep/Join before SYNC so a short Sleep that releases a monitor
 * runs before a longer TryEnter deadline that became due in the same idle window
 * (Monitors: Sleep(20)+Set vs TryEnter(10000) timing out together).
 */
static int il2x_emulation_wake_due_timers_kind(il2x_i64 now, int sync_kind)
{
	il2x_resumable_thread* t;
	int n = 0;

	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		if (!t->alive) continue;
		if (t->deadline_ms < 0) continue;
		/* Timed waiters: do not skip on ready (drivers may be ready while still SLEEP/JOIN). */
		if (t->wait != IL2X_EMU_WAIT_JOIN && t->wait != IL2X_EMU_WAIT_SLEEP && t->wait != IL2X_EMU_WAIT_SYNC)
			continue;
		if (sync_kind)
		{
			if (t->wait != IL2X_EMU_WAIT_SYNC) continue;
		}
		else if (t->wait == IL2X_EMU_WAIT_SYNC)
		{
			continue;
		}
		if (t->wait == IL2X_EMU_WAIT_JOIN && t->join_finished != 0 && *t->join_finished)
		{
			/* finished wins over the deadline */
		}
		else if (now < t->deadline_ms) continue;

		if (t->wait == IL2X_EMU_WAIT_JOIN
			&& (t->join_finished == 0 || !*t->join_finished))
			t->join_timer_expired = 1;
		if (t->wait == IL2X_EMU_WAIT_SYNC)
			t->sync_timed_out = 1;
		t->wait = IL2X_EMU_WAIT_NONE;
		t->join_finished = 0;
		t->deadline_ms = -1;
		il2x_emulation_enqueue(t);
		++n;
	}
	return n;
}

int il2x_emulation_wake_due_timers(void)
{
	il2x_i64 now = il2x_emulation_now_ms();
	int n = il2x_emulation_wake_due_timers_kind(now, 0);
	/*
	 * If any Sleep/Join became due, let those threads run before SYNC timeouts.
	 * Otherwise a long TryEnter deadline that matured in the same idle window can
	 * fail before Sleep(20)+Set releases the monitor (Monitors TryEnter(10000)).
	 */
	if (n != 0) return n;
	return il2x_emulation_wake_due_timers_kind(now, 1);
}

void il2x_emulation_idle_until_deadline(void)
{
	il2x_resumable_thread* t;
	il2x_i64 next = -1;
	il2x_i64 now;

	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		/*
		 * Do not skip ready: drivers may keep ready=1 while wait is still SLEEP/JOIN/SYNC.
		 * Skipping them made idle wait for a longer SYNC TryEnter deadline instead of
		 * Sleep(20), so TryEnter(10000) timed out before release.Set (Monitors).
		 */
		if (!t->alive) continue;
		if (t->deadline_ms < 0) continue;
		if (t->wait != IL2X_EMU_WAIT_JOIN && t->wait != IL2X_EMU_WAIT_SLEEP && t->wait != IL2X_EMU_WAIT_SYNC)
			continue;
		if (next < 0 || t->deadline_ms < next) next = t->deadline_ms;
	}
	if (next < 0) return;

	/* Clock busy-wait — not emscripten_sleep (needs Asyncify; removed from fastcomp). */
	now = il2x_emulation_now_ms();
	while (now < next) now = il2x_emulation_now_ms();
}

void il2x_emulation_wake_join(il2x_bool* finished)
{
	il2x_resumable_thread* t;
	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		if (!t->alive) continue;
		if (t->wait != IL2X_EMU_WAIT_JOIN) continue;
		if (t->join_finished != finished) continue;
		t->wait = IL2X_EMU_WAIT_NONE;
		t->join_finished = 0;
		t->deadline_ms = -1;
		il2x_emulation_enqueue(t);
	}
}

int il2x_emulation_take_blocked(void)
{
	int v = il2x_emulation_blocked_sticky;
	il2x_emulation_blocked_sticky = 0;
	return v;
}

int il2x_emulation_blocked_pending(void)
{
	return il2x_emulation_blocked_sticky;
}

void il2x_emulation_wake_thread(il2x_resumable_thread* thread)
{
	if (thread == 0 || !thread->alive) return;
	thread->wait = IL2X_EMU_WAIT_NONE;
	thread->deadline_ms = -1;
	thread->sync_timed_out = 0;
	il2x_emulation_enqueue(thread);
}

void il2x_emulation_wake_sync_any(void)
{
	il2x_resumable_thread* t;
	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		if (!t->alive) continue;
		if (t->wait != IL2X_EMU_WAIT_SYNC) continue;
		/* sync_phase ANY == 5 (il2x_sync.c); avoid including sync.h here. */
		if (t->sync_phase != 5) continue;
		il2x_emulation_wake_thread(t);
	}
}

void il2x_emulation_wake_static_init(void)
{
	il2x_resumable_thread* t;
	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		if (!t->alive) continue;
		if (t->wait != IL2X_EMU_WAIT_SYNC) continue;
		/* sync_phase STATIC_INIT == 6 (il2x_sync.c / runtime static init). */
		if (t->sync_phase != 6) continue;
		il2x_emulation_wake_thread(t);
	}
}

int il2x_emulation_park_sync(il2x_i64 deadline_ms)
{
	il2x_resumable_thread* t = il2x_resumable_self;

	if (t == 0)
	{
		fputs("IL2X: sync park without logical thread\n", stderr);
		exit(1);
	}
	t->ready = 0;
	t->wait = IL2X_EMU_WAIT_SYNC;
	t->deadline_ms = deadline_ms;
	il2x_emulation_blocked_sticky = 1;
	return 1;
}

void il2x_emulation_set_bootstrap(int on)
{
	il2x_emulation_bootstrap_flag = on ? 1 : 0;
}

int il2x_emulation_bootstrap_push(void)
{
	return il2x_emulation_bootstrap_flag;
}

int il2x_emulation_park_join(il2x_bool* finished, il2x_i32 timeout_ms)
{
	il2x_resumable_thread* t = il2x_resumable_self;

	if (finished != 0 && *finished) return 0;
	if (timeout_ms == 0) return 0;
	if (t == 0)
	{
		fputs("IL2X: join park without logical thread\n", stderr);
		exit(1);
	}

	t->ready = 0;
	t->wait = IL2X_EMU_WAIT_JOIN;
	t->join_finished = finished;
	if (timeout_ms < 0) t->deadline_ms = -1;
	else t->deadline_ms = il2x_emulation_now_ms() + (il2x_i64)timeout_ms;
	il2x_emulation_blocked_sticky = 1;
	return 1;
}

static int il2x_emulation_other_runnable(il2x_resumable_thread* self)
{
	il2x_resumable_thread* o;
	for (o = il2x_emulation_all; o != 0; o = o->all_next)
	{
		if (o == self || !o->alive || o->top == 0) continue;
		/*
		 * Peers already on YIELD are cooperatively queued — counting them as runnable
		 * makes every spinner re-yield to every other spinner (Monitors/Tasks livelock).
		 * Sleep/Join handoff is a separate park_yield path.
		 */
		if (o->wait == IL2X_EMU_WAIT_YIELD) continue;
		/*
		 * Sleep/Join/SYNC waiters are not runnable even if ready was left set (enqueue
		 * refuses them, but a prior wake can leave ready=1 until park clears it).
		 */
		if (o->wait == IL2X_EMU_WAIT_SLEEP || o->wait == IL2X_EMU_WAIT_JOIN || o->wait == IL2X_EMU_WAIT_SYNC)
			continue;
		/*
		 * Parked invoke drivers (Sleep(0)/Yield cleared wait to NONE, ready=0) are resumed
		 * when scheduler_run returns — not by dequeue. Counting them as runnable makes
		 * AllocWorker re-enqueue forever and never drain to requeue the driver
		 * (GcThreadAttachStress).
		 */
		if (o->driver_depth > 0 && !o->ready) continue;
		/*
		 * Only peers that can actually be scheduled. Counting wait==NONE with
		 * ready==0 && !in_queue made every spinner re-yield forever while the
		 * "runnable" peer never got enqueued (Monitors/Tasks/Async livelock).
		 */
		if (o->ready || o->in_queue) return 1;
	}
	return 0;
}

/* True when an invoke driver is parked and needs peers to return to the scheduler. */
static int il2x_emulation_parked_driver(il2x_resumable_thread* self)
{
	il2x_resumable_thread* o;
	for (o = il2x_emulation_all; o != 0; o = o->all_next)
	{
		if (o == self || !o->alive) continue;
		if (o->driver_depth > 0 && !o->ready) return 1;
	}
	return 0;
}

static int il2x_emulation_waiting_driver(il2x_resumable_thread* self)
{
	il2x_resumable_thread* o;
	for (o = il2x_emulation_all; o != 0; o = o->all_next)
	{
		if (o == self || !o->alive) continue;
		/*
		 * Only Yield/Sleep/Join — not SYNC. Treating Monitor.Wait as a spin handoff
		 * starves the Pulse side (Monitors regression).
		 */
		if (o->driver_depth > 0
			&& (o->wait == IL2X_EMU_WAIT_YIELD
				|| o->wait == IL2X_EMU_WAIT_SLEEP
				|| o->wait == IL2X_EMU_WAIT_JOIN))
			return 1;
	}
	return 0;
}

/* After idle wakes timers, put non-waiting threads back on the ready queue. */
static void il2x_emulation_requeue_runnable(void)
{
	il2x_resumable_thread* t;
	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		if (!t->alive || t->top == 0) continue;
		if (t->wait == IL2X_EMU_WAIT_JOIN || t->wait == IL2X_EMU_WAIT_SLEEP || t->wait == IL2X_EMU_WAIT_SYNC)
			continue;
		t->wait = IL2X_EMU_WAIT_NONE;
		if (t->driver_depth > 0)
		{
			t->ready = 1;
			continue;
		}
		if (!t->in_queue) il2x_emulation_enqueue(t);
	}
}

static int il2x_emulation_any_sleep_waiters(void)
{
	il2x_resumable_thread* t;
	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		/* Same as idle/timers: do not skip ready while wait is still SLEEP. */
		if (!t->alive) continue;
		if (t->wait == IL2X_EMU_WAIT_SLEEP && t->deadline_ms >= 0)
			return 1;
	}
	return 0;
}

/*
 * An invoke driver that yielded (Thread.Yield, Sleep(0)). It is not on the ready queue: it
 * runs again when the queue drains, so a loop that never parks has to step aside for it.
 */
static int il2x_emulation_yielded_driver(il2x_resumable_thread* self)
{
	il2x_resumable_thread* o;
	for (o = il2x_emulation_all; o != 0; o = o->all_next)
	{
		if (o == self || !o->alive) continue;
		if (o->driver_depth > 0 && !o->ready
			&& (o->wait == IL2X_EMU_WAIT_NONE || o->wait == IL2X_EMU_WAIT_YIELD))
			return 1;
	}
	return 0;
}

void il2x_emulation_spin_tick(void)
{
	static unsigned il2x_emulation_spin_count;
	il2x_resumable_thread* t;
	/*
	 * Back-edge / Volatile.Read: hand off only for Sleep deadlines, other ready peers or a
	 * driver that yielded (GcThreadAttachStress: Main polls IsAlive with Sleep(0) while a
	 * worker allocates in a loop).
	 * Do NOT yield merely because someone Join-waits — that starves the joinee (Monitors/Tasks/Async).
	 */
	if ((++il2x_emulation_spin_count & 63u) != 0) return;
	t = il2x_resumable_self;
	if (t == 0) return;
	/*
	 * Not inside a call that native code or the runtime made (a callback, a static constructor):
	 * whoever runs next may make such a call too, and that one lies above this one on the C
	 * stack, so this thread could not continue before the other returns. Had it stepped aside
	 * here holding something the other spins on, neither would finish. Inside such a call a
	 * thread only gives way where it really waits. The main thread's entry point is a call too.
	 */
	if (t->driver_depth > (t == &il2x_resumable_main_thread ? 1 : 0)) return;
	if (!il2x_emulation_any_sleep_waiters() && !il2x_emulation_other_runnable(t)
		&& !il2x_emulation_yielded_driver(t))
		return;
	(void)il2x_emulation_park_yield();
}

int il2x_emulation_any_foreground_alive(void)
{
	il2x_resumable_thread* t;
	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		int background;
		/* Main is never a process-lifetime keeper (same as native foreground_count). */
		if (t == &il2x_resumable_main_thread) continue;
		if (!t->alive || t->top == 0) continue;
		/*
		 * Background if either the logical flag or the managed Thread._background says so.
		 * Do not let a stale managed false override is_background=1 (Finish clears
		 * background_flag; a collected/wrong flag read must not pin shutdown on a
		 * permanent Sleep(10) background worker).
		 */
		background = t->is_background;
		if (t->background_flag != 0 && *t->background_flag)
			background = 1;
		if (!background) return 1;
	}
	return 0;
}

void il2x_emulation_set_thread_background(il2x_bool* flag, int background)
{
	il2x_resumable_thread* t;
	if (flag == 0) return;
	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		if (t->background_flag == flag)
		{
			t->is_background = background ? 1 : 0;
			return;
		}
	}
}


int il2x_emulation_park_yield(void)
{
	il2x_resumable_thread* t = il2x_resumable_self;

	if (t == 0) return 0;
	/*
	 * A thread inside a call from native code (the main thread in Main) stepped aside and gets
	 * its turn when the queue is empty. Two threads that loop would each find the other ready
	 * and go back into the queue, which then never is empty: this one leaves it instead, as the
	 * only looping thread does below, and comes back with the others when the queue has drained.
	 */
	if (t->driver_depth == 0 && il2x_emulation_yielded_driver(t))
	{
		t->ready = 0;
		t->wait = IL2X_EMU_WAIT_YIELD;
		t->deadline_ms = -1;
		il2x_emulation_blocked_sticky = 1;
		return 1;
	}
	if (il2x_emulation_other_runnable(t))
	{
		/*
		 * Leave the ready queue so the scheduler runs peers first, then re-enter
		 * this thread at the end (cooperative yield).
		 *
		 * Invoke drivers must never enqueue: scheduler_run returns when
		 * previous->ready is set (would skip every peer).
		 */
		t->ready = 0;
		t->wait = IL2X_EMU_WAIT_YIELD;
		t->deadline_ms = -1;
		if (t->driver_depth == 0)
			il2x_emulation_enqueue(t);
		il2x_emulation_blocked_sticky = 1;
		return 1;
	}
	/*
	 * No peer worker is runnable, but an invoke driver is parked (Sleep/Join/Yield or
	 * Sleep(0) with wait cleared). Park without enqueue so the queue drains and
	 * requeue_runnable sets the driver's ready flag — otherwise AllocWorker never
	 * returns to Main (GcThreadAttachStress).
	 */
	if (t->driver_depth == 0
		&& (il2x_emulation_waiting_driver(t) || il2x_emulation_parked_driver(t)))
	{
		t->ready = 0;
		t->wait = IL2X_EMU_WAIT_YIELD;
		t->deadline_ms = -1;
		il2x_emulation_blocked_sticky = 1;
		return 1;
	}
	/*
	 * Sleep deadline pending: return so idle/wake can run. Not Join — yielding the
	 * joinee because the joiner is waiting never completes the Join.
	 */
	if (il2x_emulation_any_sleep_waiters())
	{
		t->ready = 0;
		t->wait = IL2X_EMU_WAIT_YIELD;
		t->deadline_ms = -1;
		if (t->driver_depth == 0)
			il2x_emulation_enqueue(t);
		il2x_emulation_blocked_sticky = 1;
		return 1;
	}
	return 0;
}

int il2x_emulation_park_sleep(il2x_i32 milliseconds)
{
	il2x_resumable_thread* t = il2x_resumable_self;

	if (milliseconds <= 0) return il2x_emulation_park_yield();
	if (t == 0)
	{
		fputs("IL2X: sleep park without logical thread\n", stderr);
		exit(1);
	}
	t->ready = 0;
	t->wait = IL2X_EMU_WAIT_SLEEP;
	t->join_finished = 0;
	t->deadline_ms = il2x_emulation_now_ms() + (il2x_i64)milliseconds;
	il2x_emulation_blocked_sticky = 1;
	return 1;
}

static void il2x_emulation_detach_gc(il2x_resumable_thread* t)
{
	if (t == 0 || t->gc_thread == 0) return;
	il2x_gc_emulation_detach(t->gc_thread);
	t->gc_thread = 0;
}

/*
 * Run managed frames on one logical thread at constant C/JS stack depth.
 * Emit returns CONTINUE instead of nesting top->fn; when a frame returns OK we mark it
 * PC_DONE and resume its caller so it can read il2x_ret and pop.
 *
 * CONTINUE detaches the caller's setjmp before returning, so a throw inside the callee
 * cannot longjmp into the caller. Install a drive-level exception frame around each
 * fn() so uncaught throws become EXCEPTION status; then mark the callee PC_EXCEPTION and
 * re-enter the caller, which re-arms its tries and rethrows.
 *
 * The frame is armed with one setjmp that stays valid for every later fn() of this call, and
 * again only after a throw landed. Emscripten keeps the setjmps of a C invocation in a table
 * that it searches from the start and that only grows until the function returns, so a setjmp
 * per fn() makes a thread that runs long without parking quadratic (200000 awaits in a loop).
 *
 * entry != 0: stop when that frame returns OK/EXCEPTION (il2x_resumable_invoke).
 * entry == 0: stop when the current top returns OK with no caller, or on BLOCKED/EXCEPTION.
 */
static int il2x_emulation_drive(il2x_resumable_thread* t, il2x_resumable_frame* entry)
{
	/* volatile: set between the setjmp and a throw that lands on it */
	il2x_resumable_frame* volatile run = 0;
	volatile int armed = 0;
	il2x_resumable_frame* next;
	il2x_exception_frame drive_catch;
	int r;

	memset(&drive_catch, 0, sizeof(drive_catch));
	drive_catch.previous = il2x_exception_frame_top;

	for (;;)
	{
		if (run == 0)
		{
			run = t->top;
			if (run == 0) return IL2X_RESUMABLE_OK;
		}

		drive_catch.gc_shadow = il2x_gc_shadow_checkpoint();
		il2x_exception_frame_top = &drive_catch;
		if (!armed && setjmp(drive_catch.context) != 0)
		{
			/* Uncaught throw from run->fn (or below) landed here; il2x_throw unlinked the frame. */
			armed = 0;
			if (il2x_exception_frame_top == &drive_catch)
				il2x_exception_frame_top = drive_catch.previous;
			r = IL2X_RESUMABLE_EXCEPTION;
		}
		else
		{
			armed = 1;
			r = run->fn(run);
			if (il2x_exception_frame_top == &drive_catch)
				il2x_exception_frame_top = drive_catch.previous;
		}

		if (r == IL2X_RESUMABLE_CONTINUE)
		{
			/* New top was pushed; drive it next without nesting. */
			run = 0;
			continue;
		}

		if (r == IL2X_RESUMABLE_BLOCKED)
			return r;

		if (r == IL2X_RESUMABLE_EXCEPTION)
		{
			/*
			 * The frame is dead, and so is a callee frame it pushed before it threw (a null check
			 * of the arguments). The throw restored the shadow stack to what it was when this
			 * frame was entered, which for a frame that was resumed is its own shadow frame:
			 * unlink it before the caller re-arms its try frames and records the shadow top.
			 */
			while (t->top != 0 && (char*)t->top > (char*)run) il2x_resumable_pop();
			il2x_gc_emulation_trim_shadow(run, t->stack + t->stack_cap);
			if (entry != 0 && run == entry)
				return IL2X_RESUMABLE_EXCEPTION;
			next = run->caller;
			if (next == 0)
				return IL2X_RESUMABLE_EXCEPTION;
			/* Leave the failed callee on the stack; caller resume pops + rethrows. */
			run->pc = IL2X_RESUMABLE_PC_EXCEPTION;
			run = next;
			continue;
		}

		/* OK */
		if (entry != 0 && run == entry)
			return IL2X_RESUMABLE_OK;

		if (run == t->top)
		{
			next = run->caller;
			if (next == 0)
				return IL2X_RESUMABLE_OK;
			run->pc = IL2X_RESUMABLE_PC_DONE;
			run = next;
			continue;
		}

		/* OK from a non-top frame (should be rare); restart from current top. */
		run = 0;
	}
}

static void il2x_emulation_handle_frame_result(il2x_resumable_thread* t, int r)
{
	if (r == IL2X_RESUMABLE_OK)
	{
		if (t->top != 0 && t->top->caller != 0)
		{
			il2x_resumable_pop();
			il2x_emulation_enqueue(t);
		}
		else
		{
			if (t->top != 0) il2x_resumable_pop();
			t->alive = 0;
			t->ready = 0;
			t->wait = IL2X_EMU_WAIT_NONE;
#if defined(IL2X_THREAD_STATICS)
			/* the thread static fields of the thread that ended: t is the thread that just ran */
			if (t != &il2x_resumable_main_thread && t == il2x_resumable_self) il2x_thread_statics_release();
#endif
			/* Drop this logical mutator from STW walks once its managed stack is empty. */
			il2x_emulation_detach_gc(t);
			/*
			 * Free the frame stack. GcThreadAttachStress starts hundreds of short-lived
			 * workers; keeping 1MiB each would exhaust the 256MiB asm.js heap.
			 */
			if (t != &il2x_resumable_main_thread && t->stack != 0)
			{
				free(t->stack);
				t->stack = 0;
				t->stack_cap = 0;
				t->stack_used = 0;
			}
		}
		return;
	}
	if (r == IL2X_RESUMABLE_BLOCKED)
	{
		if (t->wait == IL2X_EMU_WAIT_YIELD)
			t->wait = IL2X_EMU_WAIT_NONE;
		return;
	}
	if (r == IL2X_RESUMABLE_EXCEPTION)
	{
		fputs("IL2X: unhandled exception on emulated thread\n", stderr);
		exit(IL2X_UNHANDLED_EXCEPTION_EXIT_CODE);
	}
}

void il2x_emulation_scheduler_run(void)
{
	il2x_resumable_thread* previous = il2x_resumable_self;
	il2x_resumable_thread* t;
	int r;

	for (;;)
	{
		/*
		 * Prefer returning to an outer invoke driver once it is runnable again
		 * (timed Join/Sleep done, or a Join peer finished). Otherwise a Yield
		 * spinner can keep the ready queue non-empty forever. Check before
		 * dequeue so we do not orphan a ready worker.
		 */
		if (previous != 0 && previous->driver_depth > 0 && previous->ready)
			break;

		/*
		 * Process shutdown calls us with no invoke driver (main driver_depth==0).
		 * A background Sleep(10) loop would otherwise keep the ready/timer cycle
		 * forever and never return to il2x_thread_shutdown.
		 */
		if ((previous == 0 || previous->driver_depth == 0) && !il2x_emulation_any_foreground_alive())
			break;

		/*
		 * Yield loops can keep the ready queue non-empty forever (WaitHandles readers
		 * spinning on Thread.Yield). Still wake Sleep/Join deadlines when due so the
		 * sleeper is not starved.
		 */
		if (il2x_emulation_any_timer_waiters())
			(void)il2x_emulation_wake_due_timers();

		/*
		 * After waking a Sleep deadline, return to the invoke driver before driving a
		 * spinner. Otherwise spin_tick no longer sees a SLEEP waiter and the worker
		 * never returns BLOCKED (WaitHandles: Sleep(30) then set Stop never runs).
		 */
		if (previous != 0 && previous->driver_depth > 0 && previous->ready)
			break;

		t = il2x_emulation_dequeue();
		if (t == 0)
		{
			/*
			 * Near-term timers (Sleep/Join or short SYNC such as Timer CancelAfter) must
			 * idle even when Yield spinners exist. Long SYNC-only gaps (TryEnter(10000))
			 * must not: a yield after Thread.Start would wait 10s before Sleep+Set
			 * (Monitors). Prefer requeue of Yield/drivers when the soonest gap is far.
			 */
			if (il2x_emulation_any_sleep_join_timers()
				|| (il2x_emulation_soonest_timer_gap_ms() >= 0
					&& il2x_emulation_soonest_timer_gap_ms() <= IL2X_EMU_NEAR_TIMER_MS))
			{
				il2x_emulation_idle_until_deadline();
				il2x_emulation_wake_due_timers();
				il2x_emulation_requeue_runnable();
			}
			else
			{
				il2x_emulation_requeue_runnable();
				if (previous != 0 && previous->driver_depth > 0 && previous->ready)
				{
					/* Driver can continue (Monitors after Start); skip long SYNC idle. */
				}
				else if (il2x_emulation_ready_head == 0 && il2x_emulation_any_timer_waiters())
				{
					il2x_emulation_idle_until_deadline();
					il2x_emulation_wake_due_timers();
					il2x_emulation_requeue_runnable();
				}
			}
			if (previous != 0 && previous->driver_depth > 0 && previous->ready)
				break;
			if ((previous == 0 || previous->driver_depth == 0) && !il2x_emulation_any_foreground_alive())
				break;
			if (il2x_emulation_ready_head == 0)
				break;
			continue;
		}
		if (t->driver_depth > 0)
		{
			t->ready = 1;
			continue;
		}

		il2x_emulation_switch(t);
		if (t->top == 0 || !t->alive)
		{
			t->ready = 0;
			continue;
		}
		r = il2x_emulation_drive(t, 0);
		il2x_emulation_handle_frame_result(t, r);
	}

	il2x_emulation_switch(previous);
}

int il2x_resumable_invoke(il2x_resumable_frame* frame)
{
	int r;
	il2x_resumable_thread* t;

	il2x_resumable_init();
	t = il2x_resumable_self;
	++t->driver_depth;

	for (;;)
	{
		r = il2x_emulation_drive(t, frame);
		if (r != IL2X_RESUMABLE_BLOCKED)
		{
			--t->driver_depth;
			return r;
		}

		if (t->wait == IL2X_EMU_WAIT_YIELD)
			t->wait = IL2X_EMU_WAIT_NONE;

		il2x_emulation_scheduler_run();

		while (!t->ready)
		{
			if (il2x_emulation_any_sleep_join_timers()
				|| (il2x_emulation_soonest_timer_gap_ms() >= 0
					&& il2x_emulation_soonest_timer_gap_ms() <= IL2X_EMU_NEAR_TIMER_MS))
			{
				il2x_emulation_idle_until_deadline();
				il2x_emulation_wake_due_timers();
				il2x_emulation_requeue_runnable();
				il2x_emulation_scheduler_run();
				continue;
			}
			il2x_emulation_requeue_runnable();
			if (t->ready || il2x_emulation_any_ready())
			{
				if (!t->ready) il2x_emulation_scheduler_run();
				continue;
			}
			if (il2x_emulation_any_timer_waiters())
			{
				il2x_emulation_idle_until_deadline();
				il2x_emulation_wake_due_timers();
				il2x_emulation_requeue_runnable();
				il2x_emulation_scheduler_run();
				continue;
			}
			fputs("IL2X: deadlock — no ready emulated threads\n", stderr);
			exit(1);
		}
		t->ready = 0;
		il2x_emulation_switch(t);
	}
}

int il2x_resumable_run(il2x_resumable_fn fn, size_t frame_bytes)
{
	il2x_resumable_frame* frame;
	int r;

	il2x_resumable_init();
	frame = il2x_resumable_push(fn, frame_bytes);
	r = il2x_resumable_invoke(frame);
	if (r == IL2X_RESUMABLE_OK || r == IL2X_RESUMABLE_EXCEPTION)
		il2x_resumable_pop();
	return r;
}

#endif /* IL2X_THREAD_EMULATION */
