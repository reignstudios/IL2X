/*
 * IL2X resumable frames for asm.js thread emulation (IL2X_THREAD_EMULATION).
 * Each managed activation is a heap frame: locals + resume pc. Blocking returns
 * to the scheduler; the scheduler later re-enters the top frame.
 */
#ifndef IL2X_RESUMABLE_H
#define IL2X_RESUMABLE_H

#include "il2x_runtime.h"

#if defined(IL2X_THREAD_EMULATION)

#define IL2X_RESUMABLE_OK 0
#define IL2X_RESUMABLE_BLOCKED 1
#define IL2X_RESUMABLE_EXCEPTION 2
/* Caller pushed a callee; trampoline must run top without nesting C/JS frames. */
#define IL2X_RESUMABLE_CONTINUE 3
/* Callee finished; caller may read il2x_ret then pop (trampoline sets this pc). */
#define IL2X_RESUMABLE_PC_DONE (-1)
/* Callee ended with an uncaught throw; caller must pop then il2x_throw after re-arm. */
#define IL2X_RESUMABLE_PC_EXCEPTION (-2)

typedef struct il2x_resumable_frame il2x_resumable_frame;
typedef struct il2x_resumable_thread il2x_resumable_thread;

typedef int (*il2x_resumable_fn)(il2x_resumable_frame* frame);

struct il2x_resumable_frame
{
	il2x_resumable_fn fn;
	int pc;
	il2x_resumable_frame* caller;
};

typedef enum il2x_emulation_wait
{
	IL2X_EMU_WAIT_NONE = 0,
	IL2X_EMU_WAIT_JOIN = 1,
	IL2X_EMU_WAIT_SLEEP = 2,
	IL2X_EMU_WAIT_YIELD = 3,
	IL2X_EMU_WAIT_SYNC = 4
} il2x_emulation_wait;

struct il2x_resumable_thread
{
	il2x_resumable_frame* top;
	char* stack;
	size_t stack_used;
	size_t stack_cap;
	int alive;
	int ready;
	int in_queue;
	int driver_depth;
	il2x_emulation_wait wait;
	il2x_bool* join_finished;
	int join_timer_expired; /* timed Join woke on deadline, not on finish */
	il2x_i64 deadline_ms;
	il2x_i32 sync_id; /* Monitor owner id; distinct per logical thread */
	void* sync_waiter; /* heap il2x_sync_waiter while parked on sync */
	int sync_timed_out; /* WAIT_SYNC woke on deadline */
	int sync_phase; /* 0 none; see il2x_sync.c under EMULATION */
	il2x_i32 sync_saved_recursion;
	il2x_i32 sync_pulse_result;
	il2x_i32 sync_any_ticket;
	il2x_i64 sync_deadline_us; /* absolute sync wait deadline; -1 unlimited */
	/* Per-logical-thread static ctor bookkeeping (replaces TLS under one OS thread). */
	void* static_init_running;
	void* static_init_waiting;
	int is_background; /* mirrors Thread.IsBackground for shutdown */
	il2x_bool* background_flag; /* points at Thread._background while the worker is alive */
	il2x_object* thread_object;
#if defined(IL2X_THREAD_STATICS)
	char* thread_statics; /* il2x_thread_statics of this logical thread */
#endif
	il2x_exception_frame* saved_exc_frame;
	il2x_object* saved_exc_current;
	void* gc_thread; /* PortableGC il2x_gc_thread* for this logical thread */
	il2x_resumable_thread* all_next;
	il2x_resumable_thread* q_next;
};

#define IL2X_RESUMABLE_DEFAULT_STACK ((size_t)1024 * 1024)

void il2x_resumable_init(void);
il2x_resumable_thread* il2x_resumable_current(void);
void il2x_resumable_set_current(il2x_resumable_thread* thread);
il2x_resumable_frame* il2x_resumable_push(il2x_resumable_fn fn, size_t bytes);
void il2x_resumable_pop(void);
/*
 * Memory for localloc ('stackalloc') of the running frame: behind the frame on the stack of the logical
 * thread, so it is still there when the function comes back from a call (it returns to the driver for every
 * call, which is the end of anything it has on the C stack). Gone when the frame is popped.
 */
void* il2x_resumable_stack_alloc(size_t bytes, int zeroed);
int il2x_resumable_run(il2x_resumable_fn fn, size_t frame_bytes);
int il2x_resumable_invoke(il2x_resumable_frame* frame);
size_t il2x_resumable_frame_bytes(il2x_resumable_fn fn);

il2x_resumable_thread* il2x_emulation_thread_create(size_t stack_cap);
void il2x_emulation_switch(il2x_resumable_thread* thread);
void il2x_emulation_enqueue(il2x_resumable_thread* thread);
void il2x_emulation_scheduler_run(void);
int il2x_emulation_park_join(il2x_bool* finished, il2x_i32 timeout_ms);
int il2x_emulation_park_yield(void);
int il2x_emulation_park_sleep(il2x_i32 milliseconds);
int il2x_emulation_park_sync(il2x_i64 deadline_ms);
int il2x_emulation_take_blocked(void);
void il2x_emulation_wake_join(il2x_bool* finished);
void il2x_emulation_wake_thread(il2x_resumable_thread* thread);
void il2x_emulation_wake_sync_any(void);
/* Wake logical threads parked in il2x_static_init (sync_phase STATIC_INIT). */
void il2x_emulation_wake_static_init(void);
int il2x_emulation_bootstrap_push(void);
void il2x_emulation_set_bootstrap(int on);
il2x_i64 il2x_emulation_now_ms(void);
int il2x_emulation_wake_due_timers(void);
void il2x_emulation_idle_until_deadline(void);
int il2x_emulation_any_ready(void);
int il2x_emulation_any_timer_waiters(void);
int il2x_emulation_blocked_pending(void);
/* Occasional yield from the resumable coop poll so spin loops without allocs still hand off. */
void il2x_emulation_spin_tick(void);
/* True if any alive logical thread still has work and is not background. */
int il2x_emulation_any_foreground_alive(void);
/* Find the logical thread whose background_flag equals flag and set is_background. */
void il2x_emulation_set_thread_background(il2x_bool* flag, int background);

#endif /* IL2X_THREAD_EMULATION */
#endif
