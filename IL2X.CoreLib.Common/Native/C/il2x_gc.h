/*
 * IL2X garbage collector interface.
 *
 * Generated code and the runtime only ever talk to the collector through these functions, so a GC backend
 * is one source file implementing them (il2x_gc_<backend>.c). Exactly one backend is linked into a program.
 */
#ifndef IL2X_GC_H
#define IL2X_GC_H

#include "il2x_platform.h"

/* Called once before any allocation. */
void il2x_gc_init(void);

/* Called once when the program exits normally. */
void il2x_gc_shutdown(void);

/*
 * Allocates a managed object instance (il2x_object header + payload). PortableGC traces it with the
 * type's gc_ref_offsets. Boehm treats this like GC_MALLOC. Returns 0 when out of memory.
 */
void* il2x_gc_alloc(size_t size);

/* Allocates zeroed memory that never contains references to managed objects. Returns 0 when out of memory. */
void* il2x_gc_alloc_atomic(size_t size);

/*
 * Allocates a block whose payload is only managed-reference slots (pointer-sized). PortableGC traces
 * every aligned word. Use for runtime pointer tables (e.g. reflection Type caches). Returns 0 when OOM.
 */
void* il2x_gc_alloc_refs(size_t size);

/*
 * Allocates a raw runtime blob with an explicit reference descriptor (byte offsets of managed refs
 * within the payload). PortableGC traces only those slots — never guesses from contents. Returns 0 when OOM.
 */
void* il2x_gc_alloc_raw(size_t size, const il2x_u32* ref_offsets, il2x_u32 ref_count);

/*
 * Tells the collector that [start, end) is static storage that may hold references to managed objects.
 * The generated startup code registers every static field that can hold a reference.
 * Backends that discover static data on their own may ignore this.
 */
void il2x_gc_add_roots(void* start, void* end);

/*
 * Memory of the runtime in which every word may hold a reference to a managed object: zeroed, never moved,
 * and kept until il2x_gc_free_roots is called for it. The address is a multiple of the size of a pointer.
 * The thread static fields of a thread live in such a block, and only a program that has such fields
 * (IL2X_THREAD_STATICS) has these functions. Returns 0 when there is no memory.
 */
#if defined(IL2X_THREAD_STATICS)
void* il2x_gc_alloc_roots(size_t size);
void il2x_gc_free_roots(void* block);
#endif

/* Runs a full collection if the backend supports collecting. */
void il2x_gc_collect(void);

/* Bytes currently reserved for the managed heap. */
size_t il2x_gc_heap_size(void);

/*
 * The bytes of all objects the calling thread has created so far (GC.GetAllocatedBytesForCurrentThread):
 * a count that only grows, whatever a collection has freed. 0 for a thread the collector does not know.
 */
il2x_u64 il2x_gc_thread_allocated(void);

/* Number of full collections completed since process start (PortableGC; 0 on other backends). */
unsigned long il2x_gc_collection_count(void);

/* 1 when this binary was built with IL2X_GC_STRESS (PortableGC); else 0. */
int il2x_gc_stress_active(void);

/*
 * Weak slots. A weak slot is a pointer-sized field of a collected object (its owner) that refers to a target
 * without keeping it alive: the collector empties the slot when it frees the target. The owner calls
 * il2x_gc_weak_add once, on a slot that is still zero, before the first set; the registration ends by itself
 * when the owner is freed. What a slot holds belongs to the backend, so it is only read and written through
 * il2x_gc_weak_get and il2x_gc_weak_set, and the field must be of a type the collector does not follow
 * (an integer). A target that is not a collected object (a string literal) is never emptied.
 *
 * An ephemeron is two such slots in one owner, a key and a value: the value and what it refers to stay alive
 * only as long as the key does, even when the value refers to the key, and both slots are emptied when the
 * key is freed. Both are read and written with the weak slot functions.
 *
 * In a program with finalizers (IL2X_FINALIZERS) a slot added with il2x_gc_weak_add is emptied before the
 * finalizer of its target runs, and one added with il2x_gc_weak_add_tracking when the target is freed, so
 * it still finds a target whose finalizer has kept it alive. Without finalizers the two are the same.
 *
 * Only a program that can create a weak slot (IL2X_WEAK_REFERENCES, set by the compiler when the program
 * can reach one of these functions) has them and the part of the collector behind them. The backend that
 * never collects just stores the target.
 */
