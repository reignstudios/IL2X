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
	size_t align = sizeof(void*);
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

void il2x_resumable_pop(void)
{
	il2x_resumable_thread* t = il2x_resumable_self;
	il2x_resumable_frame* frame;
	if (t == 0 || t->top == 0) return;
	frame = t->top;
	t->top = frame->caller;
	t->stack_used = (size_t)((char*)frame - t->stack);
}

static void il2x_emulation_save_tls(il2x_resumable_thread* t)
{
	if (t == 0) return;
	t->thread_object = il2x_thread_get_object();
	t->saved_exc_frame = il2x_exception_frame_top;
	t->saved_exc_current = il2x_exception_current;
}

static void il2x_emulation_load_tls(il2x_resumable_thread* t)
{
	if (t == 0) return;
	il2x_thread_set_object(t->thread_object);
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
		if (!t->alive || t->ready) continue;
		if ((t->wait == IL2X_EMU_WAIT_SLEEP || t->wait == IL2X_EMU_WAIT_JOIN || t->wait == IL2X_EMU_WAIT_SYNC)
			&& t->deadline_ms >= 0)
			return 1;
	}
	return 0;
}

int il2x_emulation_wake_due_timers(void)
{
	il2x_resumable_thread* t;
	il2x_i64 now = il2x_emulation_now_ms();
	int n = 0;

	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		if (!t->alive || t->ready) continue;
		if (t->deadline_ms < 0) continue;
		if (t->wait == IL2X_EMU_WAIT_JOIN && t->join_finished != 0 && *t->join_finished)
		{
			/* finished wins over the deadline */
		}
		else if (now < t->deadline_ms) continue;

		if (t->wait == IL2X_EMU_WAIT_JOIN || t->wait == IL2X_EMU_WAIT_SLEEP || t->wait == IL2X_EMU_WAIT_SYNC)
		{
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
	}
	return n;
}

void il2x_emulation_idle_until_deadline(void)
{
	il2x_resumable_thread* t;
	il2x_i64 next = -1;
	il2x_i64 now;

	for (t = il2x_emulation_all; t != 0; t = t->all_next)
	{
		if (!t->alive || t->ready) continue;
		if (t->deadline_ms < 0) continue;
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
		/* Another logical thread still has work (ready, queued, or runnable). */
		if (o->ready || o->in_queue) return 1;
		if (o->wait == IL2X_EMU_WAIT_NONE) return 1;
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

int il2x_emulation_park_yield(void)
{
	il2x_resumable_thread* t = il2x_resumable_self;

	if (t == 0) return 0;
	if (il2x_emulation_other_runnable(t))
	{
		/*
		 * Leave the ready queue so the scheduler runs peers first, then re-enter
		 * this thread at the end (cooperative yield).
		 */
		t->ready = 0;
		t->wait = IL2X_EMU_WAIT_YIELD;
		t->deadline_ms = -1;
		il2x_emulation_enqueue(t);
		il2x_emulation_blocked_sticky = 1;
		return 1;
	}
	/*
	 * No peer is runnable, but a Join/Sleep deadline may be pending. Return to
	 * the scheduler so idle can fire; do not enqueue (would spin the scheduler).
	 */
	if (il2x_emulation_any_timer_waiters())
	{
		t->ready = 0;
		t->wait = IL2X_EMU_WAIT_YIELD;
		t->deadline_ms = -1;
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
			/* Drop this logical mutator from STW walks once its managed stack is empty. */
			il2x_emulation_detach_gc(t);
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

		t = il2x_emulation_dequeue();
		if (t == 0)
		{
			if (il2x_emulation_any_timer_waiters())
			{
				/* Prefer idle over Yield spinners so Join/Sleep deadlines fire. */
				il2x_emulation_idle_until_deadline();
				il2x_emulation_wake_due_timers();
				il2x_emulation_requeue_runnable();
			}
			else
			{
				/* No timers: promote Yield-parked workers so Join can finish. */
				il2x_emulation_requeue_runnable();
			}
			if (previous != 0 && previous->driver_depth > 0 && previous->ready)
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
		r = t->top->fn(t->top);
		il2x_emulation_handle_frame_result(t, r);
	}

	il2x_emulation_switch(previous);
}

int il2x_resumable_invoke(il2x_resumable_frame* frame)
{
	int r;
	il2x_resumable_thread* t;
	il2x_resumable_frame* top;

	il2x_resumable_init();
	t = il2x_resumable_self;
	++t->driver_depth;

	for (;;)
	{
		/*
		 * Always run the current top frame. A nested park (Main→Pool→Wait→CountWait) leaves an
		 * intermediate frame on top; re-entering the original entry frame would pop one level and
		 * skip the rest of the parked caller (Tasks: prints after CountdownEvent.Wait).
		 */
		top = t->top != 0 ? t->top : frame;
		r = top->fn(top);
		if (r == IL2X_RESUMABLE_BLOCKED)
		{
			if (t->wait == IL2X_EMU_WAIT_YIELD)
				t->wait = IL2X_EMU_WAIT_NONE;

			il2x_emulation_scheduler_run();

			while (!t->ready)
			{
				if (il2x_emulation_any_timer_waiters())
				{
					il2x_emulation_idle_until_deadline();
					il2x_emulation_wake_due_timers();
					il2x_emulation_requeue_runnable();
					il2x_emulation_scheduler_run();
					continue;
				}
				/* Promote Yield-parked peers before declaring deadlock. */
				il2x_emulation_requeue_runnable();
				if (il2x_emulation_any_ready())
				{
					il2x_emulation_scheduler_run();
					continue;
				}
				fputs("IL2X: deadlock — no ready emulated threads\n", stderr);
				exit(1);
			}
			t->ready = 0;
			il2x_emulation_switch(t);
			continue;
		}

		if (top == frame)
		{
			--t->driver_depth;
			return r;
		}

		/*
		 * Intermediate frame finished while the entry frame is still below it. Pop and keep
		 * running top toward the entry — do not enqueue (the driver continues synchronously).
		 */
		if (r == IL2X_RESUMABLE_EXCEPTION)
		{
			--t->driver_depth;
			return r;
		}
		il2x_resumable_pop();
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
