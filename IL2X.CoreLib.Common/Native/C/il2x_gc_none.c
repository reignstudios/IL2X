/*
 * IL2X GC backend: none. Memory comes from the C heap and is never reclaimed.
 * Useful for short lived programs, for bring-up on a new platform and to tell GC bugs from compiler bugs.
 */
#include "il2x_gc.h"

#include <stdlib.h>

#if defined(IL2X_THREADS)
/* the C heap is safe to use from several threads, the counter needs the locks of the runtime */
#include "il2x_runtime.h"
static il2x_mutex il2x_gc_none_mutex = IL2X_MUTEX_INIT;
#endif

static size_t il2x_gc_none_allocated;
/* what the calling thread has asked for so far (il2x_gc_thread_allocated) */
static IL2X_THREAD_LOCAL il2x_u64 il2x_gc_none_thread_allocated;

void il2x_gc_init(void)
{
}

void il2x_gc_shutdown(void)
{
}

void* il2x_gc_alloc(size_t size)
{
	void* memory = calloc(1, size != 0 ? size : 1);
	if (memory != 0)
	{
		il2x_gc_none_thread_allocated += size;
#if defined(IL2X_THREADS)
		il2x_mutex_lock(&il2x_gc_none_mutex);
		il2x_gc_none_allocated += size;
		il2x_mutex_unlock(&il2x_gc_none_mutex);
#else
		il2x_gc_none_allocated += size;
#endif
	}
	return memory;
}

void* il2x_gc_alloc_atomic(size_t size)
{
	return il2x_gc_alloc(size);
}

void* il2x_gc_alloc_refs(size_t size)
{
	return il2x_gc_alloc(size);
}

void* il2x_gc_alloc_raw(size_t size, const il2x_u32* ref_offsets, il2x_u32 ref_count)
{
	(void)ref_offsets;
	(void)ref_count;
	return il2x_gc_alloc(size);
}

void il2x_gc_add_roots(void* start, void* end)
{
	(void)start;
	(void)end;
}

#if defined(IL2X_THREAD_STATICS)
void* il2x_gc_alloc_roots(size_t size)
{
	return calloc(1, size != 0 ? size : sizeof(void*));
}

void il2x_gc_free_roots(void* block)
{
	free(block);
}
#endif

void il2x_gc_collect(void)
{
}

unsigned long il2x_gc_collection_count(void)
{
	return 0;
}

int il2x_gc_stress_active(void)
{
	return 0;
}

il2x_u64 il2x_gc_thread_allocated(void)
{
	return il2x_gc_none_thread_allocated;
}

size_t il2x_gc_heap_size(void)
{
	size_t allocated;
#if defined(IL2X_THREADS)
	il2x_mutex_lock(&il2x_gc_none_mutex);
	allocated = il2x_gc_none_allocated;
	il2x_mutex_unlock(&il2x_gc_none_mutex);
#else
	allocated = il2x_gc_none_allocated;
#endif
	return allocated;
}

#if defined(IL2X_WEAK_REFERENCES)
/* nothing is ever freed, so a weak slot is an ordinary pointer */
void il2x_gc_weak_add(void* slot) { (void)slot; }
void il2x_gc_weak_set(void* slot, void* target) { *(void**)slot = target; }
void* il2x_gc_weak_get(void* slot) { return *(void**)slot; }
void il2x_gc_ephemeron_add(void* key_slot, void* value_slot) { (void)key_slot; (void)value_slot; }
#if defined(IL2X_FINALIZERS)
void il2x_gc_weak_add_tracking(void* slot) { (void)slot; }
#endif
#endif

#if defined(IL2X_FINALIZERS)
/* nothing is ever found dead, so no finalizer is ever due */
volatile il2x_bool il2x_gc_finalizers_due = 0;
void il2x_gc_finalizer_add(void* object) { (void)object; }
void il2x_gc_finalizer_remove(void* object) { (void)object; }
void* il2x_gc_finalizer_take(void) { return 0; }
il2x_bool il2x_gc_finalizer_pending(void) { return 0; }
#endif

il2x_bool il2x_gc_thread_attach(void)
{
	return 1;
}

il2x_bool il2x_gc_thread_attach_below(const volatile void* stack_marker)
{
	(void)stack_marker;
	return 1;
}

void il2x_gc_thread_detach(void)
{
}

void il2x_gc_suspend(void) { }
void il2x_gc_resume(void) { }
void* il2x_gc_shadow_checkpoint(void) { return 0; }
void il2x_gc_unwind_shadow(void* checkpoint) { (void)checkpoint; }
void il2x_gc_blocking_enter(void) { }
void il2x_gc_blocking_leave(void) { }
void il2x_gc_set_blocking_root(void* object) { (void)object; }

void il2x_gc_callback_enter(il2x_gc_callback* saved)
{
	saved->blocking_root = 0;
	saved->blocking_depth = 0;
	saved->attached = 0;
}

void il2x_gc_callback_leave(il2x_gc_callback* saved) { (void)saved; }
int il2x_gc_mutex_block_enter(void) { return 0; }
void il2x_gc_mutex_block_leave(int entered) { (void)entered; }
void il2x_gc_safepoint(void) { }
void il2x_gc_stress_wait_for_stw(void) { }
void* il2x_gc_emulation_current(void) { return 0; }
void* il2x_gc_emulation_create_mutator(void) { return 0; }
void il2x_gc_emulation_switch(void* leaving, void* entering) { (void)leaving; (void)entering; }
void il2x_gc_emulation_detach(void* thread) { (void)thread; }
void il2x_gc_emulation_trim_shadow(const void* low, const void* high) { (void)low; (void)high; }
void il2x_gc_emulation_retain(void* object) { (void)object; }