#if defined(IL2X_WEAK_REFERENCES)
void il2x_gc_weak_add(void* slot);
void il2x_gc_weak_set(void* slot, void* target);
void* il2x_gc_weak_get(void* slot);
void il2x_gc_ephemeron_add(void* key_slot, void* value_slot);
#if defined(IL2X_FINALIZERS)
void il2x_gc_weak_add_tracking(void* slot);
#else
#define il2x_gc_weak_add_tracking(slot) il2x_gc_weak_add(slot)
#endif
#endif

/*
 * Finalizers. Only a program that creates objects of a class with a finalizer (IL2X_FINALIZERS, set by the
 * compiler) has these functions and the part of the collector behind them.
 *
 * il2x_gc_finalizer_add says that the finalizer of an object has to run once the object is dead, and
 * il2x_gc_finalizer_remove takes that back; both can be called any number of times for an object, which is
 * always a collected object of the program (never a string literal). A collection that finds such an object
 * dead keeps it, and everything it refers to, and hands it out through il2x_gc_finalizer_take, once: from
 * then on the object is like any other, alive for as long as something refers to it. The collection sets
 * il2x_gc_finalizers_due, which the runtime clears when it has seen to them.
 *
 * In the order of a collection: weak slots are emptied before the objects with finalizers are found, so a
 * weak slot never hands out an object whose finalizer is about to run (but for the slots added with
 * il2x_gc_weak_add_tracking), and ephemerons after it, so the value of a key that waits for its finalizer
 * is still there when the finalizer runs.
 */
#if defined(IL2X_FINALIZERS)
void il2x_gc_finalizer_add(void* object);
void il2x_gc_finalizer_remove(void* object);
void* il2x_gc_finalizer_take(void);            /* 0: none is due */
il2x_bool il2x_gc_finalizer_pending(void);     /* whether il2x_gc_finalizer_take would hand one out */
extern volatile il2x_bool il2x_gc_finalizers_due;
#endif

/*
 * Threads. The thread that calls il2x_gc_init is known to the collector. Every other thread calls
 * il2x_gc_thread_attach before it touches managed memory, so the collector can find the references on its
 * stack, and il2x_gc_thread_detach when it is done with managed memory. In programs that start threads
 * (IL2X_THREADS) the allocation functions are called by several threads at the same time.
 *
 * il2x_gc_thread_attach returns 0 when the collector cannot take the thread; backends for programs without
 * threads may implement both functions as empty ones.
 */
il2x_bool il2x_gc_thread_attach(void);
void il2x_gc_thread_detach(void);

/*
 * Like il2x_gc_thread_attach for a thread the runtime started. stack_marker is a local of an outer function
 * that holds no managed references and calls the rest of the thread through a call that is not inlined, so
 * every word that can hold a reference lies below it. PortableGC uses it as the stack end on platforms
 * whose stack-end call can overshoot (NaCl reports the end of a reused, larger stack block).
 */
il2x_bool il2x_gc_thread_attach_below(const volatile void* stack_marker);

/*
 * Asm.js logical-thread emulation (IL2X_THREAD_EMULATION): one il2x_gc_thread per logical thread.
 * Create links a mutator as BLOCKING (not current). Switch parks the leaving handle as BLOCKING and
 * activates entering as il2x_gc_self. Detach removes a specific handle (activates it first if needed).
 * Other GC backends no-op / return null.
 */
