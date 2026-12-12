#include "il2x_resumable.h"

#if defined(IL2X_THREAD_EMULATION)

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

static il2x_resumable_thread il2x_resumable_main_thread;
static il2x_resumable_thread* il2x_resumable_self = 0;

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
	il2x_resumable_self = &il2x_resumable_main_thread;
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
	/* bump allocator: rewind to the start of this frame */
	t->stack_used = (size_t)((char*)frame - t->stack);
}

int il2x_resumable_run(il2x_resumable_fn fn, size_t frame_bytes)
{
	il2x_resumable_frame* frame;
	int r;

	/* May nest on an existing thread stack (cctor while a managed frame is active). */
	il2x_resumable_init();
	frame = il2x_resumable_push(fn, frame_bytes);
	for (;;)
	{
		r = frame->fn(frame);
		if (r == IL2X_RESUMABLE_OK)
		{
			il2x_resumable_pop();
			return IL2X_RESUMABLE_OK;
		}
		if (r == IL2X_RESUMABLE_EXCEPTION)
		{
			il2x_resumable_pop();
			return IL2X_RESUMABLE_EXCEPTION;
		}
		/* BLOCKED: type-init waiters will park via the scheduler once it exists. */
		fputs("IL2X: resumable frame blocked without a scheduler\n", stderr);
		exit(1);
	}
}

#endif /* IL2X_THREAD_EMULATION */
