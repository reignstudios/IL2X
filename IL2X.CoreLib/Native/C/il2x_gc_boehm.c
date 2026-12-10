/*
 * IL2X GC backend: Boehm-Demers-Weiser conservative collector (3rdParty/bdwgc).
 *
 * For programs that start threads (IL2X_THREADS) the collector is built with thread support. Threads are
 * created by the runtime, not by the wrappers of the collector, and register themselves.
 *
 * Emscripten (Wasm / asm.js): the collector cannot find the data segment of the program (DATASTART and
 * DATAEND are placeholders in gcconfig.h), so static fields are registered through il2x_gc_add_roots.
 * Boehm has no thread support there yet, so GC_THREADS is left off even when the program uses the
 * threaded runtime for locks on a single thread.
 *
 * NaCl: bdwgc has upstream NACL support (USE_MMAP_ANON). Anonymous mmap must not request PROT_EXEC
 * under sel_ldr (build with NO_EXECUTE_PERMISSION). GC_THREADS works with newlib pthreads.
 */
#include "il2x_gc.h"
#include "il2x_jit.h"

#include <string.h>

#if defined(IL2X_THREADS) && !defined(__EMSCRIPTEN__)
#if !defined(GC_THREADS)
#define GC_THREADS 1
#endif
/* keeps the collector from declaring its thread creation wrappers, for which it includes the system headers */
#define GC_NO_THREAD_DECLS 1
#define GC_NO_THREAD_REDIRECTS 1
#endif

#include <gc.h>

#if defined(IL2X_JIT) || defined(__EMSCRIPTEN__)
#define IL2X_GC_REGISTER_ROOTS 1
#endif

#if defined(IL2X_GC_REGISTER_ROOTS)
static void il2x_gc_boehm_add_roots(void* start, void* end)
{
	GC_add_roots(start, end);
}
#endif

void il2x_gc_init(void)
{
#if defined(__native_client__)
	/*
	 * sel_ldr's untrusted address space is limited (ILP32). Cap the heap early so pthread_create
	 * can still map stacks after Boehm's initial mmap (ENOMEM was seen with a larger/default heap).
	 */
	/* Threads need headroom for stacks; RegularExpressions can need tens of MiB for large matches. */
	GC_set_max_heap_size((size_t)96 * 1024 * 1024);
#endif
	GC_INIT();
#if defined(IL2X_THREADS) && defined(GC_THREADS)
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
#if defined(IL2X_GC_REGISTER_ROOTS)
	/* Emscripten and the LLVM JIT: the collector does not see the data segment on its own. */
	if (start != end) GC_add_roots(start, end);
#else
	/* the collector scans the static data of the program on its own */
	(void)start;
	(void)end;
#endif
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

#if defined(IL2X_THREADS) && defined(GC_THREADS) && defined(__native_client__)
/* NaCl has no GC_get_stack_base (returns GC_UNIMPLEMENTED); Boehm's own NACL pthread path uses this. */
static void* il2x_gc_nacl_attach(struct GC_stack_base* base, void* arg)
{
	il2x_bool* ok = (il2x_bool*)arg;
	*ok = (il2x_bool)(GC_register_my_thread(base) == GC_SUCCESS);
	return 0;
}
#endif

il2x_bool il2x_gc_thread_attach(void)
{
#if defined(IL2X_THREADS) && defined(GC_THREADS) && defined(__native_client__)
	il2x_bool ok = 0;
	GC_call_with_stack_base(il2x_gc_nacl_attach, &ok);
	return ok;
#elif defined(IL2X_THREADS) && defined(GC_THREADS)
	struct GC_stack_base base;
	return (il2x_bool)(GC_get_stack_base(&base) == GC_SUCCESS && GC_register_my_thread(&base) == GC_SUCCESS);
#else
	return 0;
#endif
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
