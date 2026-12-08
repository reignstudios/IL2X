/*
 * IL2X PortableGC: precise, non-moving, C89 mark-sweep collector.
 *
 * Roots: shadow-stack slots (emitter) and static ranges from il2x_gc_add_roots.
 * Heap tracing: compiler-emitted gc_ref_offsets on il2x_type.
 * Interior pointers: page-keyed object directory (bounded cost).
 *
 * STW: stop_requested flag + per-thread state (RUNNING / SAFEPOINT / BLOCKING).
 * Mutators cooperate at publish/alloc/safepoint polls; native waits use blocking
 * enter/leave. Collector waits until every other thread is SAFEPOINT or BLOCKING,
 * then mark/sweep under the heap mutex. Does not use an RW-lock (shared acquirers
 * can starve the writer on SRWLOCK).
 */
#include "il2x_gc_portable.h"
#include "il2x_runtime.h"

#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#define IL2X_GC_PAGE_SHIFT 12
#define IL2X_GC_PAGE_SIZE ((size_t)1 << IL2X_GC_PAGE_SHIFT)
#define IL2X_GC_PAGE_HASH 1024
#define IL2X_GC_MARK 1u
/* Allocation kind recorded at alloc time — tracer never guesses from payload contents. */
#define IL2X_GC_KIND_MASK 0xEu
#define IL2X_GC_KIND_MANAGED 0u   /* il2x_object; trace via type maps */
#define IL2X_GC_KIND_ATOMIC 2u    /* no managed refs */
#define IL2X_GC_KIND_REFS 4u      /* payload is only pointer slots */
#define IL2X_GC_KIND_RAW 6u       /* explicit ref_offsets / ref_count in the header */

#define IL2X_GC_STATE_RUNNING 0u
#define IL2X_GC_STATE_SAFEPOINT 1u
#define IL2X_GC_STATE_BLOCKING 2u

typedef struct il2x_gc_object
{
	struct il2x_gc_object* next_all;
	size_t size;
	il2x_u32 flags;
	il2x_u32 ref_count;              /* KIND_RAW only */
	const il2x_u32* ref_offsets;     /* KIND_RAW only */
} il2x_gc_object;

typedef struct il2x_gc_page_ref
{
	il2x_gc_object* object;
	struct il2x_gc_page_ref* next;
} il2x_gc_page_ref;

typedef struct il2x_gc_page
{
	void* key;
	il2x_gc_page_ref* refs;
	struct il2x_gc_page* next;
} il2x_gc_page;

typedef struct il2x_gc_root_range
{
	void** start;
	void** end;
	struct il2x_gc_root_range* next;
} il2x_gc_root_range;

typedef struct il2x_gc_thread
{
	il2x_gc_frame* shadow;
	void* retained; /* newest alloc until publish roots it (covers arg-eval→publish gap) */
	volatile il2x_u32 state;
	struct il2x_gc_thread* next;
} il2x_gc_thread;

static il2x_gc_object* il2x_gc_all;
static il2x_gc_page* il2x_gc_pages[IL2X_GC_PAGE_HASH];
static il2x_gc_page* il2x_gc_page_free;       /* recycled page directory nodes */
static il2x_gc_page_ref* il2x_gc_ref_free;    /* recycled page→object links */
static il2x_gc_root_range* il2x_gc_roots;
static il2x_gc_thread* il2x_gc_threads;
static IL2X_THREAD_LOCAL il2x_gc_thread* il2x_gc_self;

static size_t il2x_gc_allocated;
static size_t il2x_gc_threshold = 1024 * 1024;
static int il2x_gc_suspended;
static int il2x_gc_deferred;
static int il2x_gc_collecting;
/* Exported for the fast safepoint macro in il2x_gc_portable.h (check before a call). */
volatile int il2x_gc_stop_requested;
#define il2x_gc_stop_requested_flag il2x_gc_stop_requested
static size_t il2x_gc_explicit_floor; /* coalesce rapid GC.Collect under threads */
static unsigned il2x_gc_stw_timeout_count; /* bug signal: should stay 0 with correct polls/blocking */
static size_t il2x_gc_stw_backoff_until;  /* skip pressure collects until allocated reaches this */

