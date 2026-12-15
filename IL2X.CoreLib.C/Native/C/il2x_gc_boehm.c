/*
 * IL2X GC backend: Boehm-Demers-Weiser conservative collector (3rdParty/bdwgc).
 *
 * Built only on the Boehm allow-list: Windows, macOS, and Linux (desktop PC).
 * Every hosted target (WASM, asm.js, NaCl, PNaCl) uses PortableGC (or none) and never links this file.
 *
 * For programs that start threads (IL2X_THREADS) the collector is built with thread support. Threads are
 * created by the runtime, not by the wrappers of the collector, and register themselves.
 */
#include "il2x_gc.h"

#include <string.h>

#if defined(IL2X_THREADS)
#if !defined(GC_THREADS)
#define GC_THREADS 1
#endif
/* keeps the collector from declaring its thread creation wrappers, for which it includes the system headers */
#define GC_NO_THREAD_DECLS 1
#define GC_NO_THREAD_REDIRECTS 1
#endif

#include <gc.h>
#include <gc_mark.h>

#include <stdio.h>
#include <stdlib.h>

/*
 * Weak slots (il2x_gc.h). The collector scans every object for anything that looks like a pointer, so a
 * slot holds its target with all bits inverted, and so does the list of the slots, which must not keep
 * the owners alive either.
 *
 * The collector tells when it has finished marking, with the world still stopped and its lock held
 * (GC_EVENT_MARK_END). That is where the slots of freed targets are emptied and the slots of freed owners
 * leave the list. Nothing may be allocated there, not even with malloc: a stopped thread can be inside
 * malloc. So the list only changes under the lock of the collector, where no collection can start, and
 * a slot is read under it for the same reason: the target cannot be freed between reading the slot and
 * returning the pointer, and from then on the collector finds it on the stack of the caller.
 */
#define IL2X_GC_HIDE(pointer) ((void*)~(size_t)(pointer))

static void** il2x_gc_weak_slots;
static size_t il2x_gc_weak_count;
static size_t il2x_gc_weak_capacity;

/* Whether the collection that has just marked keeps this: it is marked, or it is not a collected object at all. */
static int il2x_gc_weak_is_kept(void* pointer)
{
	void* object = GC_base(pointer);
	return object == 0 || GC_is_marked(object);
}

static void il2x_gc_weak_process(void)
{
	size_t i;
	size_t kept = 0;
	for (i = 0; i != il2x_gc_weak_count; ++i)
	{
		void** slot = (void**)IL2X_GC_HIDE(il2x_gc_weak_slots[i]);
		if (!il2x_gc_weak_is_kept(slot)) continue; /* the owner is freed, slot and all */
		if (*slot != 0 && !il2x_gc_weak_is_kept(IL2X_GC_HIDE(*slot))) *slot = 0;
		il2x_gc_weak_slots[kept++] = IL2X_GC_HIDE(slot);
	}
	il2x_gc_weak_count = kept;
}

static void GC_CALLBACK il2x_gc_on_collection_event(GC_EventType event)
{
	if (event == GC_EVENT_MARK_END && il2x_gc_weak_count != 0) il2x_gc_weak_process();
}

static void* GC_CALLBACK il2x_gc_weak_add_locked(void* slot)
{
	if (il2x_gc_weak_count == il2x_gc_weak_capacity)
	{
		size_t capacity = il2x_gc_weak_capacity == 0 ? 64 : il2x_gc_weak_capacity * 2;
		void** grown = (void**)realloc(il2x_gc_weak_slots, capacity * sizeof(void*));
		if (grown == 0)
		{
			fprintf(stderr, "BoehmGC: out of memory for the list of weak references - aborting\n");
			fflush(stderr);
			abort();
		}
		il2x_gc_weak_slots = grown;
		il2x_gc_weak_capacity = capacity;
	}
	il2x_gc_weak_slots[il2x_gc_weak_count++] = IL2X_GC_HIDE(slot);
	return 0;
}

