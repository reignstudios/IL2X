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

#if defined(IL2X_WEAK_REFERENCES) || defined(IL2X_FINALIZERS)
/*
 * Weak slots, ephemerons and finalizers (il2x_gc.h). The collector scans every object for anything that
 * looks like a pointer, so a slot holds its target with all bits inverted, and so do the lists of the slots
 * and of the objects with finalizers, which must not keep anything alive either.
 *
 * The collector tells when it has finished marking, with the world still stopped and its lock held
 * (GC_EVENT_MARK_END). That is where the values of ephemerons with a live key are marked, the objects
 * whose finalizers are due are found and marked, the slots of freed targets are emptied and the slots of
 * freed owners leave the lists. Nothing may be allocated there, not even with malloc: a stopped thread can
 * be inside malloc. So the lists only change under the lock of the collector, where no collection can
 * start, and a slot is read under it for the same reason: the target cannot be freed between reading the
 * slot and returning the pointer, and from then on the collector finds it on the stack of the caller.
 *
 * The collector's own finalizers are not used: they would run after this, when the weak slots have been
 * emptied already, which is not the order .NET has.
 */
#define IL2X_GC_HIDE(pointer) ((void*)~(size_t)(pointer))

/* Whether the collection that has just marked keeps this: it is marked, or it is not a collected object at all. */
static int il2x_gc_weak_is_kept(void* pointer)
{
	void* object = GC_base(pointer);
	return object == 0 || GC_is_marked(object);
}

static void il2x_gc_weak_out_of_memory(void)
{
	fprintf(stderr, "BoehmGC: out of memory for the lists of weak references and finalizers - aborting\n");
	fflush(stderr);
	abort();
}

/*
 * Marking after the collector has finished. The collector has no way to go on marking from an object then,
 * so what is alive after all (the values of ephemerons with a live key, the objects whose finalizers are
 * due) and what it refers to is marked here: object by object with GC_set_mark_bit, taking every word of
 * an object that points into a collected object for a reference, as the collector does itself. Only
 * objects the collector did not reach are gone through, which is what hangs on such an object and on
 * nothing else.
 *
 * The objects that are marked but not gone through yet wait on a stack, which cannot grow where nothing
 * can be allocated. When it is full, objects are marked without being remembered, and afterwards every
 * marked object of the heap is gone through again, until nothing was left out. The stack is made larger
 * the next time an ephemeron or an object with a finalizer is added.
 */
#define IL2X_GC_MARK_STACK_INITIAL ((size_t)4096)
#define IL2X_GC_KIND_ATOMIC 0 /* GC_I_PTRFREE: the kind of the objects of GC_MALLOC_ATOMIC */

static void** il2x_gc_mark_stack;
static size_t il2x_gc_mark_stack_count;
static size_t il2x_gc_mark_stack_capacity;
static size_t il2x_gc_mark_stack_wanted = IL2X_GC_MARK_STACK_INITIAL;
static int il2x_gc_mark_stack_overflow;

/* Under the lock of the collector, outside of a collection: the stack is empty, so there is nothing to keep. */
static void il2x_gc_mark_stack_reserve(void)
{
	void** stack;
	if (il2x_gc_mark_stack_capacity >= il2x_gc_mark_stack_wanted) return;
	stack = (void**)malloc(il2x_gc_mark_stack_wanted * sizeof(void*));
	if (stack == 0) il2x_gc_weak_out_of_memory();
	free(il2x_gc_mark_stack);
	il2x_gc_mark_stack = stack;
	il2x_gc_mark_stack_capacity = il2x_gc_mark_stack_wanted;
}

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
		il2x_gc_mark_stack_wanted = il2x_gc_mark_stack_capacity != 0 ? il2x_gc_mark_stack_capacity * 4 : IL2X_GC_MARK_STACK_INITIAL;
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
#endif

#if defined(IL2X_WEAK_REFERENCES)
/*
 * The entries of the list of weak slots are the addresses of the slots, hidden. In a program with
 * finalizers the entry of a slot that follows its target until the finalizer of the target has run has its
 * lowest bit cleared, which is set in every hidden address of a slot.
 */