#if defined(IL2X_THREADS)
#if defined(_WIN32)
/* Must match il2x_time.c (BOOL/int return) — single-file merges both translation units. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) int __stdcall SwitchToThread(void);
#endif
static void il2x_gc_yield(void) { (void)SwitchToThread(); }
#else
#include <sched.h>
static void il2x_gc_yield(void) { sched_yield(); }
#endif

static void il2x_gc_cooperate(void); /* defined below; heap lock polls through it */

/*
 * Heap lock is raw (not il2x_mutex): parking in blocking_leave while holding it deadlocks STW — the
 * collector needs this lock to mark/sweep. Protocol for mutators (il2x_gc_heap_lock):
 *   1. cooperate until !stop_requested
 *   2. try-lock; on contention set BLOCKING, yield, retry (never OS-wait as RUNNING)
 *   3. hold only for list/page updates — no safepoint inside
 * The collector takes the lock with a plain raw lock only after every mutator is SAFEPOINT/BLOCKING.
 */
static il2x_raw_mutex il2x_gc_heap_mutex = IL2X_RAW_MUTEX_INIT;

static void il2x_gc_heap_lock(void)
{
	/*
	 * Collector already stopped the world and is SAFEPOINT: take the lock without flipping state.
	 * Mutators: OS-wait while BLOCKING (so STW sees them stopped). If stop_requested after acquire,
	 * drop the lock and park — never hold the heap lock across a collection.
	 */
	if (il2x_gc_collecting && il2x_gc_self != 0 && il2x_gc_self->state == IL2X_GC_STATE_SAFEPOINT)
	{
		il2x_raw_mutex_lock(&il2x_gc_heap_mutex);
		return;
	}
	for (;;)
	{
		il2x_gc_cooperate();
		if (il2x_gc_self != 0) il2x_gc_self->state = IL2X_GC_STATE_BLOCKING;
		il2x_raw_mutex_lock(&il2x_gc_heap_mutex);
		if (il2x_gc_stop_requested)
		{
			il2x_raw_mutex_unlock(&il2x_gc_heap_mutex);
			while (il2x_gc_stop_requested) il2x_gc_yield();
			if (il2x_gc_self != 0) il2x_gc_self->state = IL2X_GC_STATE_RUNNING;
			continue;
		}
		if (il2x_gc_self != 0) il2x_gc_self->state = IL2X_GC_STATE_RUNNING;
		return;
	}
}

static void il2x_gc_heap_unlock(void)
{
	il2x_raw_mutex_unlock(&il2x_gc_heap_mutex);
}

#define IL2X_GC_HEAP_LOCK() il2x_gc_heap_lock()
#define IL2X_GC_HEAP_UNLOCK() il2x_gc_heap_unlock()

static int il2x_gc_all_mutators_stopped(void)
{
	il2x_gc_thread* thread;
	for (thread = il2x_gc_threads; thread != 0; thread = thread->next)
	{
		il2x_u32 state;
		if (thread == il2x_gc_self) continue;
		state = thread->state;
		if (state != IL2X_GC_STATE_SAFEPOINT && state != IL2X_GC_STATE_BLOCKING)
			return 0;
	}
	return 1;
}

static void il2x_gc_cooperate(void)
{
	il2x_gc_thread* self = il2x_gc_self;
	if (self == 0) return;
	if (!il2x_gc_stop_requested) return;
	if (self->state == IL2X_GC_STATE_BLOCKING) return;
	/* Collector thread is already SAFEPOINT for the handshake. */
	if (il2x_gc_collecting && self->state == IL2X_GC_STATE_SAFEPOINT) return;

	self->state = IL2X_GC_STATE_SAFEPOINT;
	while (il2x_gc_stop_requested)
		il2x_gc_yield();
	self->state = IL2X_GC_STATE_RUNNING;
}
#else
#define IL2X_GC_HEAP_LOCK() ((void)0)
#define IL2X_GC_HEAP_UNLOCK() ((void)0)
static void il2x_gc_cooperate(void) { }
#endif