static void* GC_CALLBACK il2x_gc_weak_get_locked(void* slot)
{
	void* hidden = *(void**)slot;
	return hidden == 0 ? 0 : IL2X_GC_HIDE(hidden);
}

void il2x_gc_weak_add(void* slot)
{
	GC_call_with_alloc_lock(il2x_gc_weak_add_locked, slot);
}

void il2x_gc_weak_set(void* slot, void* target)
{
	*(void**)slot = target == 0 ? 0 : IL2X_GC_HIDE(target);
}

void* il2x_gc_weak_get(void* slot)
{
	return GC_call_with_alloc_lock(il2x_gc_weak_get_locked, slot);
}

void il2x_gc_init(void)
{
	GC_INIT();
#if defined(IL2X_THREADS) && defined(GC_THREADS)
	GC_allow_register_threads();
#endif
	GC_set_on_collection_event(il2x_gc_on_collection_event);
}

void il2x_gc_shutdown(void)
{
}

void* il2x_gc_alloc(size_t size)
{
	return GC_MALLOC(size);
}

void* il2x_gc_alloc_atomic(size_t size)
{
	/* atomic memory is not cleared by the collector */
	void* memory = GC_MALLOC_ATOMIC(size);
	if (memory != 0) memset(memory, 0, size);
	return memory;
}

void* il2x_gc_alloc_refs(size_t size)
{
	return GC_MALLOC(size);
}

void* il2x_gc_alloc_raw(size_t size, const il2x_u32* ref_offsets, il2x_u32 ref_count)
{
	(void)ref_offsets;
	(void)ref_count;
	return GC_MALLOC(size);
}

void il2x_gc_add_roots(void* start, void* end)
{
	/* the collector scans the static data of the program on its own */
	(void)start;
	(void)end;
}

void il2x_gc_collect(void)
{
	GC_gcollect();
}

unsigned long il2x_gc_collection_count(void)
{
	return 0;
}

int il2x_gc_stress_active(void)
{
	return 0;
}

size_t il2x_gc_heap_size(void)
{
	return GC_get_heap_size();
}

il2x_bool il2x_gc_thread_attach(void)
{
#if defined(IL2X_THREADS) && defined(GC_THREADS)
	struct GC_stack_base base;
	return (il2x_bool)(GC_get_stack_base(&base) == GC_SUCCESS && GC_register_my_thread(&base) == GC_SUCCESS);
#else
	return 0;
#endif
}

il2x_bool il2x_gc_thread_attach_below(const volatile void* stack_marker)
{
	(void)stack_marker;
	return il2x_gc_thread_attach();
}

void il2x_gc_thread_detach(void)
{
#if defined(IL2X_THREADS) && defined(GC_THREADS)
	GC_unregister_my_thread();
#endif
}

void il2x_gc_suspend(void) { }
void il2x_gc_resume(void) { }
void* il2x_gc_shadow_checkpoint(void) { return 0; }
void il2x_gc_stress_wait_for_stw(void) { }
void il2x_gc_unwind_shadow(void* checkpoint) { (void)checkpoint; }
void il2x_gc_blocking_enter(void) { }
void il2x_gc_blocking_leave(void) { }
void il2x_gc_set_blocking_root(void* object) { (void)object; }
int il2x_gc_mutex_block_enter(void) { return 0; }
void il2x_gc_mutex_block_leave(int entered) { (void)entered; }
void il2x_gc_safepoint(void) { }
void* il2x_gc_emulation_current(void) { return 0; }
void* il2x_gc_emulation_create_mutator(void) { return 0; }
void il2x_gc_emulation_switch(void* leaving, void* entering) { (void)leaving; (void)entering; }
void il2x_gc_emulation_detach(void* thread) { (void)thread; }
void il2x_gc_emulation_trim_shadow(const void* low, const void* high) { (void)low; (void)high; }
void il2x_gc_emulation_retain(void* object) { (void)object; }