#if defined(IL2X_FINALIZERS)
#define IL2X_GC_WEAK_TRACKS(entry) (((size_t)(entry) & (size_t)1) == 0)
#define IL2X_GC_WEAK_SLOT(entry) ((void**)IL2X_GC_HIDE((size_t)(entry) | (size_t)1))
#else
#define IL2X_GC_WEAK_SLOT(entry) ((void**)IL2X_GC_HIDE(entry))
#endif

static void** il2x_gc_weak_slots;
static size_t il2x_gc_weak_count;
static size_t il2x_gc_weak_capacity;

typedef struct il2x_gc_ephemeron
{
	void* key;   /* both hidden: the addresses of the slots */
	void* value;
} il2x_gc_ephemeron;

static il2x_gc_ephemeron* il2x_gc_ephemerons;
static size_t il2x_gc_ephemeron_count;
static size_t il2x_gc_ephemeron_capacity;

/*
 * After the collector has marked, in three steps. In a program without finalizers they follow each other.
 * With them, il2x_gc_finalizer_process comes between il2x_gc_weak_clear and il2x_gc_weak_finish and marks
 * the objects whose finalizers are due, and il2x_gc_ephemeron_mark runs once more after it.
 */

/*
 * A value is alive when its owner and its key are. Marking a value can make further owners and keys alive,
 * so the list is gone over until a pass marks nothing.
 */
static void il2x_gc_ephemeron_mark(void)
{
	size_t i;
	int marked;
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
}

#if defined(IL2X_FINALIZERS)
/*
 * The slots that do not follow their target that far: emptied when the target is dead before the objects
 * with finalizers are marked. The owner of a slot may be dead here and alive after that marking, so its
 * slot is emptied whether it is alive or not.
 */
static void il2x_gc_weak_clear(void)
{
	size_t i;
	for (i = 0; i != il2x_gc_weak_count; ++i)
	{
		void** slot;
		if (IL2X_GC_WEAK_TRACKS(il2x_gc_weak_slots[i])) continue;
		slot = IL2X_GC_WEAK_SLOT(il2x_gc_weak_slots[i]);
		if (*slot != 0 && !il2x_gc_weak_is_kept(IL2X_GC_HIDE(*slot))) *slot = 0;
	}
}
#endif

/* When everything that stays is marked: what is dead now is freed. */
static void il2x_gc_weak_finish(void)
{
	size_t i;
	size_t kept;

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

	kept = 0;
	for (i = 0; i != il2x_gc_weak_count; ++i)
	{
		void** slot = IL2X_GC_WEAK_SLOT(il2x_gc_weak_slots[i]);
		if (!il2x_gc_weak_is_kept(slot)) continue; /* the owner is freed, slot and all */
		if (*slot != 0 && !il2x_gc_weak_is_kept(IL2X_GC_HIDE(*slot))) *slot = 0;
		il2x_gc_weak_slots[kept++] = il2x_gc_weak_slots[i];
	}
	il2x_gc_weak_count = kept;
}

static void* GC_CALLBACK il2x_gc_weak_add_locked(void* entry)
{
	if (il2x_gc_weak_count == il2x_gc_weak_capacity)
	{
		size_t capacity = il2x_gc_weak_capacity == 0 ? 64 : il2x_gc_weak_capacity * 2;
		void** grown = (void**)realloc(il2x_gc_weak_slots, capacity * sizeof(void*));
		if (grown == 0) il2x_gc_weak_out_of_memory();
		il2x_gc_weak_slots = grown;
		il2x_gc_weak_capacity = capacity;
	}
	il2x_gc_weak_slots[il2x_gc_weak_count++] = entry;
	return 0;
}

static void* GC_CALLBACK il2x_gc_ephemeron_add_locked(void* slots)
{
	il2x_gc_mark_stack_reserve();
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
	GC_call_with_alloc_lock(il2x_gc_weak_add_locked, IL2X_GC_HIDE(slot));
}

#if defined(IL2X_FINALIZERS)
void il2x_gc_weak_add_tracking(void* slot)
{
	GC_call_with_alloc_lock(il2x_gc_weak_add_locked, (void*)((size_t)IL2X_GC_HIDE(slot) & ~(size_t)1));
}
#endif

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

