/*
 * IL2X resumable frames for asm.js thread emulation (IL2X_THREAD_EMULATION).
 * Each managed activation is a heap frame: locals + resume pc. Blocking returns
 * to the scheduler; later steps fill that in. Call/return without parking works now.
 */
#ifndef IL2X_RESUMABLE_H
#define IL2X_RESUMABLE_H

#include "il2x_runtime.h"

#if defined(IL2X_THREAD_EMULATION)

#define IL2X_RESUMABLE_OK 0
#define IL2X_RESUMABLE_BLOCKED 1
#define IL2X_RESUMABLE_EXCEPTION 2

typedef struct il2x_resumable_frame il2x_resumable_frame;

typedef int (*il2x_resumable_fn)(il2x_resumable_frame* frame);

struct il2x_resumable_frame
{
	il2x_resumable_fn fn;
	int pc;
	il2x_resumable_frame* caller;
};

typedef struct il2x_resumable_thread
{
	il2x_resumable_frame* top;
	char* stack;
	size_t stack_used;
	size_t stack_cap;
} il2x_resumable_thread;

/* Default 1 MiB per logical thread (plan decision 2); honor larger maxStackSize later. */
#define IL2X_RESUMABLE_DEFAULT_STACK ((size_t)1024 * 1024)

void il2x_resumable_init(void);
il2x_resumable_thread* il2x_resumable_current(void);
void il2x_resumable_set_current(il2x_resumable_thread* thread);

/* Bump-allocate a frame on the current thread's stack; links caller and becomes top. */
il2x_resumable_frame* il2x_resumable_push(il2x_resumable_fn fn, size_t bytes);
void il2x_resumable_pop(void);

/*
 * Run fn on a fresh frame until it returns OK (or exception). Used for main,
 * static constructors, and other sync native→managed entry until the scheduler lands.
 * Nested use (e.g. a cctor while another resumable method is active) pushes on the
 * current thread stack and runs to completion. BLOCKED without a scheduler is fatal;
 * when a scheduler exists, type-init waiters should park via return-to-scheduler
 * instead of nested run.
 */
int il2x_resumable_run(il2x_resumable_fn fn, size_t frame_bytes);

/*
 * Frame byte size for a resumable method (direct or via vtable). Generated when
 * ThreadEmulationEmit is on; direct calls can use sizeof(Name_frame) instead.
 */
size_t il2x_resumable_frame_bytes(il2x_resumable_fn fn);

#endif /* IL2X_THREAD_EMULATION */
#endif