static void* il2x_gc_payload(il2x_gc_object* object)
{
	return (void*)(object + 1);
}

static void* il2x_gc_page_key(void* pointer)
{
	return (void*)(((il2x_native_uint)(il2x_u8*)pointer) & ~((il2x_native_uint)IL2X_GC_PAGE_SIZE - 1));
}

static unsigned il2x_gc_page_hash(void* key)
{
	il2x_native_uint value = (il2x_native_uint)key >> IL2X_GC_PAGE_SHIFT;
	return (unsigned)(value & (IL2X_GC_PAGE_HASH - 1));
}

static il2x_gc_page* il2x_gc_page_acquire(void)
{
	il2x_gc_page* page = il2x_gc_page_free;
	if (page != 0)
	{
		il2x_gc_page_free = page->next;
		return page;
	}
	return (il2x_gc_page*)malloc(sizeof(il2x_gc_page));
}

static il2x_gc_page_ref* il2x_gc_ref_acquire(void)
{
	il2x_gc_page_ref* ref = il2x_gc_ref_free;
	if (ref != 0)
	{
		il2x_gc_ref_free = ref->next;
		return ref;
	}
	return (il2x_gc_page_ref*)malloc(sizeof(il2x_gc_page_ref));
}

static void il2x_gc_page_add(il2x_gc_object* object)
{
	il2x_u8* start = (il2x_u8*)object;
	il2x_u8* end = start + sizeof(il2x_gc_object) + object->size;
	il2x_u8* page;

	for (page = (il2x_u8*)il2x_gc_page_key(start); page < end; page += IL2X_GC_PAGE_SIZE)
	{
		unsigned bucket = il2x_gc_page_hash(page);
		il2x_gc_page* entry = il2x_gc_pages[bucket];
		il2x_gc_page_ref* ref;
		while (entry != 0 && entry->key != (void*)page) entry = entry->next;
		if (entry == 0)
		{
			entry = il2x_gc_page_acquire();
			if (entry == 0) continue;
			entry->key = page;
			entry->refs = 0;
			entry->next = il2x_gc_pages[bucket];
			il2x_gc_pages[bucket] = entry;
		}
		ref = il2x_gc_ref_acquire();
		if (ref == 0) continue;
		ref->object = object;
		ref->next = entry->refs;
		entry->refs = ref;
	}
}

static il2x_gc_object* il2x_gc_find_object(void* pointer)
{
	void* key;
	il2x_gc_page* entry;
	il2x_gc_page_ref* ref;
	il2x_u8* p;

	if (pointer == 0) return 0;
	p = (il2x_u8*)pointer;
	key = il2x_gc_page_key(p);
	entry = il2x_gc_pages[il2x_gc_page_hash(key)];
	while (entry != 0 && entry->key != key) entry = entry->next;
	if (entry == 0) return 0;

	for (ref = entry->refs; ref != 0; ref = ref->next)
	{
		il2x_gc_object* object = ref->object;
		il2x_u8* end = (il2x_u8*)il2x_gc_payload(object) + object->size;
		if (p >= (il2x_u8*)object && p < end) return object;
	}
	return 0;
}

static il2x_gc_object** il2x_gc_gray;
static size_t il2x_gc_gray_count;
static size_t il2x_gc_gray_capacity;

static void il2x_gc_gray_push(il2x_gc_object* object)
{
	if (il2x_gc_gray_count == il2x_gc_gray_capacity)
	{
		size_t capacity = il2x_gc_gray_capacity == 0 ? 256 : il2x_gc_gray_capacity * 2;
		il2x_gc_object** grown = (il2x_gc_object**)realloc(il2x_gc_gray, capacity * sizeof(il2x_gc_object*));
		if (grown == 0) return;
		il2x_gc_gray = grown;
		il2x_gc_gray_capacity = capacity;
	}
	il2x_gc_gray[il2x_gc_gray_count++] = object;
}