#if defined(IL2X_FINALIZERS)
/*
 * Finalizers (il2x_gc.h). The objects of a class with a finalizer are in a table, found by their address,
 * each with whether its finalizer has still to run. A collection takes the dead ones out of the table, and
 * moves those whose finalizer has still to run to the queue of the objects whose finalizers are due and
 * marks them.
 *
 * The queue keeps its objects alive: they are marked at every collection, like the collector does with its
 * roots. It always has room for every object of the table, so a collection never has to make it larger.
 * The place of an object that left the table stays taken until the table is made anew, which the next
 * object does that finds the table half full.
 */
typedef struct il2x_gc_finalizable
{
	void* object; /* hidden; 0: never used, IL2X_GC_FINALIZABLE_GONE: the object has left the table */
	size_t armed; /* the finalizer has still to run */
} il2x_gc_finalizable;

#define IL2X_GC_FINALIZABLE_GONE ((void*)(size_t)1)

volatile il2x_bool il2x_gc_finalizers_due = 0;

static il2x_gc_finalizable* il2x_gc_finalizables;
static size_t il2x_gc_finalizable_capacity; /* a power of two, or 0 */
static size_t il2x_gc_finalizable_count;
static size_t il2x_gc_finalizable_gone;
static void** il2x_gc_finalizer_queue;      /* hidden */
static size_t il2x_gc_finalizer_queue_first;
static size_t il2x_gc_finalizer_queue_end;
static size_t il2x_gc_finalizer_queue_capacity;

static size_t il2x_gc_finalizable_place(void* hidden, size_t capacity)
{
	size_t hash = ((size_t)hidden >> 4) * (size_t)2654435761u;
	return (hash ^ (hash >> 15)) & (capacity - 1);
}

static il2x_gc_finalizable* il2x_gc_finalizable_find(void* hidden)
{
	size_t i;
	if (il2x_gc_finalizable_capacity == 0) return 0;

	/* ends: less than half of the places are or were taken */
	for (i = il2x_gc_finalizable_place(hidden, il2x_gc_finalizable_capacity); il2x_gc_finalizables[i].object != 0; i = (i + 1) & (il2x_gc_finalizable_capacity - 1))
	{
		if (il2x_gc_finalizables[i].object == hidden) return &il2x_gc_finalizables[i];
	}
	return 0;
}

/* For an object that is not in the table, which has a place that was never used. */
static il2x_gc_finalizable* il2x_gc_finalizable_put(il2x_gc_finalizable* table, size_t capacity, void* hidden)
{
	size_t i = il2x_gc_finalizable_place(hidden, capacity);
	while (table[i].object != 0 && table[i].object != IL2X_GC_FINALIZABLE_GONE) i = (i + 1) & (capacity - 1);
	table[i].object = hidden;
	return &table[i];
}

/* A table without the places of the objects that left, with room for as many objects again. */
static void il2x_gc_finalizable_renew(void)
{
	size_t capacity = 64;
	size_t i;
	il2x_gc_finalizable* table;

	while (capacity < (il2x_gc_finalizable_count + 1) * 4) capacity *= 2;
	table = (il2x_gc_finalizable*)calloc(capacity, sizeof(il2x_gc_finalizable));
	if (table == 0) il2x_gc_weak_out_of_memory();
	for (i = 0; i != il2x_gc_finalizable_capacity; ++i)
	{
		il2x_gc_finalizable* entry = &il2x_gc_finalizables[i];
		if (entry->object == 0 || entry->object == IL2X_GC_FINALIZABLE_GONE) continue;
		il2x_gc_finalizable_put(table, capacity, entry->object)->armed = entry->armed;
	}
	free(il2x_gc_finalizables);
	il2x_gc_finalizables = table;
	il2x_gc_finalizable_capacity = capacity;
	il2x_gc_finalizable_gone = 0;
}

/* The objects whose finalizers are due and have not been taken yet stay. */
static void il2x_gc_finalizer_mark_queue(void)
{
	size_t i;
	for (i = il2x_gc_finalizer_queue_first; i != il2x_gc_finalizer_queue_end; ++i)
	{
		void* object = IL2X_GC_HIDE(il2x_gc_finalizer_queue[i]);
		if (!GC_is_marked(object)) il2x_gc_mark_object(object);
	}
	il2x_gc_mark_drain();
}

