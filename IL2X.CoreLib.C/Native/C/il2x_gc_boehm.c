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

#if defined(IL2X_WEAK_REFERENCES)
/*
 * Weak slots and ephemerons (il2x_gc.h). The collector scans every object for anything that looks like a
 * pointer, so a slot holds its target with all bits inverted, and so do the lists of the slots, which must
 * not keep the owners alive either.
 *
 * The collector tells when it has finished marking, with the world still stopped and its lock held
 * (GC_EVENT_MARK_END). That is where the values of ephemerons with a live key are marked, the slots of
 * freed targets are emptied and the slots of freed owners leave the lists. Nothing may be allocated there,
 * not even with malloc: a stopped thread can be inside malloc. So the lists only change under the lock of
 * the collector, where no collection can start, and a slot is read under it for the same reason: the target
 * cannot be freed between reading the slot and returning the pointer, and from then on the collector finds
 * it on the stack of the caller.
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

/*
 * Ephemerons. The collector knows nothing like them and has no way to go on marking from an object once
 * it has finished, so the values of live keys, and what they refer to, are marked here: object by object
 * with GC_set_mark_bit, taking every word of an object that points into a collected object for a
 * reference, as the collector does itself. Only objects the collector did not reach are gone through,
 * which is what hangs on a value and on nothing else.
 *
 * The objects that are marked but not gone through yet wait on a stack, which cannot grow where nothing
 * can be allocated. When it is full, objects are marked without being remembered, and afterwards every
 * marked object of the heap is gone through again, until nothing was left out. The stack is made larger
 * the next time an ephemeron is added.
 */
#define IL2X_GC_MARK_STACK_INITIAL ((size_t)4096)
#define IL2X_GC_KIND_ATOMIC 0 /* GC_I_PTRFREE: the kind of the objects of GC_MALLOC_ATOMIC */

typedef struct il2x_gc_ephemeron
{
	void* key;   /* both hidden: the addresses of the slots */
	void* value;
} il2x_gc_ephemeron;

static il2x_gc_ephemeron* il2x_gc_ephemerons;
static size_t il2x_gc_ephemeron_count;
static size_t il2x_gc_ephemeron_capacity;

static void** il2x_gc_mark_stack;
static size_t il2x_gc_mark_stack_count;
static size_t il2x_gc_mark_stack_capacity;
static size_t il2x_gc_mark_stack_wanted = IL2X_GC_MARK_STACK_INITIAL;
static int il2x_gc_mark_stack_overflow;

/* For an object the collector did not mark. */
static void il2x_gc_mark_object(void* object)
{
	GC_set_mark_bit(object);
	if (il2x_gc_mark_stack_count != il2x_gc_mark_stack_capacity)
	{
		il2x_gc_mark_stack[il2x_gc_mark_stack_count++] = object;
	}
	else
	{
		il2x_gc_mark_stack_overflow = 1;
		il2x_gc_mark_stack_wanted = il2x_gc_mark_stack_capacity * 4;
	}
}

static void il2x_gc_mark_scan(void* object)
{
	size_t size;
	void** word;
	void** end;
	if (GC_get_kind_and_size(object, &size) == IL2X_GC_KIND_ATOMIC) return;
	word = (void**)object;
	end = word + size / sizeof(void*);
	for (; word != end; ++word)
	{
		void* candidate = *word;
		void* target;
		if ((size_t)candidate < (size_t)GC_least_plausible_heap_addr || (size_t)candidate > (size_t)GC_greatest_plausible_heap_addr) continue;
		target = GC_base(candidate);
		if (target != 0 && !GC_is_marked(target)) il2x_gc_mark_object(target);
	}
}

static void il2x_gc_mark_drain_stack(void)
{
	while (il2x_gc_mark_stack_count != 0) il2x_gc_mark_scan(il2x_gc_mark_stack[--il2x_gc_mark_stack_count]);
}