static void il2x_gc_mark_pointer(void* pointer)
{
	il2x_gc_object* object = il2x_gc_find_object(pointer);
	il2x_u32 kind;
	if (object == 0) return;
	if ((object->flags & IL2X_GC_MARK) != 0) return;
	object->flags |= IL2X_GC_MARK;
	kind = object->flags & IL2X_GC_KIND_MASK;
	if (kind == IL2X_GC_KIND_ATOMIC) return;
	il2x_gc_gray_push(object);
}

static void il2x_gc_mark_refs_at(il2x_u8* base, const il2x_type* type)
{
	il2x_u32 i;
	if (type == 0 || base == 0) return;
	if ((type->flags & IL2X_TYPE_NO_REFERENCES) != 0) return;

	if ((type->flags & IL2X_TYPE_ARRAY) != 0)
	{
		il2x_array* array = (il2x_array*)base;
		il2x_u8* elements;
		il2x_i32 index;
		const il2x_type* element = type->elementType;
		if (array->length <= 0 || element == 0) return;
		/* Guard against corrupt length turning mark into an unbounded scan. */
		if (type->elementSize == 0) return;
		elements = IL2X_ARRAY_ELEMENTS(array);
		if ((element->flags & IL2X_TYPE_VALUE_TYPE) != 0)
		{
			for (index = 0; index < array->length; ++index)
				il2x_gc_mark_refs_at(elements + (size_t)index * type->elementSize, element);
		}
		else
		{
			for (index = 0; index < array->length; ++index)
				il2x_gc_mark_pointer(*(void**)(elements + (size_t)index * type->elementSize));
		}
		return;
	}

	for (i = 0; i != type->gc_ref_count; ++i)
		il2x_gc_mark_pointer(*(void**)(base + type->gc_ref_offsets[i]));
}

static void il2x_gc_scan_ref_slots(il2x_u8* base, size_t size)
{
	il2x_u8* p;
	il2x_u8* end;
	if (base == 0 || size < sizeof(void*)) return;
	p = (il2x_u8*)(((size_t)base + (sizeof(void*) - 1)) & ~(sizeof(void*) - 1));
	end = base + size;
	for (; p + sizeof(void*) <= end; p += sizeof(void*))
		il2x_gc_mark_pointer(*(void**)p);
}

static void il2x_gc_trace_object(il2x_gc_object* object)
{
	il2x_u8* base = (il2x_u8*)il2x_gc_payload(object);
	il2x_u32 kind = object->flags & IL2X_GC_KIND_MASK;
	il2x_u32 i;

	if (base == 0) return;

	if (kind == IL2X_GC_KIND_ATOMIC) return;

	if (kind == IL2X_GC_KIND_REFS)
	{
		il2x_gc_scan_ref_slots(base, object->size);
		return;
	}

	if (kind == IL2X_GC_KIND_RAW)
	{
		for (i = 0; i != object->ref_count; ++i)
		{
			il2x_u32 offset = object->ref_offsets[i];
			if (offset + sizeof(void*) > object->size) continue;
			il2x_gc_mark_pointer(*(void**)(base + offset));
		}
		return;
	}

	/* KIND_MANAGED: precise type maps from the compiler. */
	{
		il2x_object* managed = (il2x_object*)base;
		const il2x_type* type = managed->type;
		if (type == 0) return;
		if ((type->flags & IL2X_TYPE_VALUE_TYPE) != 0 && type->gc_box_offset != 0)
			il2x_gc_mark_refs_at(base + type->gc_box_offset, type);
		else
			il2x_gc_mark_refs_at(base, type);
	}
}