void* il2x_gc_emulation_current(void);
void* il2x_gc_emulation_create_mutator(void);
void il2x_gc_emulation_switch(void* leaving, void* entering);
void il2x_gc_emulation_detach(void* thread);
/*
 * Unlinks the shadow frames of the current mutator that lie in [low, high): the part of a logical
 * thread's frame stack that an exception left without running the frames' own pops.
 */
void il2x_gc_emulation_trim_shadow(const void* low, const void* high);
/*
 * Keeps an object alive for as long as the current mutator exists. A logical thread that was
 * started but has not run yet holds its Thread object only in a frame the collector cannot see.
 */
void il2x_gc_emulation_retain(void* object);

/*
 * Suspend / resume collections (PortableGC). While suspended, allocations must not collect; a collection
 * may be deferred and runs when GC resumes. Boehm and none treat these as no-ops.
 */
void il2x_gc_suspend(void);
void il2x_gc_resume(void);

/*
 * Shadow-stack checkpoint for exception unwinding. PortableGC returns the current shadow-stack top;
 * other backends return 0. il2x_gc_unwind_shadow restores that top after longjmp past C frames.
 */
void* il2x_gc_shadow_checkpoint(void);
void il2x_gc_unwind_shadow(void* checkpoint);

/*
 * Blocking-region transitions for stop-the-world (PortableGC). A thread in native wait/sleep/I/O calls
 * enter before blocking (counts as stopped) and leave on return (polls). Other backends no-op.
 *
 * Under conservative roots, wrappers that pass a managed buffer into a native wait/IO must keep that
 * object reachable for the whole blocked region via il2x_gc_set_blocking_root (or a volatile local
 * that remains in a scanned stack slot). Cleared automatically on outermost blocking_leave.
 */
void il2x_gc_blocking_enter(void);
void il2x_gc_blocking_leave(void);
void il2x_gc_set_blocking_root(void* object);

/*
 * Calls from compiled code into native code of the program: a P/Invoke method, or a call through an
 * unmanaged function pointer. As in .NET the thread is outside compiled code for the whole call, however
 * long the function takes: it counts as stopped for a collection, which finds its references in what the
 * thread had on its stack and in its registers when it left. The compiler puts il2x_gc_native_enter right
 * before such a call and il2x_gc_native_leave right after it, with nothing in between;
 * [SuppressGCTransition] leaves both out. il2x_gc_native_leave keeps the error code of the system
 * (GetLastError, errno) that the function left behind.
 *
 * Only PortableGC in a program with threads needs this: BoehmGC stops threads from the outside, and a
 * program without threads has nobody to wait for. Everywhere else both are nothing at all.
 *
 * IL2X_GC_NATIVE_CAPTURE: where the collector reads the stacks and the registers of the threads and the
 * processor and the compiler are ones the runtime has il2x_gc_native_capture for, il2x_gc_native_enter is
 * two calls. il2x_gc_native_begin returns where the thread leaves its registers, and
 * il2x_gc_native_capture, a function without a frame, stores there the stack pointer and every register
 * a called function has to keep, as they are in the function that makes the native call, and then says
 * that the thread has stopped. That function has to be called by the code that makes the native call
 * itself: any function in between has saved registers of its caller in a frame that is gone when the
 * native function runs. See "Leaving for native code" in il2x_gc_portable.c.
 * --define IL2X_GC_NO_NATIVE_CAPTURE takes the one function of every other platform, which copies the
 * registers and the end of the stack (not for the LLVM target, whose code makes the two calls itself).
 */
#if defined(IL2X_THREADS) && defined(IL2X_PORTABLE_GC)
#if defined(IL2X_GC_CONSERVATIVE) && !defined(IL2X_GC_NO_NATIVE_CAPTURE) && !defined(__native_client__) && !defined(__EMSCRIPTEN__)
#if (defined(IL2X_COMPILER_MSVC) && defined(_M_X64) && !defined(_M_ARM64EC)) \
	|| (defined(IL2X_GNU_EXTENSIONS) && defined(__x86_64__) && !defined(__ILP32__))