static void GC_CALLBACK il2x_gc_mark_rescan(void* object, size_t size, void* data)
{
	(void)size;
	(void)data;
	il2x_gc_mark_scan(object);
	il2x_gc_mark_drain_stack();
}

static void il2x_gc_mark_drain(void)
{
	il2x_gc_mark_drain_stack();
	while (il2x_gc_mark_stack_overflow)
	{
		il2x_gc_mark_stack_overflow = 0;
		GC_enumerate_reachable_objects_inner(il2x_gc_mark_rescan, 0);
	}
}

static void il2x_gc_ephemeron_process(void)
{
	size_t i;
	size_t kept;
	int marked;

	/*
	 * A value is alive when its owner and its key are. Marking a value can make further owners and keys
	 * alive, so the list is gone over until a pass marks nothing.
	 */
	do
	{
		marked = 0;
		for (i = 0; i != il2x_gc_ephemeron_count; ++i)
		{
			void** key = (void**)IL2X_GC_HIDE(il2x_gc_ephemerons[i].key);
			void** value = (void**)IL2X_GC_HIDE(il2x_gc_ephemerons[i].value);
			void* object;
			if (*key == 0 || *value == 0) continue;
			object = GC_base(IL2X_GC_HIDE(*value));
			if (object == 0 || GC_is_marked(object)) continue;
			if (!il2x_gc_weak_is_kept(key) || !il2x_gc_weak_is_kept(IL2X_GC_HIDE(*key))) continue;
			il2x_gc_mark_object(object);
			marked = 1;
		}
		il2x_gc_mark_drain();
	} while (marked);

	kept = 0;
	for (i = 0; i != il2x_gc_ephemeron_count; ++i)
	{
		il2x_gc_ephemeron ephemeron = il2x_gc_ephemerons[i];
		void** key = (void**)IL2X_GC_HIDE(ephemeron.key);
		void** value = (void**)IL2X_GC_HIDE(ephemeron.value);
		if (!il2x_gc_weak_is_kept(key)) continue; /* the owner is freed, slots and all */
		if (*key == 0 || !il2x_gc_weak_is_kept(IL2X_GC_HIDE(*key)))
		{
			*key = 0;
			*value = 0;
		}
		il2x_gc_ephemerons[kept++] = ephemeron;
	}
	il2x_gc_ephemeron_count = kept;
}

static void GC_CALLBACK il2x_gc_on_collection_event(GC_EventType event)
{
	if (event != GC_EVENT_MARK_END) return;
	if (il2x_gc_ephemeron_count != 0) il2x_gc_ephemeron_process();
	if (il2x_gc_weak_count != 0) il2x_gc_weak_process();
}

static void il2x_gc_weak_out_of_memory(void)
{
	fprintf(stderr, "BoehmGC: out of memory for the list of weak references - aborting\n");
	fflush(stderr);
	abort();
}

static void* GC_CALLBACK il2x_gc_weak_add_locked(void* slot)
{
	if (il2x_gc_weak_count == il2x_gc_weak_capacity)
	{
		size_t capacity = il2x_gc_weak_capacity == 0 ? 64 : il2x_gc_weak_capacity * 2;
		void** grown = (void**)realloc(il2x_gc_weak_slots, capacity * sizeof(void*));
		if (grown == 0) il2x_gc_weak_out_of_memory();
		il2x_gc_weak_slots = grown;
		il2x_gc_weak_capacity = capacity;
	}
	il2x_gc_weak_slots[il2x_gc_weak_count++] = IL2X_GC_HIDE(slot);
	return 0;
}