static void il2x_gc_mark_roots(void)
{
	il2x_gc_thread* thread;
	il2x_gc_root_range* range;

	for (thread = il2x_gc_threads; thread != 0; thread = thread->next)
	{
		il2x_gc_frame* frame;
		il2x_gc_mark_pointer(thread->retained);
		for (frame = thread->shadow; frame != 0; frame = frame->previous)
		{
			il2x_u32 i;
			for (i = 0; i != frame->count; ++i)
				il2x_gc_mark_pointer(frame->slots[i]);
		}
	}

	for (range = il2x_gc_roots; range != 0; range = range->next)
	{
		void** slot;
		for (slot = range->start; slot != range->end; ++slot)
			il2x_gc_mark_pointer(*slot);
	}
}

static void il2x_gc_pages_clear(void)
{
	unsigned bucket;
	for (bucket = 0; bucket != IL2X_GC_PAGE_HASH; ++bucket)
	{
		il2x_gc_page* entry = il2x_gc_pages[bucket];
		il2x_gc_pages[bucket] = 0;
		while (entry != 0)
		{
			il2x_gc_page* next_entry = entry->next;
			il2x_gc_page_ref* ref = entry->refs;
			while (ref != 0)
			{
				il2x_gc_page_ref* next_ref = ref->next;
				ref->next = il2x_gc_ref_free;
				il2x_gc_ref_free = ref;
				ref = next_ref;
			}
			entry->next = il2x_gc_page_free;
			il2x_gc_page_free = entry;
			entry = next_entry;
		}
	}
}

static void il2x_gc_sweep(void)
{
	il2x_gc_object** link = &il2x_gc_all;
	il2x_gc_object* live;
	/*
	 * Per-object page_remove is O(n²) when Collect frees hundreds of thousands of short-lived
	 * Nodes (Threading Allocation). Free unmarked objects first, then rebuild the page directory.
	 */
	while (*link != 0)
	{
		il2x_gc_object* object = *link;
		if ((object->flags & IL2X_GC_MARK) != 0)
		{
			object->flags &= ~IL2X_GC_MARK;
			link = &object->next_all;
		}
		else
		{
			*link = object->next_all;
			il2x_gc_allocated -= object->size;
			free(object);
		}
	}

	il2x_gc_pages_clear();
	for (live = il2x_gc_all; live != 0; live = live->next_all)
		il2x_gc_page_add(live);
}