/* Returns whether it has marked anything. */
static int il2x_gc_finalizer_process(void)
{
	size_t i;
	size_t found;

	/* the queue starts at the front again, which is the room the table was promised */
	if (il2x_gc_finalizer_queue_first != 0)
	{
		size_t count = il2x_gc_finalizer_queue_end - il2x_gc_finalizer_queue_first;
		memmove(il2x_gc_finalizer_queue, il2x_gc_finalizer_queue + il2x_gc_finalizer_queue_first, count * sizeof(void*));
		il2x_gc_finalizer_queue_first = 0;
		il2x_gc_finalizer_queue_end = count;
	}
	found = il2x_gc_finalizer_queue_end;

	for (i = 0; i != il2x_gc_finalizable_capacity; ++i)
	{
		il2x_gc_finalizable* entry = &il2x_gc_finalizables[i];
		if (entry->object == 0 || entry->object == IL2X_GC_FINALIZABLE_GONE) continue;
		if (GC_is_marked(IL2X_GC_HIDE(entry->object))) continue;
		if (entry->armed) il2x_gc_finalizer_queue[il2x_gc_finalizer_queue_end++] = entry->object;
		entry->object = IL2X_GC_FINALIZABLE_GONE;
		entry->armed = 0;
		il2x_gc_finalizable_count -= 1;
		il2x_gc_finalizable_gone += 1;
	}
	if (found == il2x_gc_finalizer_queue_end) return 0;

	for (i = found; i != il2x_gc_finalizer_queue_end; ++i)
	{
		void* object = IL2X_GC_HIDE(il2x_gc_finalizer_queue[i]);
		if (!GC_is_marked(object)) il2x_gc_mark_object(object);
	}
	il2x_gc_mark_drain();
	il2x_gc_finalizers_due = 1;
	return 1;
}

static void* GC_CALLBACK il2x_gc_finalizer_add_locked(void* object)
{
	void* hidden = IL2X_GC_HIDE(object);
	il2x_gc_finalizable* entry = il2x_gc_finalizable_find(hidden);
	if (entry == 0)
	{
		size_t wanted;
		il2x_gc_mark_stack_reserve();
		if ((il2x_gc_finalizable_count + il2x_gc_finalizable_gone + 1) * 2 > il2x_gc_finalizable_capacity) il2x_gc_finalizable_renew();

		wanted = il2x_gc_finalizer_queue_end - il2x_gc_finalizer_queue_first + il2x_gc_finalizable_count + 1;
		if (il2x_gc_finalizer_queue_capacity < wanted)
		{
			size_t capacity = il2x_gc_finalizer_queue_capacity == 0 ? 64 : il2x_gc_finalizer_queue_capacity * 2;
			void** grown;
			if (capacity < wanted) capacity = wanted;
			grown = (void**)realloc(il2x_gc_finalizer_queue, capacity * sizeof(void*));
			if (grown == 0) il2x_gc_weak_out_of_memory();
			il2x_gc_finalizer_queue = grown;
			il2x_gc_finalizer_queue_capacity = capacity;
		}

		entry = il2x_gc_finalizable_put(il2x_gc_finalizables, il2x_gc_finalizable_capacity, hidden);
		il2x_gc_finalizable_count += 1;
	}
	entry->armed = 1;
	return 0;
}

static void* GC_CALLBACK il2x_gc_finalizer_remove_locked(void* object)
{
	il2x_gc_finalizable* entry = il2x_gc_finalizable_find(IL2X_GC_HIDE(object));
	if (entry != 0) entry->armed = 0;
	return 0;
}

static void* GC_CALLBACK il2x_gc_finalizer_take_locked(void* unused)
{
	void* object;
	(void)unused;
	if (il2x_gc_finalizer_queue_first == il2x_gc_finalizer_queue_end) return 0;
	object = IL2X_GC_HIDE(il2x_gc_finalizer_queue[il2x_gc_finalizer_queue_first++]);
	if (il2x_gc_finalizer_queue_first == il2x_gc_finalizer_queue_end)
	{
		il2x_gc_finalizer_queue_first = 0;
		il2x_gc_finalizer_queue_end = 0;
	}
	return object;
}