static void* GC_CALLBACK il2x_gc_ephemeron_add_locked(void* slots)
{
	if (il2x_gc_mark_stack_capacity < il2x_gc_mark_stack_wanted)
	{
		/* empty outside of a collection, so there is nothing to keep */
		void** stack = (void**)malloc(il2x_gc_mark_stack_wanted * sizeof(void*));
		if (stack == 0) il2x_gc_weak_out_of_memory();
		free(il2x_gc_mark_stack);
		il2x_gc_mark_stack = stack;
		il2x_gc_mark_stack_capacity = il2x_gc_mark_stack_wanted;
	}
	if (il2x_gc_ephemeron_count == il2x_gc_ephemeron_capacity)
	{
		size_t capacity = il2x_gc_ephemeron_capacity == 0 ? 64 : il2x_gc_ephemeron_capacity * 2;
		il2x_gc_ephemeron* grown = (il2x_gc_ephemeron*)realloc(il2x_gc_ephemerons, capacity * sizeof(il2x_gc_ephemeron));
		if (grown == 0) il2x_gc_weak_out_of_memory();
		il2x_gc_ephemerons = grown;
		il2x_gc_ephemeron_capacity = capacity;
	}
	il2x_gc_ephemerons[il2x_gc_ephemeron_count].key = IL2X_GC_HIDE(((void**)slots)[0]);
	il2x_gc_ephemerons[il2x_gc_ephemeron_count].value = IL2X_GC_HIDE(((void**)slots)[1]);
	il2x_gc_ephemeron_count += 1;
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

void il2x_gc_ephemeron_add(void* key_slot, void* value_slot)
{
	void* slots[2];
	slots[0] = key_slot;
	slots[1] = value_slot;
	GC_call_with_alloc_lock(il2x_gc_ephemeron_add_locked, slots);
}

void il2x_gc_weak_set(void* slot, void* target)
{
	*(void**)slot = target == 0 ? 0 : IL2X_GC_HIDE(target);
}

void* il2x_gc_weak_get(void* slot)
{
	return GC_call_with_alloc_lock(il2x_gc_weak_get_locked, slot);
}
#endif /* IL2X_WEAK_REFERENCES */

void il2x_gc_init(void)
{
	GC_INIT();
#if defined(IL2X_THREADS) && defined(GC_THREADS)
	GC_allow_register_threads();
#endif
#if defined(IL2X_WEAK_REFERENCES)
	GC_set_on_collection_event(il2x_gc_on_collection_event);
#endif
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

#if defined(IL2X_THREAD_STATICS)
void* il2x_gc_alloc_roots(size_t size)
{
	/* scanned like an object, but only freed by GC_FREE; comes back zeroed */
	return GC_MALLOC_UNCOLLECTABLE(size != 0 ? size : sizeof(void*));
}

void il2x_gc_free_roots(void* block)
{
	if (block != 0) GC_FREE(block);
}
#endif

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

/*
 * BoehmGC stops threads from the outside, so a call from native code only matters when it comes on a
 * thread the collector does not know: one that native code started. Such a thread is registered for the
 * time of the call, since nothing tells the collector when it ends.
 */
void il2x_gc_callback_enter(il2x_gc_callback* saved)
{
	saved->blocking_root = 0;
	saved->blocking_depth = 0;
	saved->attached = 0;
#if defined(IL2X_THREADS) && defined(GC_THREADS)
	if (!GC_thread_is_registered())
	{
		if (!il2x_gc_thread_attach())
		{
			fprintf(stderr, "BoehmGC: a thread that native code called the program on could not be registered\n");
			fflush(stderr);
			abort();
		}
		saved->attached = 1;
	}
#endif
}

void il2x_gc_callback_leave(il2x_gc_callback* saved)
{
	if (saved->attached) il2x_gc_thread_detach();
}
int il2x_gc_mutex_block_enter(void) { return 0; }
void il2x_gc_mutex_block_leave(int entered) { (void)entered; }
void il2x_gc_safepoint(void) { }
void* il2x_gc_emulation_current(void) { return 0; }
void* il2x_gc_emulation_create_mutator(void) { return 0; }
void il2x_gc_emulation_switch(void* leaving, void* entering) { (void)leaving; (void)entering; }
void il2x_gc_emulation_detach(void* thread) { (void)thread; }
void il2x_gc_emulation_trim_shadow(const void* low, const void* high) { (void)low; (void)high; }
void il2x_gc_emulation_retain(void* object) { (void)object; }