#define IL2X_GC_NATIVE_CAPTURE 1
#if defined(_WIN32)
#define IL2X_GC_NATIVE_REGISTERS 28 /* rbx rbp rsi rdi r12 to r15, xmm6 to xmm15 */
#else
#define IL2X_GC_NATIVE_REGISTERS 6 /* rbx rbp r12 to r15 */
#endif
#elif (defined(IL2X_COMPILER_MSVC) && defined(_M_ARM64)) \
	|| (defined(IL2X_GNU_EXTENSIONS) && defined(__aarch64__) && !defined(__ILP32__))
#define IL2X_GC_NATIVE_CAPTURE 1
#define IL2X_GC_NATIVE_REGISTERS 19 /* x19 to x29, d8 to d15 */
#elif defined(IL2X_GNU_EXTENSIONS) && defined(__riscv) && defined(__riscv_xlen) && __riscv_xlen == 64 \
	&& defined(__riscv_flen) && __riscv_flen == 64
#define IL2X_GC_NATIVE_CAPTURE 1
#define IL2X_GC_NATIVE_REGISTERS 24 /* s0 to s11, fs0 to fs11 */
#endif
#endif
#if defined(IL2X_GC_NATIVE_CAPTURE)
void** il2x_gc_native_begin(void);
void il2x_gc_native_capture(void** left);
#define il2x_gc_native_enter() il2x_gc_native_capture(il2x_gc_native_begin())
#else
void il2x_gc_native_enter(void);
#endif
void il2x_gc_native_leave(void);
#else
#define il2x_gc_native_enter() ((void)0)
#define il2x_gc_native_leave() ((void)0)
#endif

/*
 * The reverse: native code calls a function of the program (a delegate that was turned into a function
 * pointer, an [UnmanagedCallersOnly] method). il2x_gc_callback_enter makes the thread one that runs
 * compiled code, whatever it was before: a thread that is inside il2x_gc_native_enter or a blocking
 * region comes back from it, and a thread the collector has never seen (one that native code started) is
 * attached. il2x_gc_callback_leave puts back what was there. Both are called by a function that holds no
 * managed references itself, around the call of the one that does.
 */
typedef struct il2x_gc_callback
{
	void* blocking_root; /* of the blocking region the thread was called back from */
	unsigned blocking_depth; /* of that region; 0: the thread was running compiled code */
	int attached; /* the thread came from native code for this call: none of the program's code is on its stack before or after */
} il2x_gc_callback;

void il2x_gc_callback_enter(il2x_gc_callback* saved);
void il2x_gc_callback_leave(il2x_gc_callback* saved);

/*
 * Mutex acquire helpers (PortableGC). Contended il2x_mutex_lock waits must count as blocking; the collector
 * thread (already SAFEPOINT) must not nest blocking_leave or it deadlocks on stop_requested.
 * Returns 1 when leave must be paired. Other backends return 0 / no-op.
 */
int il2x_gc_mutex_block_enter(void);
void il2x_gc_mutex_block_leave(int entered);

/* Managed safepoint poll (loop back-edges / calls). Other backends no-op. */
void il2x_gc_safepoint(void);

/*
 * Stress-only (IL2X_GC_STRESS_ATTACH_RACE*): wait until stop_requested so a new thread's
 * attach lands mid-STW. No-op in normal builds.
 */
void il2x_gc_stress_wait_for_stw(void);

/*
 * Stress selfcheck of conservative PortableGC (IL2X_GC_ENTRY_FRAME_CHECK): entry_local is a local of the
 * thread's entry frame (main, or the first function of a started thread) after the thread is attached.
 * Aborts unless the recorded stack end is above it and within a sane distance.
 */
#if defined(IL2X_PORTABLE_GC) && defined(IL2X_GC_STRESS) && defined(IL2X_GC_CONSERVATIVE)
#define IL2X_GC_ENTRY_FRAME_CHECK 1
void il2x_gc_stress_check_entry_frame(const volatile void* entry_local);
#endif

#endif