static void il2x_gc_collect_world(void)
{
	il2x_gc_object* object;
	il2x_u32 previous_state = IL2X_GC_STATE_RUNNING;

	if (il2x_gc_suspended)
	{
		il2x_gc_deferred = 1;
		return;
	}

	IL2X_GC_HEAP_LOCK();
	if (il2x_gc_collecting)
	{
		IL2X_GC_HEAP_UNLOCK();
		il2x_gc_cooperate();
		return;
	}
	il2x_gc_collecting = 1;
	IL2X_GC_HEAP_UNLOCK();

#if defined(IL2X_THREADS)
	il2x_gc_stop_requested = 1;
	if (il2x_gc_self != 0)
	{
		previous_state = il2x_gc_self->state;
		il2x_gc_self->state = IL2X_GC_STATE_SAFEPOINT;
	}
	/* Never hold the heap mutex while waiting — mutators need it to reach safepoints via alloc. */
	{
		unsigned spins = 0;
		while (!il2x_gc_all_mutators_stopped())
		{
			il2x_gc_yield();
			if (++spins == 20000)
			{
				/*
				 * Timeout is a bug signal (missing safepoint or blocking transition), not a normal path.
				 * Abandon with no mark/sweep — a mutator that never reached a safepoint may hold unscanned
				 * roots; freeing would be incorrect. Temporary backoff avoids an immediate retry without
				 * permanently raising the alloc threshold (which would let the heap grow without bound).
				 */
				il2x_gc_stw_timeout_count += 1;
				{
					il2x_gc_thread* stuck;
					fprintf(stderr, "PortableGC: STW timeout #%u (missing safepoint or blocking enter)\n",
						il2x_gc_stw_timeout_count);
					for (stuck = il2x_gc_threads; stuck != 0; stuck = stuck->next)
					{
						il2x_u32 state = stuck->state;
						if (stuck == il2x_gc_self) continue;
						if (state == IL2X_GC_STATE_SAFEPOINT || state == IL2X_GC_STATE_BLOCKING) continue;
						fprintf(stderr, "  mutator still running: state=%u shadow=%p retained=%p\n",
							(unsigned)state, (void*)stuck->shadow, stuck->retained);
					}
					fflush(stderr);
				}
				il2x_gc_stop_requested = 0;
				if (il2x_gc_self != 0) il2x_gc_self->state = previous_state;
				IL2X_GC_HEAP_LOCK();
				/* Cap backoff: skip pressure collects for at most +256KiB of further allocation. */
				{
					size_t until = il2x_gc_allocated + 256 * 1024;
					if (until > il2x_gc_stw_backoff_until) il2x_gc_stw_backoff_until = until;
				}
				il2x_gc_collecting = 0;
				IL2X_GC_HEAP_UNLOCK();
				return;
			}
		}
	}
#endif

	IL2X_GC_HEAP_LOCK();

	{
		size_t walked = 0;
		for (object = il2x_gc_all; object != 0; object = object->next_all)
		{
			object->flags &= ~IL2X_GC_MARK;
			if (++walked > 100000000) break; /* corrupt next_all cycle guard */
		}
	}

	il2x_gc_gray_count = 0;
	il2x_gc_mark_roots();
	{
		size_t steps = 0;
		while (il2x_gc_gray_count != 0)
		{
			il2x_gc_object* gray = il2x_gc_gray[--il2x_gc_gray_count];
			il2x_gc_trace_object(gray);
			if (++steps > 100000000) break;
		}
	}
	il2x_gc_sweep();

	if (il2x_gc_allocated * 2 > il2x_gc_threshold)
		il2x_gc_threshold = il2x_gc_allocated * 2;
	if (il2x_gc_threshold < 1024 * 1024)
		il2x_gc_threshold = 1024 * 1024;

	il2x_gc_deferred = 0;
	il2x_gc_collecting = 0;
	il2x_gc_stw_backoff_until = 0; /* a completed collect clears timeout backoff */
	IL2X_GC_HEAP_UNLOCK();

#if defined(IL2X_THREADS)
	il2x_gc_stop_requested = 0;
	if (il2x_gc_self != 0) il2x_gc_self->state = previous_state;
#endif
}

static void* il2x_gc_alloc_common(size_t size, il2x_u32 kind, const il2x_u32* ref_offsets, il2x_u32 ref_count)
{
	il2x_gc_object* object;
	size_t bytes;

	if (size == 0) size = 1;
	bytes = sizeof(il2x_gc_object) + size;

	il2x_gc_cooperate();

#if defined(IL2X_GC_STRESS)
	il2x_gc_collect_world();
#else
	if (il2x_gc_allocated + size > il2x_gc_threshold
		&& il2x_gc_allocated >= il2x_gc_stw_backoff_until)
		il2x_gc_collect_world();
#endif

	/* malloc outside the heap lock — a slow/failing allocator must not block STW as RUNNING. */
	object = (il2x_gc_object*)malloc(bytes);
	if (object == 0)
	{
		il2x_gc_collect_world();
		object = (il2x_gc_object*)malloc(bytes);
		if (object == 0) return 0;
	}

	object->next_all = 0;
	object->size = size;
	object->flags = kind;
	object->ref_count = ref_count;
	object->ref_offsets = ref_offsets;
	{
		void* payload = il2x_gc_payload(object);
		memset(payload, 0, size);
		IL2X_GC_HEAP_LOCK();
		object->next_all = il2x_gc_all;
		il2x_gc_all = object;
		il2x_gc_page_add(object);
		il2x_gc_allocated += size;
		/*
		 * Retained root covers alloc→publish for every kind. Strings are ATOMIC
		 * (il2x_allocate(..., noReferences=1)); without this, a collect between
		 * allocate and the caller's IL2X_GC_STORE/field store sweeps the object —
		 * C locals are not roots. REFS/RAW table blocks have the same gap.
		 */
		if (il2x_gc_self != 0)
			il2x_gc_self->retained = payload;
		IL2X_GC_HEAP_UNLOCK();
		return payload;
	}
}