static void* GC_CALLBACK il2x_gc_finalizer_pending_locked(void* unused)
{
	(void)unused;
	return il2x_gc_finalizer_queue_first != il2x_gc_finalizer_queue_end ? (void*)&il2x_gc_finalizer_queue_first : 0;
}

void il2x_gc_finalizer_add(void* object)
{
	GC_call_with_alloc_lock(il2x_gc_finalizer_add_locked, object);
}

void il2x_gc_finalizer_remove(void* object)
{
	GC_call_with_alloc_lock(il2x_gc_finalizer_remove_locked, object);
}

/* From the moment the lock is given up the collector finds the object on the stack of the caller. */
void* il2x_gc_finalizer_take(void)
{
	return GC_call_with_alloc_lock(il2x_gc_finalizer_take_locked, 0);
}

il2x_bool il2x_gc_finalizer_pending(void)
{
	return (il2x_bool)(GC_call_with_alloc_lock(il2x_gc_finalizer_pending_locked, 0) != 0);
}
#endif /* IL2X_FINALIZERS */

#if defined(IL2X_WEAK_REFERENCES) || defined(IL2X_FINALIZERS)
static void GC_CALLBACK il2x_gc_on_collection_event(GC_EventType event)
{
	if (event != GC_EVENT_MARK_END) return;

#if defined(IL2X_FINALIZERS)
	if (il2x_gc_finalizer_queue_first != il2x_gc_finalizer_queue_end) il2x_gc_finalizer_mark_queue();
#endif
#if defined(IL2X_WEAK_REFERENCES)
	if (il2x_gc_ephemeron_count != 0) il2x_gc_ephemeron_mark();
#endif
#if defined(IL2X_FINALIZERS)
#if defined(IL2X_WEAK_REFERENCES)
	if (il2x_gc_weak_count != 0) il2x_gc_weak_clear();
#endif
	if (il2x_gc_finalizable_count != 0 && il2x_gc_finalizer_process())
	{
#if defined(IL2X_WEAK_REFERENCES)
		if (il2x_gc_ephemeron_count != 0) il2x_gc_ephemeron_mark();
#endif
	}
#endif
#if defined(IL2X_WEAK_REFERENCES)
	if (il2x_gc_ephemeron_count != 0 || il2x_gc_weak_count != 0) il2x_gc_weak_finish();
#endif
}
#endif

void il2x_gc_init(void)
{
	GC_INIT();
#if defined(IL2X_THREADS) && defined(GC_THREADS)
	GC_allow_register_threads();
#endif
#if defined(IL2X_WEAK_REFERENCES) || defined(IL2X_FINALIZERS)
	GC_set_on_collection_event(il2x_gc_on_collection_event);
#endif
}

void il2x_gc_shutdown(void)
{
}

/*
 * What the calling thread has asked for so far (il2x_gc_thread_allocated). The collector counts for the
 * process only, so each thread counts for itself here, by the sizes it asked for.
 */
static IL2X_THREAD_LOCAL il2x_u64 il2x_gc_boehm_thread_allocated;

void* il2x_gc_alloc(size_t size)
{
	il2x_gc_boehm_thread_allocated += size;
	return GC_MALLOC(size);
}

void* il2x_gc_alloc_atomic(size_t size)
{
	/* atomic memory is not cleared by the collector */
	void* memory = GC_MALLOC_ATOMIC(size);
	il2x_gc_boehm_thread_allocated += size;
	if (memory != 0) memset(memory, 0, size);
	return memory;
}

void* il2x_gc_alloc_refs(size_t size)
{
	il2x_gc_boehm_thread_allocated += size;
	return GC_MALLOC(size);
}

void* il2x_gc_alloc_raw(size_t size, const il2x_u32* ref_offsets, il2x_u32 ref_count)
{
	(void)ref_offsets;
	(void)ref_count;
	il2x_gc_boehm_thread_allocated += size;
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

il2x_u64 il2x_gc_thread_allocated(void)
{
	return il2x_gc_boehm_thread_allocated;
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
