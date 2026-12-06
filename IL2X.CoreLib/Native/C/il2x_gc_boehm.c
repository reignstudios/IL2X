/*
 * IL2X GC backend: Boehm-Demers-Weiser conservative collector (3rdParty/bdwgc).
 *
 * For programs that start threads (IL2X_THREADS) the collector is built with thread support. Threads are
 * created by the runtime, not by the wrappers of the collector, and register themselves.
 */
#include "il2x_gc.h"
#include "il2x_jit.h"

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

#if defined(IL2X_JIT)
static void il2x_gc_boehm_add_roots(void* start, void* end)
{
	GC_add_roots(start, end);
}
#endif

void il2x_gc_init(void)
{
	GC_INIT();
#if defined(IL2X_THREADS)
	GC_allow_register_threads();
#endif
#if defined(IL2X_JIT)
	/*
	 * The collector finds static data by asking the operating system for the data of the executable and of
	 * the loaded libraries. A program in the LLVM JIT is neither, so its static data is registered here.
	 */
	il2x_jit_add_roots(il2x_gc_boehm_add_roots);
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

size_t il2x_gc_heap_size(void)
{
	return GC_get_heap_size();
}

il2x_bool il2x_gc_thread_attach(void)
{
#if defined(IL2X_THREADS)
	struct GC_stack_base base;
	return (il2x_bool)(GC_get_stack_base(&base) == GC_SUCCESS && GC_register_my_thread(&base) == GC_SUCCESS);
#else
	return 0;
#endif
}

void il2x_gc_thread_detach(void)
{
#if defined(IL2X_THREADS)
	GC_unregister_my_thread();
#endif
}