void il2x_gc_publish(void** local, void** slot, void* value)
{
	if (il2x_gc_stop_requested) il2x_gc_cooperate();
	if (slot != 0) *slot = value;
	if (local != 0) *local = value;
	if (il2x_gc_self != 0 && il2x_gc_self->retained == value)
		il2x_gc_self->retained = 0;
}

void il2x_gc_init(void)
{
	il2x_gc_thread_attach();
}

void il2x_gc_shutdown(void)
{
	il2x_gc_collect();
	if (il2x_gc_stw_timeout_count != 0)
	{
		fprintf(stderr, "PortableGC: %u STW timeout(s) during run (bug: missing safepoint/blocking)\n",
			il2x_gc_stw_timeout_count);
		fflush(stderr);
	}
}

void* il2x_gc_alloc(size_t size)
{
	return il2x_gc_alloc_common(size, IL2X_GC_KIND_MANAGED, 0, 0);
}

void* il2x_gc_alloc_atomic(size_t size)
{
	return il2x_gc_alloc_common(size, IL2X_GC_KIND_ATOMIC, 0, 0);
}

void* il2x_gc_alloc_refs(size_t size)
{
	return il2x_gc_alloc_common(size, IL2X_GC_KIND_REFS, 0, 0);
}

void* il2x_gc_alloc_raw(size_t size, const il2x_u32* ref_offsets, il2x_u32 ref_count)
{
	return il2x_gc_alloc_common(size, IL2X_GC_KIND_RAW, ref_offsets, ref_count);
}

void il2x_gc_add_roots(void* start, void* end)
{
	il2x_gc_root_range* range;
	if (start == 0 || end == 0 || start == end) return;
	range = (il2x_gc_root_range*)malloc(sizeof(il2x_gc_root_range));
	if (range == 0) return;
	range->start = (void**)start;
	range->end = (void**)end;
	IL2X_GC_HEAP_LOCK();
	range->next = il2x_gc_roots;
	il2x_gc_roots = range;
	IL2X_GC_HEAP_UNLOCK();
}

void il2x_gc_collect(void)
{
#if defined(IL2X_THREADS)
	/*
	 * Tests/Threading Allocation hammers GC.Collect from a dedicated thread. Stopping the world
	 * every millisecond for a full mark makes that test appear hung. Coalesce explicit collects
	 * until enough new bytes have been allocated; rare GC.Collect calls still run immediately.
	 */
	if (il2x_gc_allocated < il2x_gc_explicit_floor) return;
	il2x_gc_explicit_floor = il2x_gc_allocated + 1024 * 1024;
#endif
	il2x_gc_collect_world();
}

size_t il2x_gc_heap_size(void)
{
	size_t size;
	IL2X_GC_HEAP_LOCK();
	size = il2x_gc_allocated;
	IL2X_GC_HEAP_UNLOCK();
	return size;
}

il2x_bool il2x_gc_thread_attach(void)
{
	il2x_gc_thread* thread;
	if (il2x_gc_self != 0) return 1;
	thread = (il2x_gc_thread*)calloc(1, sizeof(il2x_gc_thread));
	if (thread == 0) return 0;
	thread->state = IL2X_GC_STATE_RUNNING;
	IL2X_GC_HEAP_LOCK();
	if (il2x_gc_stop_requested) thread->state = IL2X_GC_STATE_SAFEPOINT;
	thread->next = il2x_gc_threads;
	il2x_gc_threads = thread;
	il2x_gc_self = thread;
	IL2X_GC_HEAP_UNLOCK();
	il2x_gc_cooperate();
	return 1;
}

void il2x_gc_thread_detach(void)
{
	il2x_gc_thread** link;
	if (il2x_gc_self == 0) return;
	il2x_gc_cooperate();
	IL2X_GC_HEAP_LOCK();
	link = &il2x_gc_threads;
	while (*link != 0)
	{
		if (*link == il2x_gc_self)
		{
			*link = il2x_gc_self->next;
			break;
		}
		link = &(*link)->next;
	}
	free(il2x_gc_self);
	il2x_gc_self = 0;
	IL2X_GC_HEAP_UNLOCK();
}

void il2x_gc_suspend(void)
{
	IL2X_GC_HEAP_LOCK();
	il2x_gc_suspended += 1;
	IL2X_GC_HEAP_UNLOCK();
}

void il2x_gc_resume(void)
{
	int run = 0;
	IL2X_GC_HEAP_LOCK();
	if (il2x_gc_suspended > 0) il2x_gc_suspended -= 1;
	if (il2x_gc_suspended == 0 && il2x_gc_deferred) run = 1;
	IL2X_GC_HEAP_UNLOCK();
	if (run) il2x_gc_collect_world();
}

void* il2x_gc_shadow_checkpoint(void)
{
	return il2x_gc_self != 0 ? (void*)il2x_gc_self->shadow : 0;
}

void il2x_gc_unwind_shadow(void* checkpoint)
{
	if (il2x_gc_self != 0) il2x_gc_self->shadow = (il2x_gc_frame*)checkpoint;
}

void il2x_gc_blocking_enter(void)
{
#if defined(IL2X_THREADS)
	if (il2x_gc_self != 0) il2x_gc_self->state = IL2X_GC_STATE_BLOCKING;
#endif
}

void il2x_gc_blocking_leave(void)
{
#if defined(IL2X_THREADS)
	if (il2x_gc_self == 0) return;
	while (il2x_gc_stop_requested)
		il2x_gc_yield();
	il2x_gc_self->state = IL2X_GC_STATE_RUNNING;
	il2x_gc_cooperate();
#endif
}

int il2x_gc_mutex_block_enter(void)
{
#if defined(IL2X_THREADS)
	/*
	 * Poll first so we are not RUNNING through a STW, then count the OS wait as BLOCKING.
	 * Only RUNNING mutators enter: SAFEPOINT is the collector; BLOCKING is already stopped.
	 */
	if (il2x_gc_self == 0 || il2x_gc_self->state != IL2X_GC_STATE_RUNNING) return 0;
	il2x_gc_cooperate();
	if (il2x_gc_self->state != IL2X_GC_STATE_RUNNING) return 0;
	il2x_gc_self->state = IL2X_GC_STATE_BLOCKING;
	return 1;
#else
	return 0;
#endif
}

void il2x_gc_mutex_block_leave(int entered)
{
	/*
	 * Must park until !stop_requested before RUNNING again. Resuming mid-collection would let this
	 * thread mutate the heap (or pop shadow frames) while the collector marks without a write barrier.
	 * Safe only because GC-internal locks use il2x_raw_mutex — never park while holding the heap lock.
	 */
	if (entered) il2x_gc_blocking_leave();
}

void il2x_gc_safepoint_slow(void)
{
	il2x_gc_cooperate();
}

/* Real function for any TU that took the address before the portable header macro; also satisfies the decl in il2x_gc.h. */
#undef il2x_gc_safepoint
void il2x_gc_safepoint(void)
{
	il2x_gc_safepoint_slow();
}

void il2x_gc_frame_push(il2x_gc_frame* frame)
{
	if (il2x_gc_self == 0) il2x_gc_thread_attach();
	il2x_gc_cooperate();
	frame->previous = il2x_gc_self->shadow;
	il2x_gc_self->shadow = frame;
}

void il2x_gc_frame_pop(il2x_gc_frame* frame)
{
	if (il2x_gc_self == 0) return;
	il2x_gc_cooperate();
	if (il2x_gc_self->shadow == frame) il2x_gc_self->shadow = frame->previous;
}
