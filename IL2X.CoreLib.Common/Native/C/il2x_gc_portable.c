/*
 * IL2X PortableGC: precise, non-moving, C89 mark-sweep collector.
 *
 * Roots: platform table selects shadow-stack slots (emitter) or conservative native
 * stack+register scan (IL2X_GC_CONSERVATIVE); plus static ranges from il2x_gc_add_roots.
 * Heap tracing: compiler-emitted gc_ref_offsets on il2x_type (precise either way).
 * Interior / one-past-end: page-keyed object directory (conservative pads each alloc by a word).
 *
 * STW: stop_requested flag + per-thread state (RUNNING / SAFEPOINT / BLOCKING).
 * Mutators cooperate at publish/alloc/safepoint polls; native waits use blocking
 * enter/leave. Collector waits until every other thread is SAFEPOINT or BLOCKING,
 * then mark/sweep under the heap mutex. Does not use an RW-lock (shared acquirers
 * can starve the writer on SRWLOCK).
 *
 * IL2X_GC_STRESS diagnostic modes (do not change what a non-stress build frees):
 *   - Poison + quarantine: unmarked payloads are filled with IL2X_GC_POISON_BYTE and
 *     never reused; each block keeps alloc serial/kind/type/site for UAF attribution.
 *   - Precise-vs-conservative report: after the precise mark, native stacks/registers
 *     of stopped threads are scanned only to log blocks the conservative scan reaches
 *     that precise marking missed (missing roots). Nothing is kept alive by that scan.
 *
 * STW leave/cooperate race proof hooks (off by default; IL2X_EXTRA_CFLAGS, requires STRESS):
 *   -DIL2X_GC_STRESS_LEAVE_RACE_OLD — broken leave + broken cooperate (no post-RUNNING re-check),
 *     with sleeps in the TOCTOU windows and before mark; HttpServer should fault almost every run.
 *   -DIL2X_GC_STRESS_LEAVE_RACE — same sleeps with fixed SAFEPOINT leave and cooperate re-check loop.
 *
 * STW attach/cooperate race proof hooks (off by default; IL2X_EXTRA_CFLAGS, requires STRESS):
 *   -DIL2X_GC_STRESS_ATTACH_RACE_OLD — restore cooperate early-return on (collecting && SAFEPOINT)
 *     (any parked thread, not only the STW owner). il2x_thread_main waits for stop_requested
 *     before attach so new threads join mid-STW; Thread_Run→frame_push hits mutator-while-stopped.
 *   -DIL2X_GC_STRESS_ATTACH_RACE — same wait-for-STW with identity-keyed STW-owner skip only.
 */
#if defined(__linux__) && !defined(_GNU_SOURCE)
#define _GNU_SOURCE 1 /* pthread_getattr_np for stack bounds; must precede the first system header */
#endif
#include "il2x_gc_portable.h"
#include "il2x_runtime.h"
#include "il2x_atomic.h"

#include <errno.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <time.h>
#if defined(IL2X_GC_CONSERVATIVE) || defined(IL2X_GC_STRESS)
#include <setjmp.h>
#define IL2X_GC_HAS_STACK_SCAN 1
#endif
#if defined(IL2X_GC_STRESS)
#if defined(IL2X_COMPILER_MSVC)
#include <intrin.h>
#endif
#if defined(__linux__) || defined(__APPLE__)
#include <execinfo.h>
#endif
#endif
#if defined(IL2X_GC_HAS_STACK_SCAN) && (defined(__linux__) || defined(__APPLE__) || defined(__native_client__))
#include <pthread.h>
#endif
#if defined(IL2X_GC_HAS_STACK_SCAN) && defined(__EMSCRIPTEN__)
#include <emscripten/stack.h>
#endif
#if defined(_WIN32)
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) unsigned long __stdcall GetTickCount(void);
#endif
#endif
#if defined(IL2X_GC_CONSERVATIVE)
/* Trailing pad so one-past-end payload pointers still hit the page directory (Boehm-style).
 * Negative control: --define IL2X_GC_NEG_NO_PAD (or IL2X_EXTRA_CFLAGS -DIL2X_GC_NEG_NO_PAD). */
#if defined(IL2X_GC_NEG_NO_PAD)
#define IL2X_GC_ALLOC_PAD 0
#else
#define IL2X_GC_ALLOC_PAD sizeof(void*)
#endif
#else
#define IL2X_GC_ALLOC_PAD 0
#endif

/* Empty by default: noinline was a Vectors bisect probe and must not ship (except park SP and the stop frames below). */
#define IL2X_GC_NOINLINE
#if defined(IL2X_GC_HAS_STACK_SCAN)
/*
 * Not __GNUC__: Clang does not define it where it compiles for the ABI of Microsoft, and the attribute
 * was left out there.
 */
#if defined(IL2X_COMPILER_MSVC)
#define IL2X_GC_PARK_NOINLINE __declspec(noinline)
#elif defined(IL2X_GNU_EXTENSIONS)
#define IL2X_GC_PARK_NOINLINE __attribute__((noinline))
#else
#error "PortableGC: no way known to keep this compiler from inlining a function, which the functions that stop a thread need. Add one to IL2X_GC_PARK_NOINLINE."
#endif
/*
 * For a function that owns a stop frame: one with the local whose address tells il2x_gc_park_capture
 * where the frame of the function that stops the thread lies. Such a function has to be a function of
 * its own. Where the compiler sees its callers (the program as one C file, a program that is optimized
 * when it is linked) and copies it into one, the local lies in the frame of that caller, which is as
 * large as the method of the program it belongs to: more words than a thread has room for then lie
 * between the stop and the frame it names (IL2X_GC_PARK_KEPT_WORDS).
 * Negative control: --define IL2X_GC_NEG_INLINE_STOP_FRAME leaves the choice to the compiler again.
 */
#if defined(IL2X_GC_NEG_INLINE_STOP_FRAME)
#define IL2X_GC_STOP_FRAME
#else
#define IL2X_GC_STOP_FRAME IL2X_GC_PARK_NOINLINE
#endif
#else
#define IL2X_GC_STOP_FRAME
#endif
#define IL2X_GC_STORE_PTR(dest, value) do { *(void**)(dest) = (void*)(value); } while (0)
#define IL2X_GC_LOAD_PTR(src) (*(void**)(src))

/*
 * Full barrier for the STW Dekker handshake (store state/stop then load the other).
 * volatile alone is not a store-load barrier on x86 (gcc/clang/MSVC) or weaker ARM.
 * Chosen over locking leave: uncontended path stays fence-only (no kernel lock).
 * Backing: il2x_atomic_memory_barrier — MSVC InterlockedExchange, gcc/clang
 * __atomic_thread_fence(seq_cst) / __sync_synchronize. Threaded builds already require
 * that atomic backend; single-threaded hosted builds are a no-op. C89-without-atomics
 * cannot enable IL2X_THREADS today (il2x_atomic.c #error); if that ever changes, the
 * stop publish and RUNNING flip must share one runtime lock instead.
 */
#if defined(IL2X_THREADS)
#define IL2X_GC_FULL_BARRIER() il2x_atomic_memory_barrier()
#else
#define IL2X_GC_FULL_BARRIER() ((void)0)
#endif

/*
 * ---- Who pays for that barrier ----
 *
 * A thread that says it runs again (il2x_gc_set_running) stores its state and then reads whether a
 * collection asks it to stop; the collector stores its request and then reads the states. One of the two
 * has to see the other's store, which a processor promises only with a full barrier between the store
 * and the read. At the thread that is one slow instruction every time it comes back from native code
 * (4 to 8 ns on x64), at the collector it is once in a collection.
 *
 * IL2X_GC_COLLECTOR_FLUSHES: the collector pays, as in .NET. After it has stored its request it asks the
 * system to run a barrier on every processor that runs a thread of this process (il2x_gc_flush_others),
 * and the threads have none. For each other thread there is then a moment, after the request was stored,
 * at which all it had stored was visible: a store of "running" before that moment is one the collector
 * reads, and a read of the request after it finds the request.
 *
 *   Windows from Vista on   FlushProcessWriteBuffers. Windows XP has no such call, so a program for
 *                           win-xp keeps the barrier at the thread (the platform decides, il2x_platform.h).
 *   Linux on x64 and ARM64  membarrier (private, expedited), which a process has to register for. A
 *                           system that refuses the registration (a sandbox that filters the call, a
 *                           kernel built without it) leaves the barrier at the thread:
 *                           il2x_gc_barrier_here, set once before the program has a second thread.
 *   everything else         the barrier at the thread. RISC-V: the kernel's membarrier lacked a barrier
 *                           there when a processor changed address spaces, before a fix of late 2023.
 *                           macOS has no call that promises it.
 *
 * --define IL2X_GC_NO_COLLECTOR_FLUSH puts the barrier back at the threads everywhere (to compare).
 * Negative control: --define IL2X_GC_NEG_NO_FLUSH leaves the flush out and the threads without a
 * barrier, so nothing holds the two apart. A processor then shows the fault once in very many
 * collections (none in 200,000 on a Core i7-12700K), so the control also makes it long enough to be
 * seen: a thread that comes back from native code reads the request, waits, and only then stores that
 * it runs (il2x_gc_native_leave), which is the order a processor may give the two without a barrier.
 */
#if defined(IL2X_THREADS) && !defined(IL2X_GC_NO_COLLECTOR_FLUSH)
#if defined(_WIN32) && IL2X_WINDOWS_HAS(0x0600)
#define IL2X_GC_COLLECTOR_FLUSHES 1
#define IL2X_GC_FLUSH_WINDOWS 1
#elif defined(__linux__) && (defined(__x86_64__) || defined(__aarch64__)) && !defined(__EMSCRIPTEN__) && !defined(__native_client__)
#define IL2X_GC_COLLECTOR_FLUSHES 1
#define IL2X_GC_FLUSH_LINUX 1
#endif
#endif
#if defined(IL2X_GC_FLUSH_WINDOWS)
#define IL2X_GC_RUNS_BARRIER() ((void)0)
#elif defined(IL2X_GC_FLUSH_LINUX)
static int il2x_gc_barrier_here = 1;
#define IL2X_GC_RUNS_BARRIER() do { if (il2x_gc_barrier_here) IL2X_GC_FULL_BARRIER(); } while (0)
#else
#define IL2X_GC_RUNS_BARRIER() IL2X_GC_FULL_BARRIER()
#endif

/*
 * In front of the store that says a thread has stopped: whoever reads that state also reads everything
 * the thread stored before it. x86 keeps the stores of a processor in their order, so nothing is needed
 * there; elsewhere this is the full barrier.
 */
#if defined(__x86_64__) || defined(_M_X64) || defined(__i386__) || defined(_M_IX86)
#define IL2X_GC_STOPS_BARRIER() ((void)0)
#else
#define IL2X_GC_STOPS_BARRIER() IL2X_GC_FULL_BARRIER()
#endif

#define IL2X_GC_PAGE_SHIFT 12
#define IL2X_GC_PAGE_SIZE ((size_t)1 << IL2X_GC_PAGE_SHIFT)
#define IL2X_GC_PAGE_BUCKETS_AT_START 1024 /* a power of two, as every size of the table is */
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

#if defined(IL2X_GC_STRESS)
#define IL2X_GC_POISON_BYTE 0xD1
#define IL2X_GC_DIAG_FRAMES 8
#endif
#if defined(IL2X_GC_STRESS_LEAVE_RACE) || defined(IL2X_GC_STRESS_LEAVE_RACE_OLD)
#if !defined(IL2X_GC_STRESS)
#error IL2X_GC_STRESS_LEAVE_RACE* requires IL2X_GC_STRESS (--gc-stress)
#endif
#define IL2X_GC_STRESS_LEAVE_RACE_HOOK 1
#ifndef IL2X_GC_STRESS_LEAVE_RACE_MS
#define IL2X_GC_STRESS_LEAVE_RACE_MS 1u
#endif
#endif
#if defined(IL2X_GC_STRESS_ATTACH_RACE) || defined(IL2X_GC_STRESS_ATTACH_RACE_OLD)
#if !defined(IL2X_GC_STRESS)
#error IL2X_GC_STRESS_ATTACH_RACE* requires IL2X_GC_STRESS (--gc-stress)
#endif
#define IL2X_GC_STRESS_ATTACH_RACE_HOOK 1
#endif

/*
 * What the collector keeps in front of an object, in two parts.
 *
 * il2x_gc_object is the part every object has, directly in front of its payload: an il2x_gc_object* is
 * always the payload less IL2X_GC_OBJECT_SIZE, whatever the object is. It is 16 bytes with pointers of
 * 64 bits (12 with pointers of 32 bits, rounded up to 16).
 *
 * il2x_gc_long lies in front of that, and only a large object has it (memory of its own from the C
 * library, which begins there): the link of the list of all large objects and the size. A small object,
 * one in a cell (IL2X_GC_SMALL), has neither: it is in no list, its mark is a bit of its block, and its
 * size, which is below 512, is in the upper half of its flags. So a small object costs 16 bytes of
 * header where it cost 32 (24 with pointers of 32 bits). Its cell begins at its il2x_gc_object.
 *
 * A stress build keeps what it wants to know of every object (where it was made, when it died) in
 * il2x_gc_long, and its dead objects are linked there, so there a small object has that part as well
 * (IL2X_GC_SMALL_FRONT): its cell begins at its il2x_gc_long. Everything else is the same in both
 * builds, and the size of a small object is read from its flags in a stress build too, which checks it
 * against the one in il2x_gc_long before each mark (il2x_gc_cells_selfcheck).
 *
 * Nothing but the macros and functions here knows where a field lies: IL2X_GC_LONG for the part in
 * front, il2x_gc_size for the size, IL2X_GC_CELL_OBJECT for the object of a cell.
 */
#define IL2X_GC_SMALL 0x40u      /* flags of an object: it lies in a cell, and its size is in the flags */
#define IL2X_GC_SMALL_SIZE_SHIFT 16
#define IL2X_GC_SMALL_SIZE(object) ((size_t)((object)->flags >> IL2X_GC_SMALL_SIZE_SHIFT))

typedef struct il2x_gc_object
{
	il2x_u32 flags;                  /* of a small object: its size in the upper 16 bits */
	il2x_u32 ref_count;              /* KIND_RAW only */
	const il2x_u32* ref_offsets;     /* KIND_RAW only */
} il2x_gc_object;

typedef struct il2x_gc_long
{
	struct il2x_gc_object* next_all;
	size_t size;
#if defined(IL2X_GC_STRESS)
	unsigned long alloc_serial;
	void* alloc_site;                /* immediate caller of the alloc entry */
	void* alloc_frames[IL2X_GC_DIAG_FRAMES];
	unsigned alloc_frame_count;
	const char* type_name;           /* snapshot before poison (managed name or kind tag) */
	unsigned long poison_collect_serial; /* collection that unmarked and quarantined this block */
	void* hint_stack_slot;           /* conservative-diff stack address from that collection, if any */
#endif
} il2x_gc_long;

/*
 * Both parts are rounded up so that the payload is aligned as before: to 16 bytes with pointers of 64
 * bits, where the C library and the cells give memory at multiples of 16, and to 8 bytes with pointers
 * of 32 bits (WASM i64 atomics).
 */
#define IL2X_GC_HEAD_ROUND (sizeof(void*) == 8 ? (size_t)16 : (size_t)8)
#define IL2X_GC_OBJECT_SIZE ((sizeof(il2x_gc_object) + IL2X_GC_HEAD_ROUND - 1) & ~(IL2X_GC_HEAD_ROUND - 1))
#define IL2X_GC_LONG_SIZE ((sizeof(il2x_gc_long) + IL2X_GC_HEAD_ROUND - 1) & ~(IL2X_GC_HEAD_ROUND - 1))
#define IL2X_GC_LONG(object) ((il2x_gc_long*)((il2x_u8*)(object) - IL2X_GC_LONG_SIZE))
#if defined(IL2X_GC_STRESS)
#define IL2X_GC_SMALL_FRONT IL2X_GC_LONG_SIZE
#else
#define IL2X_GC_SMALL_FRONT ((size_t)0)
#endif
/* the size of a small object has to fit the upper half of the flags, and no flag lies there */
typedef char il2x_gc_small_size_fits[sizeof(il2x_u32) == 4 ? 1 : -1];

/* The bytes of the payload of an object, as the program asked for them. */
static size_t il2x_gc_size(const il2x_gc_object* object)
{
#if defined(IL2X_GC_NEG_SMALL_HEADER)
	/* Negative control: the size of a small object is read where a large one has it. The tests must fail. */
	return ((const il2x_gc_long*)((const il2x_u8*)object - IL2X_GC_LONG_SIZE))->size;
#else
	if ((object->flags & IL2X_GC_SMALL) != 0) return IL2X_GC_SMALL_SIZE(object);
	return ((const il2x_gc_long*)((const il2x_u8*)object - IL2X_GC_LONG_SIZE))->size;
#endif
}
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

/*
 * In-flight alloc/return bridges. Grows with nesting (realloc); never age-drops. Abort only when
 * the heap cannot grow the buffer (OOM) — a fixed cap would reject valid deep recursion.
 */
#define IL2X_GC_RETAIN_INITIAL 8

#if defined(IL2X_GC_HAS_STACK_SCAN)
/*
 * What a thread leaves for the collector when it stops, besides the stack above sp:
 *
 *   jmp   the registers, as setjmp stores them.
 *   kept  the words between sp and the frame of the function that stopped the thread. The functions on
 *         the way to setjmp save registers of their caller in their own frames before they use them, so
 *         setjmp no longer sees those values. The frames end when the functions return, and what the
 *         thread calls next writes over them while the thread still counts as stopped: inside a call of
 *         native code, in a wait. A reference that the caller holds in such a register and nowhere else
 *         is found only here.
 *
 * A thread writes this while it runs, before it says that it has stopped, and never while it counts as
 * stopped: the collector reads it then. A thread that comes out of a stop and has to stop again before
 * it ran any code of the program keeps what it left: nothing has changed for the code that stopped,
 * and the collector it stops for may have begun to read.
 *
 * ---- Leaving for native code ----
 *
 * A call of native code is a stop like the others, and the one that has to be cheap: a program that
 * draws with a native library makes thousands of them in a frame. setjmp and the copy of the words above
 * sp cost 15 to 25 ns for each call. Where the runtime has il2x_gc_native_capture for the processor and
 * the compiler (IL2X_GC_NATIVE_CAPTURE, il2x_gc.h), the thread leaves in their place
 *
 *   registers  every register a called function has to keep, as it is in the function that makes the
 *              native call (native: 1), and sp is the stack pointer of that function.
 *
 * Nothing has to be copied then, because nothing stands between that function and the capture:
 * il2x_gc_native_capture has no frame and is called by the code that makes the native call itself, so
 * a register it stores is either a value of that function, or one of a caller further out that no
 * function on the way has saved, and what the functions on the way have saved lies in their frames,
 * which are above sp and live for the whole call. The native function saves what it changes of these
 * registers somewhere below sp, where nobody looks, and that is why they have to be left here.
 * il2x_gc_native_capture is machine code, not C: a C function may use a register before it stores it.
 *
 * Negative control: --define IL2X_GC_NEG_NATIVE_REGISTERS has the collector not read them
 * (NativeCallRoots then loses objects).
 */
#define IL2X_GC_PARK_KEPT_WORDS 256
/*
 * Linux and macOS with GCC or Clang: the registers a callee has to keep are saved in the frame of
 * il2x_gc_park_capture as well, because setjmp there cannot be relied on to store them as they are (see
 * there). IL2X_GC_NEG_MANGLED_REGISTERS is the negative control: without it NativeCallRoots fails with GCC
 * on Linux x64.
 */
#if defined(IL2X_GNU_EXTENSIONS) && (defined(__linux__) || defined(__APPLE__)) \
	&& !defined(__EMSCRIPTEN__) && !defined(__native_client__) && !defined(IL2X_GC_NEG_MANGLED_REGISTERS)
#define IL2X_GC_SAVES_REGISTERS_IN_FRAME 1
#endif
/*
 * How far above a local of the function that stops the thread its frame may reach, in bytes: the
 * registers it saved, the return address, the room a callee has in its caller's frame on Windows x64.
 * That is 19 slots at most for a function with a few words of locals; a slot has 8 bytes where
 * registers have 64 bits, also where pointers have 32 (NaCl). Compilers so far put 60 to 80 words
 * between sp and the end of this, optimized or not.
 */
#define IL2X_GC_PARK_ABOVE (32 * 8)
typedef struct il2x_gc_parked
{
	void* sp;
	jmp_buf jmp;
	unsigned kept_count;
	void* kept[IL2X_GC_PARK_KEPT_WORDS];
#if defined(IL2X_GC_NATIVE_CAPTURE)
	int native;
	void* registers[IL2X_GC_NATIVE_REGISTERS];
#endif
} il2x_gc_parked;
#endif

/*
 * A small object is one of at most IL2X_GC_CELL_MOST bytes, header and trailing pad included, and there is
 * a class of cells for every 16 bytes up to that: see "Small objects lie in blocks of cells". Here because
 * a thread has a block of its own for each class.
 */
#define IL2X_GC_CELL_MOST ((size_t)512) /* il2x_gc_cell_find relies on at most 512 */
#define IL2X_GC_CELL_CLASSES (IL2X_GC_CELL_MOST / 16 + 1)

struct il2x_gc_block;

typedef struct il2x_gc_thread
{
	il2x_gc_frame* shadow;
	void* retained; /* newest alloc/return until publish roots it (covers arg-eval→publish and return gaps) */
	void** retain_stack;
	unsigned retain_count;
	unsigned retain_capacity;
	void* thrown; /* in-flight exception across longjmp until the catch publishes it */
	volatile il2x_u32 state;
	/* Nesting depth for blocking_enter/leave — state alone is a flag and cannot nest safely. */
	unsigned blocking_depth;
	struct il2x_gc_thread* next;
	void* blocking_root;             /* hazard 3: managed object kept across blocking native calls */
	int foreign;                     /* attached by a call from native code: a thread the program did not start */
	int foreign_idle;                /* such a thread between two calls: no compiled code is on its stack */
	/*
	 * The blocks of cells the thread takes its small objects from without the heap lock, one for each
	 * class it has used since the last collection, and what it has taken from them since it last told
	 * the heap. See "The pools of a thread".
	 */
	struct il2x_gc_block* pool[IL2X_GC_CELL_CLASSES];
	il2x_u64 allocated_before;       /* bytes of all objects it has created, without pool_bytes (il2x_gc_thread_allocated) */
	size_t pool_bytes;               /* bytes its new small objects count for, not yet in il2x_gc_allocated */
	size_t pool_count;               /* those objects, not yet in il2x_gc_small_count */
	size_t pool_allowance;           /* pool_bytes may reach this before the thread has to ask again */
#if defined(IL2X_GC_HAS_STACK_SCAN)
	void* stack_lo;                  /* lowest address of the stack reservation */
	void* stack_hi;                  /* one past the highest stack address */
#if defined(IL2X_GC_NATIVE_CAPTURE)
	/*
	 * native_state, parked_sp and parked_registers are what il2x_gc_native_capture is given and writes,
	 * in this order and with nothing in between (il2x_gc_native_layout_* below hold the compiler to it).
	 */
	void* native_state;              /* the address of state */
#endif
	void* parked_sp;                 /* SP from deeper non-inlined callee after setjmp, or of the function that left for native code */
#if defined(IL2X_GC_NATIVE_CAPTURE)
	void* parked_registers[IL2X_GC_NATIVE_REGISTERS];
	int parked_native;               /* the thread left parked_registers: parked_jmp and parked_kept are of an older stop */
#endif
	void* diag_above;                /* collector: only scan stack strictly above this */
	jmp_buf parked_jmp;              /* register spills only — never longjmp'd */
	unsigned parked_kept_count;      /* see il2x_gc_parked */
	void* parked_kept[IL2X_GC_PARK_KEPT_WORDS];
	/*
	 * What the thread left when it went into native code that has called the program back since, one
	 * entry for each such call the thread is inside: the code that made the native call is still on the
	 * stack with its registers as they were, and gets them back when the callback returns.
	 * outer_wanted counts those calls. An entry is made when the thread stops next, which is the first
	 * time it writes over what it left (il2x_gc_park_capture).
	 */
	il2x_gc_parked* outer;
	unsigned outer_count;
	unsigned outer_capacity;
	unsigned outer_wanted;
#endif
#if defined(IL2X_GC_STRESS)
	unsigned long native_id;         /* OS thread id at attach (GetCurrentThreadId / gettid) */
	void* parked_frames[IL2X_GC_DIAG_FRAMES];
	unsigned parked_frame_count;
#endif
} il2x_gc_thread;

#if defined(IL2X_GC_NATIVE_CAPTURE)
/* what the machine code of il2x_gc_native_capture relies on: a compiler that lays it out otherwise does not compile this */
typedef char il2x_gc_native_layout_sp[offsetof(il2x_gc_thread, parked_sp) == offsetof(il2x_gc_thread, native_state) + sizeof(void*) ? 1 : -1];
typedef char il2x_gc_native_layout_registers[offsetof(il2x_gc_thread, parked_registers) == offsetof(il2x_gc_thread, native_state) + 2 * sizeof(void*) ? 1 : -1];
typedef char il2x_gc_native_layout_state[IL2X_GC_STATE_BLOCKING == 2u && sizeof(il2x_u32) == 4 && sizeof(void*) == 8 ? 1 : -1];
#endif

/* Peak retain_count observed on any thread (reported at shutdown). */
static unsigned il2x_gc_retain_high_water;

static il2x_gc_object* il2x_gc_all;
/*
 * The table of the page directory: il2x_gc_page_buckets chains of pages. It begins as the array below and
 * is doubled when the directory has more pages than it has buckets (il2x_gc_pages_grow), so that a chain
 * stays about one page long however large the heap is. It never shrinks. Read and changed under the heap
 * lock only; the thread that collects holds that lock.
 */
static il2x_gc_page* il2x_gc_pages_at_start[IL2X_GC_PAGE_BUCKETS_AT_START];
static il2x_gc_page** il2x_gc_pages = il2x_gc_pages_at_start;
static size_t il2x_gc_page_buckets = IL2X_GC_PAGE_BUCKETS_AT_START;
static size_t il2x_gc_page_count;             /* pages in the table */
static il2x_gc_page* il2x_gc_page_free;       /* recycled page directory nodes */
static il2x_gc_page_ref* il2x_gc_ref_free;    /* recycled page→object links */
static il2x_gc_root_range* il2x_gc_roots;
static il2x_gc_thread* il2x_gc_threads;
static size_t il2x_gc_thread_count;           /* how many are in that list; changed under the heap lock */
static IL2X_THREAD_LOCAL il2x_gc_thread* il2x_gc_self;
/* Public TLS mirror for IL2X_GC_RETAIN_RESET fast path (see il2x_gc_portable.h). */
IL2X_THREAD_LOCAL unsigned il2x_gc_tls_retain_count;

static size_t il2x_gc_allocated;
static size_t il2x_gc_threshold = 1024 * 1024;
static int il2x_gc_suspended;
static int il2x_gc_deferred;
static int il2x_gc_collecting;
/* Thread that owns the in-flight STW (collect_world); NULL when not collecting. */
static il2x_gc_thread* il2x_gc_stw_owner;
/* Exported for the fast safepoint macro in il2x_gc_portable.h (check before a call). */
volatile int il2x_gc_stop_requested;
#define il2x_gc_stop_requested_flag il2x_gc_stop_requested
static unsigned il2x_gc_stw_timeout_count; /* bug signal: should stay 0 with correct polls/blocking */
static size_t il2x_gc_stw_backoff_until;  /* skip pressure collects until allocated reaches this */
static unsigned long il2x_gc_collections_completed; /* completed full collections (always) */

#if defined(IL2X_GC_STRESS)
static il2x_gc_object* il2x_gc_quarantine;
static unsigned long il2x_gc_alloc_serial;
static unsigned long il2x_gc_collect_serial;
static unsigned long il2x_gc_quarantine_count;
static unsigned long il2x_gc_missing_root_reports;
static unsigned il2x_gc_poison_fault_reports; /* cap AV stories printed */
static unsigned long il2x_gc_stress_last_progress_ms;
static unsigned long il2x_gc_stress_collect_begin_ms;
#ifndef IL2X_GC_STRESS_HANG_MS
#define IL2X_GC_STRESS_HANG_MS 120000ul
#endif
/*
 * Set on the thread that collects for as long as the other threads are stopped. The functions of this
 * file that call the heap of the C library ask here first, and in a stress build a call from inside a
 * collection ends the program: the rule at il2x_gc_collect_world is checked by every stress run.
 * Negative control: --define IL2X_GC_NEG_HEAP_IN_STOP lets the mark make its room when it needs it, as
 * it used to, and every program that collects must end here.
 */
static IL2X_THREAD_LOCAL int il2x_gc_others_stopped;
static void il2x_gc_c_heap_call(const char* who)
{
	if (!il2x_gc_others_stopped) return;
	fprintf(stderr, "PortableGC selfcheck: %s calls the heap of the C library while the other threads are stopped\n", who);
	fflush(stderr);
	abort();
}
#define IL2X_GC_C_HEAP_CALL(who) il2x_gc_c_heap_call(who)
#else
#define IL2X_GC_C_HEAP_CALL(who) ((void)0)
#endif
#if defined(IL2X_GC_HAS_STACK_SCAN) && defined(_WIN32)
/* Layout matches MEMORY_BASIC_INFORMATION; keep a private typedef so we never include windows.h. */
typedef struct il2x_gc_memory_basic_information
{
	void* BaseAddress;
	void* AllocationBase;
	unsigned long AllocationProtect;
	size_t RegionSize;
	unsigned long State;
	unsigned long Protect;
	unsigned long Type;
} il2x_gc_memory_basic_information;
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) size_t __stdcall VirtualQuery(const void* address, void* buffer, size_t length);
#if defined(IL2X_GC_STRESS)
__declspec(dllimport) unsigned short __stdcall RtlCaptureStackBackTrace(unsigned long framesToSkip, unsigned long framesToCapture, void** backTrace, unsigned long* backTraceHash);
#endif
#endif
#endif

#if defined(IL2X_GC_HAS_STACK_SCAN)
static void il2x_gc_stack_bounds(void** lo, void** hi);
static void il2x_gc_park_capture(il2x_gc_thread* self, const volatile void* frame);
#if defined(IL2X_GC_STRESS)
#define il2x_gc_diag_park_capture il2x_gc_park_capture
#endif
#endif

#if defined(IL2X_THREADS)
#if defined(_WIN32)
/* Must match il2x_time.c (BOOL/int return) — single-file merges both translation units. */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) int __stdcall SwitchToThread(void);
__declspec(dllimport) unsigned long __stdcall GetCurrentThreadId(void);
__declspec(dllimport) void __stdcall Sleep(unsigned long milliseconds);
__declspec(dllimport) unsigned long __stdcall GetLastError(void);
__declspec(dllimport) void __stdcall SetLastError(unsigned long error);
#endif
static void il2x_gc_yield(void) { (void)SwitchToThread(); }
static unsigned long il2x_gc_native_thread_id(void) { return GetCurrentThreadId(); }
#else
#include <sched.h>
#include <unistd.h>
#if defined(__linux__)
#include <sys/syscall.h>
static unsigned long il2x_gc_native_thread_id(void) { return (unsigned long)syscall(SYS_gettid); }
#elif defined(__APPLE__)
#include <pthread.h>
static unsigned long il2x_gc_native_thread_id(void) { return (unsigned long)pthread_mach_thread_np(pthread_self()); }
#else
static unsigned long il2x_gc_native_thread_id(void) { return 0; }
#endif
static void il2x_gc_yield(void) { sched_yield(); }
#endif

/* ---- the barrier the collector has every other thread run: see "Who pays for that barrier" ---- */
#if defined(IL2X_GC_FLUSH_WINDOWS)
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void __stdcall FlushProcessWriteBuffers(void);
#endif
static void il2x_gc_flush_init(void) { }
static void il2x_gc_flush_others(void)
{
#if !defined(IL2X_GC_NEG_NO_FLUSH)
	FlushProcessWriteBuffers();
#endif
}
#elif defined(IL2X_GC_FLUSH_LINUX)
/* of <linux/membarrier.h>, which not every system has */
#define IL2X_GC_MEMBARRIER_PRIVATE_EXPEDITED 8
#define IL2X_GC_MEMBARRIER_REGISTER_PRIVATE_EXPEDITED 16
#if defined(SYS_membarrier)
#define IL2X_GC_SYS_MEMBARRIER SYS_membarrier
#elif defined(__x86_64__)
#define IL2X_GC_SYS_MEMBARRIER 324
#else
#define IL2X_GC_SYS_MEMBARRIER 283
#endif
/* Once, before the program has a second thread: until then every thread has its own barrier. */
static void il2x_gc_flush_init(void)
{
	if (syscall(IL2X_GC_SYS_MEMBARRIER, IL2X_GC_MEMBARRIER_REGISTER_PRIVATE_EXPEDITED, 0, 0) == 0)
		il2x_gc_barrier_here = 0;
}
static void il2x_gc_flush_others(void)
{
	if (il2x_gc_barrier_here) return;
#if !defined(IL2X_GC_NEG_NO_FLUSH)
	if (syscall(IL2X_GC_SYS_MEMBARRIER, IL2X_GC_MEMBARRIER_PRIVATE_EXPEDITED, 0, 0) != 0)
	{
		/* the system took the registration and now refuses the call: no thread has a barrier, so nothing can be collected */
		fprintf(stderr, "PortableGC: membarrier failed (%d)\n", errno);
		fflush(stderr);
		abort();
	}
#endif
}
#else
static void il2x_gc_flush_init(void) { }
static void il2x_gc_flush_others(void) { }
#endif

#if defined(IL2X_GC_STRESS_LEAVE_RACE_HOOK)
/* Collector: brief busy-wait after world-stopped, before mark. */
static void il2x_gc_stress_leave_race_pause(void)
{
	volatile unsigned spins = 20000u;
	while (spins != 0u)
		spins -= 1u;
}

/* Leave-side: pause only when a collection is already in flight (widens TOCTOU; skips idle leaves). */
static void il2x_gc_stress_leave_race_pause_if_collecting(void)
{
	if (!il2x_gc_collecting)
	{
		il2x_gc_yield();
		if (!il2x_gc_collecting) return;
	}
#if defined(IL2X_GC_STRESS_LEAVE_RACE_OLD)
	/* OLD proof needs a wide window; Sleep is OK because the run aborts on first hit. */
#if defined(_WIN32)
	Sleep((unsigned long)IL2X_GC_STRESS_LEAVE_RACE_MS);
#else
	usleep((unsigned int)IL2X_GC_STRESS_LEAVE_RACE_MS * 1000u);
#endif
#else
	{
		volatile unsigned spins = 200000u;
		while (spins != 0u)
			spins -= 1u;
	}
#endif
}
#endif

static void il2x_gc_cooperate(void); /* defined below; heap lock polls through it */
#if defined(IL2X_THREADS)
static void il2x_gc_set_running(il2x_gc_thread* self);
static void il2x_gc_set_blocking(il2x_gc_thread* self);
#endif

/*
 * Heap lock is raw (not il2x_mutex): parking in blocking_leave while holding it deadlocks STW — the
 * collector needs this lock to mark/sweep. Protocol for mutators (il2x_gc_heap_lock):
 *   1. cooperate until !stop_requested
 *   2. try-lock; on contention set BLOCKING, yield, retry (never OS-wait as RUNNING)
 *   3. hold only for list/page updates — no safepoint inside
 * The collector takes the lock with a plain raw lock only after every mutator is SAFEPOINT/BLOCKING.
 */
static il2x_raw_mutex il2x_gc_heap_mutex = IL2X_RAW_MUTEX_INIT;

/*
 * A thread that has the heap lock and has read that no stop is asked for says that it runs again and
 * goes on. Between that read and the store of its state, the thread that collects can ask for the stop
 * and still read this thread as stopped; it then waits for the heap lock, and when it has it, it marks
 * while this thread runs code of the program. il2x_gc_collecting closes that: it is set and cleared
 * under the heap lock only, and before the stop is asked for, so a thread that holds the lock and reads
 * it as 0 knows that no collection has begun, and the one that begins later reads its state as running
 * (the lock is released and taken in between).
 *
 * The same on every target and with every way the roots are found: with the conservative scan the
 * thread that runs on is marked from what it left when it stopped, so an object it creates with the
 * lock in its hand, or a reference it moves afterwards, is not seen. With emulated threads (asm.js)
 * no thread runs while another collects, and the test is never true. IL2X_GC_NEG_HEAP_LOCK_RACE is the
 * negative control: a stress build ends the program when a thread goes on with a collection begun
 * ("heap-lock-race", below).
 */
#if !defined(IL2X_GC_NEG_HEAP_LOCK_RACE)
#define IL2X_GC_HEAP_LOCK_HAS_TO_WAIT (il2x_gc_stop_requested || il2x_gc_collecting != 0)
#else
#define IL2X_GC_HEAP_LOCK_HAS_TO_WAIT il2x_gc_stop_requested
#endif

/*
 * wanted_to_collect: the caller takes the lock to begin a collection. When another thread has begun one,
 * it does not wait for the lock and collect once more: it gives up, without the lock, and the answer is 0.
 */
IL2X_GC_STOP_FRAME
static int il2x_gc_heap_lock_for(int wanted_to_collect)
{
#if defined(IL2X_GC_HAS_STACK_SCAN)
	volatile char frame = 0;
#endif
	/*
	 * Collector already stopped the world and is SAFEPOINT: take the lock without flipping state.
	 * Mutators: OS-wait while BLOCKING (so STW sees them stopped). If stop_requested after acquire,
	 * drop the lock and park — never hold the heap lock across a collection.
	 */
	/* STW owner only: mutators parked as SAFEPOINT must not take the collector lock path. */
	if (il2x_gc_self != 0 && il2x_gc_self == il2x_gc_stw_owner)
	{
		il2x_raw_mutex_lock(&il2x_gc_heap_mutex);
		return 1;
	}
	for (;;)
	{
		il2x_gc_cooperate();
		if (il2x_gc_self != 0)
		{
			/* the capture first: see il2x_gc_cooperate */
#if defined(IL2X_GC_HAS_STACK_SCAN)
			if (il2x_gc_self->state == IL2X_GC_STATE_RUNNING) il2x_gc_park_capture(il2x_gc_self, &frame);
#endif
			il2x_gc_set_blocking(il2x_gc_self);
		}
		il2x_raw_mutex_lock(&il2x_gc_heap_mutex);
		if (IL2X_GC_HEAP_LOCK_HAS_TO_WAIT)
		{
			il2x_raw_mutex_unlock(&il2x_gc_heap_mutex);
			/*
			 * Stay stopped (SAFEPOINT) until !stop; continue → cooperate re-checks. What the thread
			 * left when it stopped above still holds: it has not left this function since.
			 */
			if (il2x_gc_self != 0) il2x_gc_self->state = IL2X_GC_STATE_SAFEPOINT;
			if (wanted_to_collect)
			{
				/* stops for that collection if it has asked already, and runs again */
				il2x_gc_cooperate();
				return 0;
			}
			il2x_gc_yield(); /* the collection has begun and may not have asked the threads to stop yet */
			while (il2x_gc_stop_requested) il2x_gc_yield();
			continue;
		}
#if defined(IL2X_GC_STRESS)
		/*
		 * A collection that has begun takes this thread for stopped, or will in a moment, and marks as
		 * soon as it has the lock. Only IL2X_GC_NEG_HEAP_LOCK_RACE gets here.
		 */
		if (il2x_gc_collecting != 0)
		{
			fprintf(stderr, "PortableGC stress: heap-lock-race: a thread has the heap lock and runs on while a collection has begun\n");
			fflush(stderr);
			abort();
		}
#endif
		/* Hold the heap lock across the BLOCKING→RUNNING flip so mark (which takes this lock)
		 * cannot run while we resume. */
		if (il2x_gc_self != 0) il2x_gc_self->state = IL2X_GC_STATE_RUNNING;
		return 1;
	}
}

static void il2x_gc_heap_lock(void)
{
	(void)il2x_gc_heap_lock_for(0);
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

/*
 * RUNNING flip outside the heap lock: store then full barrier before any load of stop_requested, at this
 * thread or, where the collector flushes, at the collector (see "Who pays for that barrier").
 */
static void il2x_gc_set_running(il2x_gc_thread* self)
{
	self->state = IL2X_GC_STATE_RUNNING;
	IL2X_GC_RUNS_BARRIER();
}

/*
 * Enter stopped: prior shadow/frame publishes must be visible before BLOCKING is observed.
 * Barrier before the state store (release of prior writes).
 */
static void il2x_gc_set_blocking(il2x_gc_thread* self)
{
	IL2X_GC_STOPS_BARRIER();
	self->state = IL2X_GC_STATE_BLOCKING;
}

/*
 * ran: the thread has run code of the program since it last counted as stopped. One that has not (it
 * comes out of a blocking region, out of native code into a callback) keeps what it left then.
 */
IL2X_GC_STOP_FRAME
static void il2x_gc_cooperate_after(int ran)
{
	il2x_gc_thread* self = il2x_gc_self;
#if defined(IL2X_GC_HAS_STACK_SCAN)
	volatile char frame = 0;
#endif
	(void)ran;
	if (self == 0) return;
	if (self->state == IL2X_GC_STATE_BLOCKING) return;
	/*
	 * Skip park only for the thread that owns this STW (pointer identity), never for
	 * (collecting && SAFEPOINT): every parked mutator has that pair, including a brand-new
	 * attach that must wait out the mark. Callers that can reach here already SAFEPOINT
	 * during a collection:
	 *   - thread_attach: YES — sets SAFEPOINT then cooperate (the HttpServer null-slots hit).
	 *   - blocking_leave: NO — waits !stop in its own loop, set_running, then cooperate as RUNNING
	 *     (leave did not ride the old collecting&&SAFEPOINT hole).
	 *   - mutex_block_leave: via blocking_leave only — same as leave.
	 *   - cooperate re-check loop: after set_running (or the !stop RUNNING publish below).
	 *   - heap_lock after drop-and-park: continues into cooperate still SAFEPOINT — needs the
	 *     !stop→RUNNING publish below; must not take the STW-owner skip.
	 *   - alloc_common / safepoint_slow / frame_pop / detach / nested collect_world: normally
	 *     RUNNING; if somehow SAFEPOINT mid-STW, must park (identity skip only for owner).
	 *   - finalizer / timer / thread-pool: no separate GC entry; new OS threads use attach.
	 */
#if defined(IL2X_GC_STRESS_ATTACH_RACE_OLD)
	/* Broken proof: any SAFEPOINT mutator during collect returns without parking. */
	if (il2x_gc_collecting && self->state == IL2X_GC_STATE_SAFEPOINT) return;
#else
	if (self == il2x_gc_stw_owner) return;
#endif

#if defined(IL2X_GC_STRESS_LEAVE_RACE_OLD)
	/*
	 * Intentionally broken cooperate (proof only): after !stop, sleep while still SAFEPOINT
	 * then flip to RUNNING and return with no re-check and no barrier — same TOCTOU class.
	 */
	if (!il2x_gc_stop_requested) return;
#if defined(IL2X_GC_HAS_STACK_SCAN)
	if (ran && self->state == IL2X_GC_STATE_RUNNING) il2x_gc_park_capture(self, &frame);
#endif
	self->state = IL2X_GC_STATE_SAFEPOINT;
	while (il2x_gc_stop_requested)
		il2x_gc_yield();
	il2x_gc_stress_leave_race_pause_if_collecting();
	self->state = IL2X_GC_STATE_RUNNING; /* no barrier, no re-check — proof only */
#else
	/*
	 * Loop: SAFEPOINT→RUNNING after !stop has the same TOCTOU as the old blocking_leave.
	 * A new collection can set stop_requested, observe SAFEPOINT, and mark while we flip to
	 * RUNNING and return into mutator code. Store RUNNING, full barrier, then re-check stop;
	 * only return when still clear. No frame push/pop runs inside this function.
	 *
	 * Entering as SAFEPOINT with !stop (e.g. attach after stop cleared) must still flip to
	 * RUNNING — a bare return would let Thread_Run frame_push while stopped.
	 */
	for (;;)
	{
		if (!il2x_gc_stop_requested)
		{
			if (self->state != IL2X_GC_STATE_RUNNING)
			{
				il2x_gc_set_running(self);
				ran = 0;
			}
			if (!il2x_gc_stop_requested) return;
			continue;
		}
		/*
		 * The stack end and the registers are captured before the thread says it has stopped: the
		 * collector that waits for this thread reads them the moment it sees the state, and what the
		 * last stop left there belongs to other frames and other register contents. A thread that
		 * has not run since its last stop keeps what it left (a new thread, one that waited for the
		 * heap, one that was told to run just before the collector asked again): the collector may
		 * have taken it for stopped all along and be reading.
		 */
#if defined(IL2X_GC_HAS_STACK_SCAN)
		if (ran && self->state == IL2X_GC_STATE_RUNNING) il2x_gc_park_capture(self, &frame);
#endif
		ran = 0;
		/*
		 * As il2x_gc_set_blocking: whoever reads that this thread has stopped also reads all it wrote
		 * before, the objects it made in its own blocks and the bits of their cells among it.
		 */
		IL2X_GC_FULL_BARRIER();
		self->state = IL2X_GC_STATE_SAFEPOINT;
		while (il2x_gc_stop_requested)
			il2x_gc_yield();
#if defined(IL2X_GC_STRESS_LEAVE_RACE)
		il2x_gc_stress_leave_race_pause_if_collecting(); /* still SAFEPOINT */
#endif
		il2x_gc_set_running(self);
	}
#endif
}

static void il2x_gc_cooperate(void)
{
	il2x_gc_cooperate_after(1);
}
#else
#define IL2X_GC_HEAP_LOCK() ((void)0)
#define IL2X_GC_HEAP_UNLOCK() ((void)0)
static void il2x_gc_cooperate(void) { }
#endif

static void* il2x_gc_payload(il2x_gc_object* object)
{
	return (void*)((il2x_u8*)object + IL2X_GC_OBJECT_SIZE);
}

#if defined(IL2X_GC_STRESS)
static il2x_gc_object* il2x_gc_find_object(void* pointer);

static const char* il2x_gc_kind_name(il2x_u32 kind)
{
	if (kind == IL2X_GC_KIND_MANAGED) return "managed";
	if (kind == IL2X_GC_KIND_ATOMIC) return "atomic";
	if (kind == IL2X_GC_KIND_REFS) return "refs";
	if (kind == IL2X_GC_KIND_RAW) return "raw";
	return "unknown";
}

static void il2x_gc_diag_capture_frames(void** frames, unsigned* count, unsigned max_frames, unsigned skip)
{
	unsigned captured = 0;
	unsigned i;
	for (i = 0; i != max_frames; ++i) frames[i] = 0;
#if defined(_WIN32)
	{
		unsigned long hash = 0;
		captured = (unsigned)RtlCaptureStackBackTrace((unsigned long)skip, (unsigned long)max_frames, frames, &hash);
		(void)hash;
	}
#elif defined(__linux__) || defined(__APPLE__)
	{
		int n;
		void* tmp[IL2X_GC_DIAG_FRAMES + 8];
		unsigned take = max_frames + skip;
		if (take > (unsigned)(sizeof(tmp) / sizeof(tmp[0]))) take = (unsigned)(sizeof(tmp) / sizeof(tmp[0]));
		n = backtrace(tmp, (int)take);
		if (n < 0) n = 0;
		for (i = skip; i < (unsigned)n && captured < max_frames; ++i)
			frames[captured++] = tmp[i];
	}
#else
	(void)skip;
#endif
#if defined(__pnacl__) || defined(__EMSCRIPTEN__)
	/* Hosted: PNaCl ABI rejects llvm.returnaddress; asm.js fastcomp leaves it undefined at link.
	 * Upstream WASM can resolve it, but stress reports do not need the caller frame on any hosted target. */
#elif defined(IL2X_GNU_EXTENSIONS)
	if (captured == 0 && max_frames != 0)
	{
		frames[0] = __builtin_return_address(0);
		captured = frames[0] != 0 ? 1u : 0u;
	}
#elif defined(IL2X_COMPILER_MSVC)
	if (captured == 0 && max_frames != 0)
	{
		frames[0] = _ReturnAddress();
		captured = frames[0] != 0 ? 1u : 0u;
	}
#endif
	*count = captured;
}

#if defined(_WIN32) && defined(IL2X_GC_STRESS)
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) int __stdcall GetModuleHandleExA(unsigned long flags, const char* name, void** module);
__declspec(dllimport) unsigned long __stdcall GetModuleFileNameA(void* module, char* fileName, unsigned long size);
#endif
#ifndef IL2X_GC_GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS
#define IL2X_GC_GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS 0x00000004u
#endif
#endif

static void il2x_gc_diag_print_pc(unsigned index, void* pc)
{
#if defined(__linux__) || defined(__APPLE__)
	{
		char** symbols = backtrace_symbols(&pc, 1);
		if (symbols != 0 && symbols[0] != 0)
		{
			fprintf(stderr, "    #%u %s\n", index, symbols[0]);
			free(symbols);
			return;
		}
	}
#endif
#if defined(_WIN32)
	if (pc != 0)
	{
		il2x_gc_memory_basic_information info;
		void* module = 0;
		/* VirtualQuery is more reliable than GetModuleHandleEx for return addresses. */
		if (VirtualQuery(pc, (void*)&info, sizeof(info)) != 0)
			module = info.AllocationBase;
		if (module == 0)
			(void)GetModuleHandleExA(IL2X_GC_GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS, (const char*)pc, &module);
		if (module != 0)
		{
			char path[260];
			unsigned long len = GetModuleFileNameA(module, path, (unsigned long)sizeof(path));
			const char* name = path;
			unsigned long i;
			if (len == 0 || len >= sizeof(path)) path[0] = 0;
			for (i = 0; path[i] != 0; ++i)
				if (path[i] == '\\' || path[i] == '/') name = &path[i + 1];
			fprintf(stderr, "    #%u %s+0x%lx (%p)\n",
				index,
				name[0] != 0 ? name : "?",
				(unsigned long)((il2x_u8*)pc - (il2x_u8*)module),
				pc);
			return;
		}
	}
#endif
	fprintf(stderr, "    #%u %p\n", index, pc);
}

static void il2x_gc_diag_print_frames(const void* const* frames, unsigned count)
{
	unsigned i;
	for (i = 0; i != count; ++i)
		il2x_gc_diag_print_pc(i, (void*)frames[i]);
}
#endif /* IL2X_GC_STRESS — stack_bounds/park_capture also needed for conservative (no stress) */

#if defined(IL2X_GC_HAS_STACK_SCAN)
static void il2x_gc_stack_bounds_failed(const char* method)
{
	fprintf(stderr, "PortableGC: %s failed; cannot find this thread's stack end for the root scan\n", method);
	fflush(stderr);
	abort();
}

/*
 * Bounds of the calling thread's stack. The conservative scan reads [parked_sp, stack_hi), so stack_hi is
 * the bound that matters and every platform gets it from its own API; stack_lo is 0 where the platform
 * cannot say (NaCl, Emscripten). There is no guessed window: an unknown platform does not compile.
 */
static void il2x_gc_stack_bounds(void** lo, void** hi)
{
	/*
	 * Take SP via integer cast so -Wall/-pedantic do not treat &probe ± N as
	 * out-of-bounds array arithmetic on a one-byte object (becomes -Werror under some EXTRA_CFLAGS).
	 */
	volatile char probe;
	size_t sp_addr = (size_t)(void*)&probe;
	void* sp = (void*)sp_addr;
	*lo = 0;
	*hi = 0;
#if defined(_WIN32)
	{
		il2x_gc_memory_basic_information info;
		void* base;
		void* end;
		if (VirtualQuery(sp, (void*)&info, sizeof(info)) == 0) il2x_gc_stack_bounds_failed("VirtualQuery");
		base = info.AllocationBase;
		end = (il2x_u8*)info.BaseAddress + info.RegionSize;
		/* Walk upward through committed/reserved stack pages to the reservation top. */
		for (;;)
		{
			il2x_gc_memory_basic_information next;
			if (VirtualQuery(end, (void*)&next, sizeof(next)) == 0) break;
			if (next.AllocationBase != base) break;
			end = (il2x_u8*)next.BaseAddress + next.RegionSize;
		}
		*lo = base;
		*hi = end;
	}
#elif defined(__APPLE__)
	{
		pthread_t self = pthread_self();
		void* addr = pthread_get_stackaddr_np(self);
		size_t size = pthread_get_stacksize_np(self);
		if (addr == 0) il2x_gc_stack_bounds_failed("pthread_get_stackaddr_np");
		/* Darwin: stackaddr is the top (high address). */
		*hi = addr;
		*lo = (il2x_u8*)addr - size;
	}
#elif defined(__EMSCRIPTEN__)
	{
		/* Before __linux__: Emscripten defines __linux__ but has no pthread_getattr_np without -pthread. */
		/* Linear-memory C stack; shadow-stack builds only reach this for the stress report. */
		void* base = (void*)emscripten_stack_get_base();
		if (base == 0) il2x_gc_stack_bounds_failed("emscripten_stack_get_base");
		*hi = base;
		*lo = (void*)emscripten_stack_get_end();
	}
#elif defined(__native_client__)
	{
		/* NaCl cannot report the initial thread's stack size, only its end (highest address). */
		void* end = 0;
		if (pthread_get_stack_end_np(pthread_self(), &end) != 0 || end == 0)
			il2x_gc_stack_bounds_failed("pthread_get_stack_end_np");
		*hi = end;
	}
#elif defined(__linux__)
	{
		pthread_attr_t attr;
		void* addr = 0;
		size_t size = 0;
		if (pthread_getattr_np(pthread_self(), &attr) != 0) il2x_gc_stack_bounds_failed("pthread_getattr_np");
		if (pthread_attr_getstack(&attr, &addr, &size) != 0 || addr == 0 || size == 0)
		{
			pthread_attr_destroy(&attr);
			il2x_gc_stack_bounds_failed("pthread_attr_getstack");
		}
		pthread_attr_destroy(&attr);
		*lo = addr;
		*hi = (il2x_u8*)addr + size;
	}
#else
#error "PortableGC: no stack-bound method for this platform. Add one to il2x_gc_stack_bounds (Windows: VirtualQuery, macOS: pthread_get_stackaddr_np, Linux: pthread_getattr_np, NaCl: pthread_get_stack_end_np, Emscripten: emscripten_stack_get_base)."
#endif
#if defined(IL2X_GC_NEG_STACK_HI)
	/* Negative control: an end below every caller frame. The entry-frame selfcheck must abort. */
	*hi = sp;
#endif
#if defined(IL2X_GC_STACK_HI_TRACE)
	fprintf(stderr, "PortableGC stack: bounds sp=%p lo=%p hi=%p\n", sp, *lo, *hi);
	fflush(stderr);
#endif
	(void)sp;
}

/*
 * Boehm-style SP: setjmp first, then record SP in a deeper non-inlined callee reached through a
 * volatile function pointer so prologue save slots above the probe are still in the scan window.
 */
IL2X_GC_PARK_NOINLINE
static void il2x_gc_park_capture_sp(il2x_gc_thread* self)
{
	volatile char probe;
	if (self == 0) return;
	self->parked_sp = (void*)&probe;
}

#if defined(IL2X_THREADS)
/* Room for count entries of il2x_gc_park_outer_push. */
static void il2x_gc_park_outer_reserve(il2x_gc_thread* self, unsigned count)
{
	unsigned capacity;
	il2x_gc_parked* grown;
	if (count <= self->outer_capacity) return;
	capacity = self->outer_capacity == 0 ? 2u : self->outer_capacity * 2u;
	while (capacity < count) capacity *= 2u;
	IL2X_GC_C_HEAP_CALL("il2x_gc_park_outer_reserve");
	grown = (il2x_gc_parked*)realloc(self->outer, (size_t)capacity * sizeof(il2x_gc_parked));
	if (grown == 0)
	{
		fprintf(stderr, "PortableGC: out of memory for a call from native code\n");
		fflush(stderr);
		abort();
	}
	self->outer = grown;
	self->outer_capacity = capacity;
}

/* Puts aside what the thread left, for the code that waits for a call from native code to return. */
static void il2x_gc_park_outer_push(il2x_gc_thread* self)
{
	il2x_gc_parked* entry;
	il2x_gc_park_outer_reserve(self, self->outer_count + 1u);
	entry = &self->outer[self->outer_count];
	entry->sp = self->parked_sp;
	memcpy((void*)&entry->jmp, (void*)&self->parked_jmp, sizeof(entry->jmp));
	entry->kept_count = self->parked_kept_count;
	memcpy((void*)entry->kept, (void*)self->parked_kept, (size_t)entry->kept_count * sizeof(void*));
#if defined(IL2X_GC_NATIVE_CAPTURE)
	entry->native = self->parked_native;
	memcpy((void*)entry->registers, (void*)self->parked_registers, sizeof(entry->registers));
#endif
	self->outer_count += 1u;
}

static void il2x_gc_park_outer_pop(il2x_gc_thread* self)
{
	il2x_gc_parked* entry = &self->outer[self->outer_count - 1u];
	self->parked_sp = entry->sp;
	memcpy((void*)&self->parked_jmp, (void*)&entry->jmp, sizeof(entry->jmp));
	self->parked_kept_count = entry->kept_count;
	memcpy((void*)self->parked_kept, (void*)entry->kept, (size_t)entry->kept_count * sizeof(void*));
#if defined(IL2X_GC_NATIVE_CAPTURE)
	self->parked_native = entry->native;
	memcpy((void*)self->parked_registers, (void*)entry->registers, sizeof(entry->registers));
#endif
	self->outer_count -= 1u;
}
#endif

/*
 * What il2x_gc_park_capture asks of the C library and of the system, ahead of it: for the thread that
 * collects, whose capture lies where the other threads are stopped (see il2x_gc_collect_world).
 */
static void il2x_gc_park_prepare(il2x_gc_thread* self)
{
	if (self->stack_hi == 0)
		il2x_gc_stack_bounds(&self->stack_lo, &self->stack_hi);
#if defined(IL2X_THREADS)
	il2x_gc_park_outer_reserve(self, self->outer_wanted);
#endif
}

/*
 * frame is the address of a local of the function that stops the thread: the one that waits until the
 * collection is over, or the one that returns to code which goes on while the thread counts as stopped.
 *
 * Only for a thread that nobody takes for stopped: one that has run code of the program since its last
 * stop, the collector itself, or the only thread there is.
 */
static void il2x_gc_park_capture(il2x_gc_thread* self, const volatile void* frame)
{
	typedef void (*il2x_gc_park_sp_fn)(il2x_gc_thread*);
	static volatile il2x_gc_park_sp_fn park_sp = il2x_gc_park_capture_sp;
	/* Marker in the jmp_buf-owning frame; deeper SP must be strictly below this (downward stacks). */
	volatile char jmp_frame_local;
	if (self == 0) return;
	if (self->stack_hi == 0)
		il2x_gc_stack_bounds(&self->stack_lo, &self->stack_hi);
#if defined(IL2X_THREADS)
	while (self->outer_count < self->outer_wanted) il2x_gc_park_outer_push(self);
#endif
#if defined(IL2X_GC_NATIVE_CAPTURE)
	self->parked_native = 0;
#endif
#if defined(IL2X_GC_SAVES_REGISTERS_IN_FRAME)
	/*
	 * setjmp does not store every register as it is everywhere. The C library of Linux (glibc) stores the
	 * registers a forged jmp_buf could do harm with changed by a secret of the process: on x86-64 rbp, rsp
	 * and the return address. GCC uses rbp like any other register, so a method of the program can hold a
	 * reference in rbp and nowhere else when it calls native code, and the collector then reads a number in
	 * the jmp_buf that is no address (NativeCallRoots, GCC on Linux x64: objects a thread inside native code
	 * held were freed). This has the compiler save every register a callee has to keep in the frame of this
	 * function, which lies in the words that are kept below.
	 */
	__builtin_unwind_init();
#endif
	/* Register spills into jmp_buf — never longjmp'd; scanned as conservative roots. */
	(void)setjmp(self->parked_jmp);
#if defined(IL2X_GC_SHALLOW_PARK_SP)
	/*
	 * Negative control: record SP in this same frame (not deeper). The deeper-than-jmp_buf
	 * assert below must fail — proves hazard 1 is not held up by luck.
	 */
	self->parked_sp = (void*)&jmp_frame_local;
#else
	(*park_sp)(self);
#endif
#if defined(IL2X_GC_CONSERVATIVE) && defined(IL2X_GC_STRESS)
	/*
	 * Hazard 1 direct check (stress only): scan start must be strictly deeper than the jmp_buf frame.
	 * Aborting form is stress-gated — frame layout / stack growth differ by compiler and OS; a production
	 * conservative build must not abort a correct app on a layout quirk. SHALLOW_PARK_SP fails this on purpose.
	 */
	if (!((size_t)self->parked_sp < (size_t)(void*)&jmp_frame_local))
	{
		fprintf(stderr,
			"PortableGC selfcheck: parked_sp %p not deeper than jmp_buf frame local %p%s\n",
			self->parked_sp, (void*)&jmp_frame_local,
#if defined(IL2X_GC_SHALLOW_PARK_SP)
			" (IL2X_GC_SHALLOW_PARK_SP)"
#else
			""
#endif
		);
		fflush(stderr);
		abort();
	}
#endif
	(void)jmp_frame_local;
	{
		il2x_u8* p = (il2x_u8*)(((size_t)self->parked_sp + (sizeof(void*) - 1)) & ~(sizeof(void*) - 1));
		il2x_u8* end = (il2x_u8*)(size_t)frame + IL2X_GC_PARK_ABOVE;
		unsigned count = 0;
		if (self->stack_hi != 0 && (end > (il2x_u8*)self->stack_hi || end < (il2x_u8*)(size_t)frame)) end = (il2x_u8*)self->stack_hi;
		for (; p + sizeof(void*) <= end; p += sizeof(void*))
		{
			if (count == IL2X_GC_PARK_KEPT_WORDS)
			{
				fprintf(stderr, "PortableGC: more than %u words lie between a stop and the function that asked for it\n", (unsigned)IL2X_GC_PARK_KEPT_WORDS);
				fflush(stderr);
				abort();
			}
			self->parked_kept[count++] = *(void**)p;
		}
		self->parked_kept_count = count;
	}
#if defined(IL2X_GC_STRESS)
	il2x_gc_diag_capture_frames(self->parked_frames, &self->parked_frame_count, IL2X_GC_DIAG_FRAMES, 1u);
#endif
}

#endif /* IL2X_GC_HAS_STACK_SCAN */

#if defined(IL2X_GC_STRESS)
static const char* il2x_gc_diag_object_type_name(il2x_gc_object* object)
{
	il2x_u32 kind;
	if (object == 0) return "?";
	if (IL2X_GC_LONG(object)->type_name != 0) return IL2X_GC_LONG(object)->type_name;
	kind = object->flags & IL2X_GC_KIND_MASK;
	if (kind == IL2X_GC_KIND_MANAGED)
	{
		il2x_object* managed = (il2x_object*)il2x_gc_payload(object);
		if (managed != 0 && managed->type != 0 && managed->type->name != 0)
			return managed->type->name;
	}
	return il2x_gc_kind_name(kind);
}

static void il2x_gc_diag_snapshot_type(il2x_gc_object* object)
{
	IL2X_GC_LONG(object)->type_name = il2x_gc_diag_object_type_name(object);
}

static const char* il2x_gc_diag_state_name(il2x_u32 state)
{
	if (state == IL2X_GC_STATE_RUNNING) return "RUNNING";
	if (state == IL2X_GC_STATE_SAFEPOINT) return "SAFEPOINT";
	if (state == IL2X_GC_STATE_BLOCKING) return "BLOCKING";
	return "?";
}

#if defined(IL2X_GC_STRESS)
/*
 * Deterministic detector: shadow/retain mutations are legal only while RUNNING.
 * A thread counted as SAFEPOINT/BLOCKING that still pushes/pops/publishes is the
 * null-slots / stale-frame class of STW bug (mutator-during-mark), independent of timing.
 */
static void il2x_gc_diag_require_running(const char* site)
{
	il2x_gc_thread* self = il2x_gc_self;
	il2x_u32 state;
	void* frames[IL2X_GC_DIAG_FRAMES];
	unsigned frame_count = 0;
	if (self == 0) return;
	state = self->state;
	if (state == IL2X_GC_STATE_RUNNING) return;
	fprintf(stderr,
		"PortableGC mutator-while-stopped: site=%s tid=%lu state=%s (%u) blocking_depth=%u "
		"shadow=%p stop=%d collecting=%d\n",
		site != 0 ? site : "?",
		self->native_id,
		il2x_gc_diag_state_name(state),
		(unsigned)state,
		self->blocking_depth,
		(void*)self->shadow,
		il2x_gc_stop_requested ? 1 : 0,
		il2x_gc_collecting ? 1 : 0);
	il2x_gc_diag_capture_frames(frames, &frame_count, IL2X_GC_DIAG_FRAMES, 1u);
	if (frame_count != 0)
	{
		fprintf(stderr, "  abort frames:\n");
		il2x_gc_diag_print_frames((const void* const*)frames, frame_count);
	}
	fflush(stderr);
	abort();
}
#endif

/*
 * Extra missing-root context (IL2X_GC_STRESS only): return-looking words near the stack slot so the
 * holding function can be named once the binary is built with -g / COFF symbols.
 */
static void il2x_gc_diag_print_slot_neighbors(void* slot_addr)
{
	il2x_u8* base;
	il2x_u8* p;
	il2x_u8* end;
	unsigned printed = 0;
	if (slot_addr == 0) return;
	base = (il2x_u8*)(((size_t)slot_addr) & ~(sizeof(void*) - 1));
	/* ±4 pointer words around the hint slot (inclusive of the slot itself). */
	p = base > (il2x_u8*)(sizeof(void*) * 4) ? base - sizeof(void*) * 4 : (il2x_u8*)0;
	end = base + sizeof(void*) * 5;
	fprintf(stderr, "  slot neighborhood (return-looking words near %p):\n", slot_addr);
	for (; p + sizeof(void*) <= end && printed < 12u; p += sizeof(void*))
	{
		void* word = 0;
#if defined(_WIN32)
		{
			il2x_gc_memory_basic_information info;
			if (VirtualQuery(p, (void*)&info, sizeof(info)) == 0) continue;
			if (info.State != 0x1000u) continue; /* MEM_COMMIT */
			if ((info.Protect & 0xEEu) == 0) continue; /* no PAGE_*READ* */
			word = *(void**)p;
			if (word == 0) continue;
			if (VirtualQuery(word, (void*)&info, sizeof(info)) == 0) continue;
			/* MEM_COMMIT|PAGE_EXECUTE* — likely a return address / code pointer. */
			if (info.State != 0x1000u) continue;
			if ((info.Protect & 0xF0u) == 0) continue; /* PAGE_EXECUTE* nibble */
		}
#else
		word = *(void**)p;
		if (word == 0) continue;
#endif
		fprintf(stderr, "    @%p word=%p%s\n",
			(void*)p,
			word,
			p == base ? " (hint slot)" : "");
		il2x_gc_diag_print_pc(printed, word);
		printed += 1u;
	}
	if (printed == 0)
		fprintf(stderr, "    (none)\n");
}

static void il2x_gc_diag_report_object(const char* tag, il2x_gc_object* object, void* slot_addr, il2x_gc_thread* thread)
{
	il2x_u32 kind = object->flags & IL2X_GC_KIND_MASK;
	fprintf(stderr,
		"PortableGC %s: payload=%p size=%lu kind=%s type=%s serial=%lu alloc_site=%p slot=%p\n",
		tag,
		il2x_gc_payload(object),
		(unsigned long)il2x_gc_size(object),
		il2x_gc_kind_name(kind),
		il2x_gc_diag_object_type_name(object),
		IL2X_GC_LONG(object)->alloc_serial,
		IL2X_GC_LONG(object)->alloc_site,
		slot_addr);
	if (IL2X_GC_LONG(object)->alloc_site != 0)
	{
		fprintf(stderr, "  allocating function (alloc_site):\n");
		il2x_gc_diag_print_pc(0, IL2X_GC_LONG(object)->alloc_site);
	}
	if (IL2X_GC_LONG(object)->alloc_frame_count != 0)
	{
		fprintf(stderr, "  alloc frames:\n");
		il2x_gc_diag_print_frames((const void* const*)IL2X_GC_LONG(object)->alloc_frames, IL2X_GC_LONG(object)->alloc_frame_count);
	}
	if (thread != 0)
	{
		fprintf(stderr,
			"  holding thread: state=%s (%u) slot=%p parked_sp=%p stack=%p..%p shadow=%p\n",
			il2x_gc_diag_state_name(thread->state),
			(unsigned)thread->state,
			slot_addr,
			thread->parked_sp,
			thread->stack_lo,
			thread->stack_hi,
			(void*)thread->shadow);
		fprintf(stderr, "  thread stop frames:\n");
		il2x_gc_diag_print_frames((const void* const*)thread->parked_frames, thread->parked_frame_count);
	}
	il2x_gc_diag_print_slot_neighbors(slot_addr);
	fflush(stderr);
}

static int il2x_gc_is_marked(il2x_gc_object* object);
static void il2x_gc_diag_mark(il2x_gc_object* object);
static void il2x_gc_cells_diag_unmark(void);

static void il2x_gc_diag_scan_words(void* start, void* end, il2x_gc_thread* thread, unsigned* reported)
{
	il2x_u8* p;
	il2x_u8* stop;
	if (start == 0 || end == 0) return;
	if ((il2x_u8*)start > (il2x_u8*)end)
	{
		void* tmp = start;
		start = end;
		end = tmp;
	}
	p = (il2x_u8*)(((size_t)start + (sizeof(void*) - 1)) & ~(sizeof(void*) - 1));
	stop = (il2x_u8*)end;
	for (; p + sizeof(void*) <= stop; p += sizeof(void*))
	{
		void* value = *(void**)p;
		il2x_gc_object* object;
		if (value == 0) continue;
		object = il2x_gc_find_object(value);
		if (object == 0) continue;
		if (il2x_gc_is_marked(object)) continue;
		/*
		 * Hint only: stale dead pointers on the stack are expected under stress and are not
		 * proof of a missing root. Authoritative signal is poison (AV / 0xD1) on a quarantined block.
		 */
		if (IL2X_GC_LONG(object)->hint_stack_slot == 0) IL2X_GC_LONG(object)->hint_stack_slot = p;
		if (*reported < 64u)
		{
			il2x_gc_diag_report_object("missing-root-hint", object, p, thread);
			*reported += 1u;
		}
		il2x_gc_missing_root_reports += 1u;
		/* Mark locally so we do not spam the same object from every slot; clear after the report pass. */
		il2x_gc_diag_mark(object);
		object->flags |= 0x100u; /* temporary DIAG_SEEN bit — cleared below */
	}
}

IL2X_GC_STOP_FRAME
static void il2x_gc_diag_conservative_report(void)
{
	il2x_gc_thread* thread;
	il2x_gc_object* object;
	unsigned reported = 0;
	volatile char frame = 0;

	for (thread = il2x_gc_threads; thread != 0; thread = thread->next)
	{
		void* sp = thread->parked_sp;
		void* hi = thread->stack_hi;
		void* lo;
		if (thread == il2x_gc_self && sp == 0)
			il2x_gc_diag_park_capture(thread, &frame);
		sp = thread->parked_sp;
		hi = thread->stack_hi;
		if (sp == 0 && thread->diag_above == 0)
		{
			il2x_gc_diag_scan_words((void*)&thread->parked_jmp,
				(il2x_u8*)&thread->parked_jmp + sizeof(thread->parked_jmp),
				thread, &reported);
			continue;
		}
		/*
		 * Stacks grow down. Scan from SP upward. On the collecting thread, raise the floor to
		 * diag_above so stale locals inside alloc_common/collect_world are not reported.
		 */
		lo = sp;
		if (thread->diag_above != 0
			&& (lo == 0 || (il2x_u8*)thread->diag_above > (il2x_u8*)lo))
			lo = thread->diag_above;
		if (lo != 0 && hi != 0 && (il2x_u8*)lo < (il2x_u8*)hi)
		{
			/* Compare sizes, not lo + 128K: near the top of a 32-bit space (NaCl) the sum wraps. */
			void* hot = (size_t)((il2x_u8*)hi - (il2x_u8*)lo) > (size_t)128 * 1024 ? (void*)((il2x_u8*)lo + 128 * 1024) : hi;
			il2x_gc_diag_scan_words(lo, hot, thread, &reported);
		}
		/* what the mark read of it: the registers of a thread that left for native code, parked_jmp of any other */
#if defined(IL2X_GC_NATIVE_CAPTURE)
		if (thread->parked_native)
			il2x_gc_diag_scan_words((void*)thread->parked_registers, (void*)(thread->parked_registers + IL2X_GC_NATIVE_REGISTERS), thread, &reported);
		else
#endif
		il2x_gc_diag_scan_words((void*)&thread->parked_jmp,
			(il2x_u8*)&thread->parked_jmp + sizeof(thread->parked_jmp),
			thread, &reported);
	}

	/* Clear temporary DIAG_SEEN marks so sweep still sees true reachability. */
	for (object = il2x_gc_all; object != 0; object = IL2X_GC_LONG(object)->next_all)
	{
		if ((object->flags & 0x100u) != 0)
			object->flags &= ~(IL2X_GC_MARK | 0x100u);
	}
	il2x_gc_cells_diag_unmark();

	if (reported != 0)
	{
		fprintf(stderr,
			"PortableGC: precise-vs-conservative hint: %u unmarked stack-reachable object(s) this collection (lifetime hints=%lu collect=%lu) — stale dead pointers expected; use poison AV as authority\n",
			reported, il2x_gc_missing_root_reports, il2x_gc_collect_serial);
		fflush(stderr);
	}
}

static void il2x_gc_diag_quarantine(il2x_gc_object* object)
{
	void* payload = il2x_gc_payload(object);
	il2x_gc_diag_snapshot_type(object);
	IL2X_GC_LONG(object)->poison_collect_serial = il2x_gc_collect_serial;
	if (payload != 0 && il2x_gc_size(object) != 0)
		memset(payload, IL2X_GC_POISON_BYTE, il2x_gc_size(object));
	IL2X_GC_LONG(object)->next_all = il2x_gc_quarantine;
	il2x_gc_quarantine = object;
	il2x_gc_quarantine_count += 1u;
}

/* Find a quarantined block whose header or payload contains addr (for AV attribution). */
static il2x_gc_object* il2x_gc_diag_find_quarantined(void* addr)
{
	il2x_gc_object* object;
	il2x_u8* p = (il2x_u8*)addr;
	if (p == 0) return 0;
	for (object = il2x_gc_quarantine; object != 0; object = IL2X_GC_LONG(object)->next_all)
	{
		il2x_u8* start = (il2x_u8*)IL2X_GC_LONG(object); /* a stress build: every object has that part */
		il2x_u8* end = (il2x_u8*)il2x_gc_payload(object) + il2x_gc_size(object);
		if (p >= start && p < end) return object;
	}
	return 0;
}

static int il2x_gc_diag_is_poison_pattern(void* addr)
{
	il2x_native_uint v = (il2x_native_uint)addr;
	il2x_native_uint poison = 0;
	size_t i;
	for (i = 0; i != sizeof(v); ++i) poison = (poison << 8) | (il2x_native_uint)IL2X_GC_POISON_BYTE;
	return v == poison || v == ~(il2x_native_uint)0;
}

static void il2x_gc_diag_report_poison_fault(void* fault_addr, void* ip, unsigned long code)
{
	il2x_gc_object* object;
	il2x_u32 kind;
	if (il2x_gc_poison_fault_reports >= 3u) return;

	fprintf(stderr, "PortableGC AV: fault=%p ip=%p code=0x%lx quarantine=%lu\n",
		fault_addr, ip, code, il2x_gc_quarantine_count);
	fflush(stderr);

	object = il2x_gc_diag_find_quarantined(fault_addr);
	if (object == 0 && ip != 0) object = il2x_gc_diag_find_quarantined(ip);
	if (object == 0)
	{
		/* Poisoned object* often becomes 0xD1D1D1D1… — not inside a block. Prefer the newest
		 * quarantine that still has a conservative hint_slot (the missing-root story). */
		il2x_gc_object* q;
		il2x_gc_object* hinted = 0;
		unsigned n = 0;
		if (il2x_gc_diag_is_poison_pattern(fault_addr))
		{
			fprintf(stderr,
				"PortableGC poison-fault: fault address is poison/all-ones (stale ref load), not a payload byte\n");
		}
		else
		{
			fprintf(stderr, "PortableGC poison-fault: no quarantined block contains fault/ip; recent quarantines:\n");
		}
		for (q = il2x_gc_quarantine; q != 0 && n < 8u; q = IL2X_GC_LONG(q)->next_all, ++n)
		{
			if (hinted == 0 && IL2X_GC_LONG(q)->hint_stack_slot != 0) hinted = q;
			fprintf(stderr,
				"  #%u payload=%p size=%lu type=%s alloc_serial=%lu poison_collect=%lu hint_slot=%p\n",
				n + 1u,
				il2x_gc_payload(q),
				(unsigned long)il2x_gc_size(q),
				IL2X_GC_LONG(q)->type_name != 0 ? IL2X_GC_LONG(q)->type_name : "?",
				IL2X_GC_LONG(q)->alloc_serial,
				IL2X_GC_LONG(q)->poison_collect_serial,
				IL2X_GC_LONG(q)->hint_stack_slot);
		}
		if (hinted != 0)
		{
			fprintf(stderr,
				"PortableGC poison-fault: likeliest block payload=%p type=%s alloc_serial=%lu poison_collect=%lu hint_slot=%p\n",
				il2x_gc_payload(hinted),
				IL2X_GC_LONG(hinted)->type_name != 0 ? IL2X_GC_LONG(hinted)->type_name : "?",
				IL2X_GC_LONG(hinted)->alloc_serial,
				IL2X_GC_LONG(hinted)->poison_collect_serial,
				IL2X_GC_LONG(hinted)->hint_stack_slot);
		}
		fflush(stderr);
		il2x_gc_poison_fault_reports += 1u;
		return;
	}

	il2x_gc_poison_fault_reports += 1u;
	kind = object->flags & IL2X_GC_KIND_MASK;
	fprintf(stderr,
		"PortableGC poison-fault #%u: fault=%p code=0x%lx\n"
		"  block: payload=%p size=%lu kind=%s type=%s alloc_serial=%lu poison_collect=%lu alloc_site=%p hint_slot=%p\n",
		il2x_gc_poison_fault_reports,
		fault_addr,
		code,
		il2x_gc_payload(object),
		(unsigned long)il2x_gc_size(object),
		il2x_gc_kind_name(kind),
		IL2X_GC_LONG(object)->type_name != 0 ? IL2X_GC_LONG(object)->type_name : "?",
		IL2X_GC_LONG(object)->alloc_serial,
		IL2X_GC_LONG(object)->poison_collect_serial,
		IL2X_GC_LONG(object)->alloc_site,
		IL2X_GC_LONG(object)->hint_stack_slot);
	if (IL2X_GC_LONG(object)->alloc_frame_count != 0)
	{
		fprintf(stderr, "  alloc frames:\n");
		il2x_gc_diag_print_frames((const void* const*)IL2X_GC_LONG(object)->alloc_frames, IL2X_GC_LONG(object)->alloc_frame_count);
	}
	fprintf(stderr,
		"  story: live at alloc #%lu; unmarked and poisoned at collect #%lu; touched after free (missing root or mutator-during-mark).\n",
		IL2X_GC_LONG(object)->alloc_serial, IL2X_GC_LONG(object)->poison_collect_serial);
	fflush(stderr);
}

#if defined(_WIN32)
/*
 * EXCEPTION_RECORD layout with fixed-width fields (do not include windows.h — it conflicts with
 * il2x_platform's hand declarations). Matches Win32/Win64 LLP64 EXCEPTION_RECORD.
 */
typedef struct il2x_gc_exception_record
{
	il2x_u32 ExceptionCode;
	il2x_u32 ExceptionFlags;
	struct il2x_gc_exception_record* ExceptionRecord;
	void* ExceptionAddress;
	il2x_u32 NumberParameters;
#if defined(_WIN64) || defined(__x86_64__) || defined(_M_X64)
	il2x_u32 __unusedAlignment;
#endif
	il2x_native_uint ExceptionInformation[15];
} il2x_gc_exception_record;

typedef struct il2x_gc_exception_pointers
{
	il2x_gc_exception_record* ExceptionRecord;
	void* ContextRecord;
} il2x_gc_exception_pointers;

typedef long (__stdcall *il2x_gc_veh)(il2x_gc_exception_pointers*);
__declspec(dllimport) void* __stdcall AddVectoredExceptionHandler(unsigned long first, il2x_gc_veh handler);

static long __stdcall il2x_gc_diag_veh(il2x_gc_exception_pointers* info)
{
	il2x_gc_exception_record* record;
	void* fault = 0;
	il2x_u8* raw;
	if (info == 0 || info->ExceptionRecord == 0) return 0; /* EXCEPTION_CONTINUE_SEARCH */
	record = info->ExceptionRecord;
	if (record->ExceptionCode != 0xC0000005u) return 0;
	/* ExceptionInformation[1] is the virtual address that could not be accessed. */
	if (record->NumberParameters >= 2u)
		fault = (void*)(il2x_native_uint)record->ExceptionInformation[1];
	/* Layout sanity: if NumberParameters looks absurd, read ExceptionInformation at byte offset 32 (x64). */
	if (record->NumberParameters > 15u
		|| (fault == 0 && record->NumberParameters >= 2u)
		|| fault == (void*)~(il2x_native_uint)0)
	{
		raw = (il2x_u8*)record;
#if defined(_WIN64) || defined(__x86_64__) || defined(_M_X64)
		/* EXCEPTION_RECORD: ExceptionInformation at +32 on x64. */
		fault = *(void**)(raw + 32 + sizeof(il2x_native_uint)); /* [1] */
		fprintf(stderr,
			"PortableGC AV layout: code=0x%x flags=0x%x n=%u info0=%p info1=%p raw+32=%p raw+40=%p\n",
			(unsigned)record->ExceptionCode,
			(unsigned)record->ExceptionFlags,
			(unsigned)record->NumberParameters,
			(void*)(il2x_native_uint)record->ExceptionInformation[0],
			(void*)(il2x_native_uint)record->ExceptionInformation[1],
			*(void**)(raw + 32),
			*(void**)(raw + 40));
		fflush(stderr);
#endif
	}
	il2x_gc_diag_report_poison_fault(fault, record->ExceptionAddress, (unsigned long)record->ExceptionCode);
	return 0;
}

static void il2x_gc_diag_install_fault_handler(void)
{
	void* handle = AddVectoredExceptionHandler(1, il2x_gc_diag_veh);
	fprintf(stderr, "PortableGC stress: vectored AV handler %s\n", handle != 0 ? "installed" : "FAILED");
	fflush(stderr);
}
#else
static void il2x_gc_diag_install_fault_handler(void)
{
	/* POSIX: poison AV still terminates; extend with sigaction if needed on hosted. */
}
#endif

#endif /* IL2X_GC_STRESS */

static void* il2x_gc_page_key(void* pointer)
{
	return (void*)(((il2x_native_uint)(il2x_u8*)pointer) & ~((il2x_native_uint)IL2X_GC_PAGE_SIZE - 1));
}

static size_t il2x_gc_page_bucket(void* key, size_t buckets)
{
	il2x_native_uint value = (il2x_native_uint)key >> IL2X_GC_PAGE_SHIFT;
	return (size_t)(value & (il2x_native_uint)(buckets - 1));
}

static size_t il2x_gc_page_hash(void* key)
{
	return il2x_gc_page_bucket(key, il2x_gc_page_buckets);
}

#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
static int il2x_gc_test_page_table_refused;
#endif

/*
 * Gives the table room for that many pages: twice the buckets until they are enough, and every page moved
 * to its new chain. At an allocation only, under the heap lock and never while the other threads are
 * stopped (the sweep adds no page the table did not have before it). The new table is whole before the
 * old one is given up: when the C library has no memory for it, the old one stays as it is and stays
 * right, only with longer chains, and the next allocation asks again.
 */
static void il2x_gc_pages_grow(size_t pages)
{
	size_t buckets = il2x_gc_page_buckets;
	size_t bucket;
	il2x_gc_page** table;

	while (buckets < pages)
	{
		if (buckets > ((size_t)-1) / sizeof(il2x_gc_page*) / 2) return;
		buckets *= 2;
	}
	if (buckets == il2x_gc_page_buckets) return;
#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
	if (il2x_gc_test_page_table_refused) return;
#endif
	IL2X_GC_C_HEAP_CALL("il2x_gc_pages_grow");
	table = (il2x_gc_page**)malloc(buckets * sizeof(il2x_gc_page*));
	if (table == 0) return;
	memset(table, 0, buckets * sizeof(il2x_gc_page*));

	for (bucket = 0; bucket != il2x_gc_page_buckets; ++bucket)
	{
		il2x_gc_page* entry = il2x_gc_pages[bucket];
#if defined(IL2X_GC_NEG_PAGE_TABLE_GROW)
		/* Negative control: the pages of every eighth chain are lost. GcPageTableGrowth must fail. */
		if ((bucket & 7) == 0) continue;
#endif
		while (entry != 0)
		{
			il2x_gc_page* next = entry->next;
			size_t moved = il2x_gc_page_bucket(entry->key, buckets);
			entry->next = table[moved];
			table[moved] = entry;
			entry = next;
		}
	}
	if (il2x_gc_pages != il2x_gc_pages_at_start) free(il2x_gc_pages);
	il2x_gc_pages = table;
	il2x_gc_page_buckets = buckets;
}

#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
/*
 * For the test GcDirectoryOutOfMemory only, which is built with this define. An allocation gets no node
 * for the page directory, as if the C library had no memory left, until one has failed because of it
 * (the exception that says so is an object too): with nth above 0 from the nth node on that an
 * allocation asks for, wherever it would come from; with nth below 0 whenever no node is free, which is
 * when the C library would be asked. 0 switches it off. Returns how many allocations got their nodes
 * only after the collection that is made for them.
 */
static int il2x_gc_test_directory_countdown;
static int il2x_gc_test_directory_retried;

int il2x_gc_test_directory_oom(int nth);
int il2x_gc_test_directory_oom(int nth)
{
	il2x_gc_test_directory_countdown = nth;
	return il2x_gc_test_directory_retried;
}

/*
 * For the test GcPageTableGrowth: how many buckets the table of the directory has, and how many pages.
 * With refuse the table gets no memory to grow, as if the C library had none left, until it is 0 again.
 */
int il2x_gc_test_page_table_buckets(int refuse);
int il2x_gc_test_page_table_buckets(int refuse)
{
	il2x_gc_test_page_table_refused = refuse;
	return (int)il2x_gc_page_buckets;
}

int il2x_gc_test_page_table_pages(void);
int il2x_gc_test_page_table_pages(void)
{
	return (int)il2x_gc_page_count;
}

static int il2x_gc_test_directory_refuses(int none_free)
{
	if (il2x_gc_test_directory_countdown == 0) return 0;
	if (il2x_gc_test_directory_countdown < 0) return none_free;
	if (il2x_gc_test_directory_countdown == 1) return 1;
	il2x_gc_test_directory_countdown -= 1;
	return 0;
}
#endif

/*
 * fresh: whether a node may come from the C library when none is free. Not while the other threads are
 * stopped (see il2x_gc_collect_world): the sweep builds the directory again out of the nodes it has just
 * taken apart, which are enough, because the objects that stay need no more nodes than all of them did.
 */
static il2x_gc_page* il2x_gc_page_acquire(int fresh)
{
	il2x_gc_page* page = il2x_gc_page_free;
#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
	if (fresh && il2x_gc_test_directory_refuses(page == 0)) return 0;
#endif
	if (page != 0)
	{
		il2x_gc_page_free = page->next;
		return page;
	}
	if (!fresh) return 0;
	IL2X_GC_C_HEAP_CALL("il2x_gc_page_acquire");
	return (il2x_gc_page*)malloc(sizeof(il2x_gc_page));
}

static il2x_gc_page_ref* il2x_gc_ref_acquire(int fresh)
{
	il2x_gc_page_ref* ref = il2x_gc_ref_free;
#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
	if (fresh && il2x_gc_test_directory_refuses(ref == 0)) return 0;
#endif
	if (ref != 0)
	{
		il2x_gc_ref_free = ref->next;
		return ref;
	}
	if (!fresh) return 0;
	IL2X_GC_C_HEAP_CALL("il2x_gc_ref_acquire");
	return (il2x_gc_page_ref*)malloc(sizeof(il2x_gc_page_ref));
}

/*
 * Small objects lie in blocks of cells. A block is IL2X_GC_BLOCK_SIZE bytes at an address that is a
 * multiple of that size, and all its cells have one size, a multiple of 16 bytes: a class for every 16
 * bytes up to IL2X_GC_CELL_MOST, header of the object and trailing pad included. An object that needs
 * more is a large one: memory of its own from the C library, found through the page directory.
 *
 * What the collector knows of a block is not in the block: it is a record beside it (il2x_gc_block), in
 * a table that comes with the chunk, and the cells begin at the first byte of the block. The record has
 * two bits for each cell: `taken`, the cell holds an object, and `marks`, the collection that runs has
 * marked that object. With the records at the head of the blocks, every one of them lay at the same
 * distance from a multiple of 64 KB and so in the same few places of the processor's cache: a collection
 * of a list of 4 million objects linked at random took 651 ms in place of 477, and two loops of OptBench
 * that only read objects (FieldChain, ListWalk) took 2.1 ns in place of 1.2.
 *
 * Which object an address belongs to is arithmetic here: the block from the address (the table of
 * blocks says whether there is one), the cell from the distance to the first cell, the bit of the cell
 * says whether it holds an object, and the header of the object says how long that is. The answers are
 * the ones the page directory gives for a large object: the object for an address from its header up to
 * one word past its end with the conservative scan (IL2X_GC_ALLOC_PAD), nothing for an address in a cell
 * that holds no object, behind the end of the object in its cell, and behind the last cell. The objects
 * of blocks are in no page of the directory, not in the table of object starts and not in the list of
 * all objects (il2x_gc_all): that list has the large objects only.
 *
 * A collection marks a small object by setting its bit and never writes into the object for it. The
 * sweep of the small objects (il2x_gc_cells_sweep) reads the bits alone: a cell that is taken and not
 * marked held an object that is dead, and from then on the cell is not taken. No cell is read or written
 * for that, so a dead object costs nothing, and a block none of whose objects was marked goes to the
 * pool in one step. The sweep leaves every mark clear, so nothing is walked before the next mark. What
 * the sweep cannot know without reading a cell is how long the dead object was, so the bytes a small
 * object counts for (il2x_gc_heap_size, and when the next collection is due) are what its cell can hold:
 * up to 15 bytes more than the object. A finalizer needs nothing here: an object whose finalizer has to
 * run is marked before the sweep (il2x_gc_finalizer_process), so the sweep never meets one.
 *
 * The blocks are cut from chunks the C library gives: at an allocation only, under the heap lock and
 * never while the other threads are stopped, as the nodes of the page directory. The records of the
 * blocks of a chunk are asked for with the chunk, in one piece with its own record, so a collection never
 * asks for one. One block of a chunk is lost to the alignment. A block is cut from its chunk when a
 * class first needs it, and nothing of a chunk is written before that: with the head of every block of a
 * new chunk written at once, a small object in memory that was never used took 44 ns in place of 33 on
 * Windows, with the same number of page faults. A block that was cut is in the table of blocks for as
 * long as the chunk is there, and it is in one of four states:
 *   - in the pool (cell 0): it belongs to no class and holds nothing. `count` is 0, so the lookup finds
 *     no cell in it and reads none of its bits.
 *   - in the list of its class: it has a cell that is not taken, and no thread has it.
 *   - in the hand of a thread (il2x_gc_thread.pool): it has a cell that is not taken, it is in no list,
 *     and that thread alone takes cells from it. See "The pools of a thread" below.
 *   - full: in no list, and no thread has it.
 * A cell that is not taken is handed out for the next object of its class, the cell with the lowest
 * address of the block first, from the block the thread has for the class, which it took from the head
 * of the list of the class. Nothing is cleared when a cell becomes free: an allocation clears what it
 * hands out, as before.
 *
 * A block whose last object has died goes to the pool, and a class that needs a block takes one from
 * there before one is cut or a new chunk is asked for: the block is made anew for the size of that class,
 * all its bits cleared before a cell of it is handed out. A chunk none of whose blocks was in use from
 * the end of one collection that counts to the end of the next is given back to the C library
 * (il2x_gc_chunks_give_back), the records of its blocks with it: the blocks leave the table first, so no
 * address in it is taken for a block afterwards, and neither its memory nor its bits are read again.
 *
 * A collection counts for that when the program asked for it (GC.Collect), or when the program has put
 * as many bytes into cells since the last one that counted as all the blocks hold. Every collection
 * counted at first, and a program whose heap rises and falls in waves then ran up to a half slower:
 * a collection that finds little alive sets the next one near, the first collections of a wave came
 * before the wave had reached the chunks the wave before had left, and they were given back and asked
 * for again in every wave (20 waves of 50 MB: 241 -> 376 ms with msvc, the time of the page faults).
 * With the count of bytes, memory a wave left goes back when two whole waves did not need it.
 *
 * In a stress build a dead object is poisoned and kept in quarantine like every dead object, and its
 * cell is never handed out again: the sweep reads the same bits and then goes to each dead cell for
 * that, the cell is no longer taken, and an allocation takes the next cell of its block that was never
 * used (`cursor` counts them there). So no block becomes empty and no chunk is given back: an address
 * that is used after its object died finds the poison. Before each mark a stress build compares the bits
 * with the cells (il2x_gc_cells_selfcheck), which is the check of what the sweep without stress takes
 * from the bits alone.
 */
#define IL2X_GC_CELL_FREE 0x80u  /* flags of a dead object in the quarantine of a stress build: its cell is not handed out again */
#define IL2X_GC_BLOCK_SHIFT 16
#define IL2X_GC_BLOCK_SIZE ((size_t)1 << IL2X_GC_BLOCK_SHIFT)
#define IL2X_GC_BLOCK_BIT_WORDS 64u /* 32 bits each: a block has at most 2048 cells, of 32 bytes */
#define IL2X_GC_CHUNK_BLOCKS_FIRST 4   /* blocks of memory asked for at once while the heap is small */
#define IL2X_GC_CHUNK_BLOCKS 16        /* and later */
#define IL2X_GC_CHUNK_EMPTY_COLLECTIONS 2u /* a chunk is given back when it was empty at the end of that many collections in a row */

struct il2x_gc_chunk;

/* a cell is 32 bytes or more: the header, a byte and the pad are more than 16 */
typedef char il2x_gc_cells_have_bits[IL2X_GC_SMALL_FRONT + IL2X_GC_OBJECT_SIZE + 1 + IL2X_GC_ALLOC_PAD > 16 ? 1 : -1];

typedef struct il2x_gc_block
{
	il2x_u8* cells;   /* the block: its cells begin there */
	il2x_u32 cell;    /* bytes of a cell; 0: the block is in the pool */
	il2x_u32 count;   /* cells of the block */
	il2x_u32 cursor;  /* the words of `taken` in front of this one have no cell left; in a stress build: the cells in front of this one have been handed out */
	il2x_u32 live;    /* cells that hold an object */
	il2x_u32 shares;  /* 2^20 / (cell / 16), rounded up: see il2x_gc_cell_locate */
	il2x_u32 listed;  /* in the list of its class, or in the pool */
	struct il2x_gc_block* next;   /* in the list of its class, or in the pool */
	struct il2x_gc_block* previous;
	struct il2x_gc_chunk* chunk;
	il2x_u32 marks[IL2X_GC_BLOCK_BIT_WORDS];  /* a bit for each cell: the collection that runs has marked its object. All clear between collections. */
	il2x_u32 taken[IL2X_GC_BLOCK_BIT_WORDS];  /* a bit for each cell: it holds an object */
} il2x_gc_block;

/* The records of its blocks lie behind the record of the chunk, in the same piece of memory. */
typedef struct il2x_gc_chunk
{
	void* memory;          /* what the C library gave */
	il2x_u8* first;        /* its first block */
	il2x_u32 blocks;
	il2x_u32 cut;          /* how many of them have been cut: the others were never touched */
	il2x_u32 pooled;       /* how many of those are in the pool */
	il2x_u32 empty;        /* collections that count, in a row, since one of them was last taken from the pool */
	struct il2x_gc_chunk* next;
} il2x_gc_chunk;

#define IL2X_GC_CHUNK_BLOCK(chunk, i) ((il2x_gc_block*)((chunk) + 1) + (i))

static il2x_gc_block** il2x_gc_blocks;  /* open addressing, at most half full */
static size_t il2x_gc_block_slots;
static size_t il2x_gc_block_count;
static il2x_gc_block* il2x_gc_cell_blocks[IL2X_GC_CELL_CLASSES];  /* the blocks of a class with a cell to hand out */
static il2x_gc_block* il2x_gc_block_pool;
static il2x_gc_chunk* il2x_gc_chunks;
static il2x_gc_chunk* il2x_gc_chunk_cutting;  /* the chunk with blocks that have not been cut, or 0 */
static size_t il2x_gc_chunk_count;
static size_t il2x_gc_cell_bytes_taken;     /* bytes of the cells handed out since the last collection that counted */
static size_t il2x_gc_small_count;          /* objects in cells: they are in no list, and the mark needs room for each */
static volatile int il2x_gc_collect_asked;  /* the program asked for the collection: it counts */

#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
static int il2x_gc_test_blocks_refused;
#endif

static size_t il2x_gc_block_slot(il2x_u8* cells, size_t slots)
{
	il2x_native_uint value = (il2x_native_uint)cells >> IL2X_GC_BLOCK_SHIFT;
	value *= (il2x_native_uint)0x9E3779B1u;
	value ^= value >> 15;
	return (size_t)(value & (il2x_native_uint)(slots - 1));
}

/*
 * The block that was found last: references that follow each other often lead into the same one (20
 * million references to 16 objects: 64 -> 47 ms). il2x_gc_chunks_give_back forgets it.
 */
static il2x_gc_block* il2x_gc_block_last;

/* The record of the block the address lies in, or 0. */
static il2x_gc_block* il2x_gc_block_find(void* pointer)
{
	il2x_u8* wanted = (il2x_u8*)((il2x_native_uint)(il2x_u8*)pointer & ~(il2x_native_uint)(IL2X_GC_BLOCK_SIZE - 1));
	size_t mask;
	size_t slot;
	if (il2x_gc_block_last != 0 && il2x_gc_block_last->cells == wanted) return il2x_gc_block_last;
	if (il2x_gc_block_slots == 0) return 0;
	mask = il2x_gc_block_slots - 1;
	slot = il2x_gc_block_slot(wanted, il2x_gc_block_slots);
	for (;;)
	{
		il2x_gc_block* block = il2x_gc_blocks[slot];
		if (block == 0) return 0;
		if (block->cells == wanted)
		{
			il2x_gc_block_last = block;
			return block;
		}
		slot = (slot + 1) & mask;
	}
}

/* How many bits are set. */
static il2x_u32 il2x_gc_bits_count(il2x_u32 bits)
{
	bits = bits - ((bits >> 1) & 0x55555555u);
	bits = (bits & 0x33333333u) + ((bits >> 2) & 0x33333333u);
	return (((bits + (bits >> 4)) & 0x0F0F0F0Fu) * 0x01010101u) >> 24;
}

#define IL2X_GC_NO_CELL ((size_t)-1)

/*
 * The record of the block the address lies in, or 0 when it lies in none. *at is then the cell the
 * address lies in if that cell holds an object, and IL2X_GC_NO_CELL otherwise. Neither the block nor a
 * cell is read: the bits say it.
 */
static il2x_gc_block* il2x_gc_cell_locate(void* pointer, size_t* at)
{
	il2x_gc_block* block = il2x_gc_block_find(pointer);
	size_t index;
	if (block == 0) return 0;
	*at = IL2X_GC_NO_CELL;
	/*
	 * (p - cells) / cell without a division, which the mark would pay for every reference: the distance
	 * is below 2^16 and a multiple of 16 is all that counts, so distance / 16 is below 2^12, and with
	 * shares = 2^20 / (cell / 16) rounded up, (distance / 16) * shares / 2^20 is the quotient exactly
	 * (shares is too large by less than cell / 16 <= 32 parts in 2^20, and 2^12 * 32 is below 2^20).
	 * A block of the pool has no cell (count 0), whatever this computes for it.
	 */
#if IL2X_GC_BLOCK_SHIFT > 16
#error il2x_gc_cell_locate: the arithmetic is for blocks of at most 64 KB and cells of at most 512 bytes
#endif
	index = (size_t)((((il2x_u32)((il2x_u8*)pointer - block->cells) >> 4) * block->shares) >> 20);
	if (index >= block->count) return block;
#if defined(IL2X_GC_NEG_CELL_LOOKUP)
	/* Negative control: every eighth cell of a block is not found. GcCells must fail. */
	if ((index & 7) == 7) return block;
#endif
	if (((block->taken[index >> 5] >> (index & 31)) & 1u) == 0) return block;
	*at = index;
	return block;
}

/*
 * Whether the address lies in a block. If so, *found is the object it belongs to, or 0 when it belongs
 * to none: the block answers for all its addresses, and the page directory is not asked.
 */
static int il2x_gc_cell_find(void* pointer, il2x_gc_object** found)
{
	size_t at;
	il2x_gc_block* block = il2x_gc_cell_locate(pointer, &at);
	il2x_gc_object* object;
	if (block == 0) return 0;
	*found = 0;
	if (at == IL2X_GC_NO_CELL) return 1;
	object = (il2x_gc_object*)(block->cells + IL2X_GC_SMALL_FRONT + at * block->cell);
	/* Half-open [object, payload+size+pad), as in the page directory. */
	if ((il2x_u8*)pointer >= (il2x_u8*)il2x_gc_payload(object) + il2x_gc_size(object) + IL2X_GC_ALLOC_PAD) return 1;
	*found = object;
	return 1;
}

static void il2x_gc_block_link(il2x_gc_block** list, il2x_gc_block* block)
{
	block->previous = 0;
	block->next = *list;
	if (*list != 0) (*list)->previous = block;
	*list = block;
	block->listed = 1;
}

static void il2x_gc_block_unlink(il2x_gc_block** list, il2x_gc_block* block)
{
	if (block->previous != 0) block->previous->next = block->next;
	else *list = block->next;
	if (block->next != 0) block->next->previous = block->previous;
	block->next = 0;
	block->previous = 0;
	block->listed = 0;
}

/* The block holds nothing from here on and belongs to no class. */
static void il2x_gc_block_to_pool(il2x_gc_block* block)
{
	block->cell = 0;
	block->count = 0;
	block->cursor = 0;
	block->live = 0;
	block->shares = 0;
	il2x_gc_block_link(&il2x_gc_block_pool, block);
	block->chunk->pooled += 1;
}

static void il2x_gc_block_table_put(il2x_gc_block** table, size_t slots, il2x_gc_block* block)
{
	size_t slot = il2x_gc_block_slot(block->cells, slots);
	while (table[slot] != 0) slot = (slot + 1) & (slots - 1);
	table[slot] = block;
}

/* Takes the block out of the table; the blocks behind it in its run move up, so that each is still found. */
static void il2x_gc_block_table_take(il2x_gc_block* block)
{
	size_t mask = il2x_gc_block_slots - 1;
	size_t hole = il2x_gc_block_slot(block->cells, il2x_gc_block_slots);
	size_t at;
	while (il2x_gc_blocks[hole] != block)
	{
		if (il2x_gc_blocks[hole] == 0) return;
		hole = (hole + 1) & mask;
	}
	il2x_gc_blocks[hole] = 0;
	at = hole;
	for (;;)
	{
		size_t home;
		at = (at + 1) & mask;
		if (il2x_gc_blocks[at] == 0) return;
		home = il2x_gc_block_slot(il2x_gc_blocks[at]->cells, il2x_gc_block_slots);
		/* it stays where it is when its own slot lies behind the hole and not behind itself, going round */
		if (hole <= at ? (hole < home && home <= at) : (hole < home || home <= at)) continue;
		il2x_gc_blocks[hole] = il2x_gc_blocks[at];
		il2x_gc_blocks[at] = 0;
		hole = at;
	}
}

/*
 * A new chunk, none of its blocks cut, or 0 when the C library has no memory for it or for the records
 * of its blocks. Under the heap lock, at an allocation.
 */
static int il2x_gc_chunk_new(void)
{
	size_t blocks = il2x_gc_block_count < 3 * (IL2X_GC_CHUNK_BLOCKS_FIRST - 1) ? IL2X_GC_CHUNK_BLOCKS_FIRST : IL2X_GC_CHUNK_BLOCKS;
	il2x_gc_chunk* chunk;
	il2x_u8* memory;
#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
	if (il2x_gc_test_blocks_refused) return 0;
#endif
	IL2X_GC_C_HEAP_CALL("il2x_gc_chunk_new");
	/* with the records of its blocks, the bits of their cells in them: a collection never asks for one */
	chunk = (il2x_gc_chunk*)malloc(sizeof(il2x_gc_chunk) + blocks * sizeof(il2x_gc_block));
	if (chunk == 0) return 0;
	/* the C library aligns to less than a block: the first block begins inside the memory, and one is lost */
	memory = (il2x_u8*)malloc(blocks * IL2X_GC_BLOCK_SIZE);
	if (memory == 0)
	{
		free(chunk);
		return 0;
	}
	chunk->memory = memory;
	chunk->first = (il2x_u8*)(((il2x_native_uint)memory + (il2x_native_uint)(IL2X_GC_BLOCK_SIZE - 1)) & ~(il2x_native_uint)(IL2X_GC_BLOCK_SIZE - 1));
	chunk->blocks = (il2x_u32)(chunk->first == memory ? blocks : blocks - 1);
	chunk->cut = 0;
	chunk->pooled = 0;
	chunk->empty = 0;
	chunk->next = il2x_gc_chunks;
	il2x_gc_chunks = chunk;
	il2x_gc_chunk_count += 1;
	il2x_gc_chunk_cutting = chunk;
	return 1;
}

/*
 * The next block of the chunk that has blocks left, from a new chunk when there is none: in the table,
 * in no list and of no class yet. 0 when the C library has no memory, for the chunk or for the table;
 * nothing is changed then but that a new chunk may be there, with no block cut.
 */
static il2x_gc_block* il2x_gc_block_cut(void)
{
	il2x_gc_chunk* chunk;
	il2x_gc_block* block;
	if (il2x_gc_chunk_cutting == 0 && !il2x_gc_chunk_new()) return 0;
	if ((il2x_gc_block_count + 1) * 2 > il2x_gc_block_slots)
	{
		size_t slots = il2x_gc_block_slots == 0 ? 64 : il2x_gc_block_slots * 2;
		il2x_gc_block** table;
		size_t i;
		if (slots > ((size_t)-1) / sizeof(il2x_gc_block*)) return 0;
		IL2X_GC_C_HEAP_CALL("il2x_gc_block_cut");
		table = (il2x_gc_block**)malloc(slots * sizeof(il2x_gc_block*));
		if (table == 0) return 0;
		memset(table, 0, slots * sizeof(il2x_gc_block*));
		for (i = 0; i != il2x_gc_block_slots; ++i)
		{
			if (il2x_gc_blocks[i] != 0) il2x_gc_block_table_put(table, slots, il2x_gc_blocks[i]);
		}
		free(il2x_gc_blocks);
		il2x_gc_blocks = table;
		il2x_gc_block_slots = slots;
	}
	chunk = il2x_gc_chunk_cutting;
	block = IL2X_GC_CHUNK_BLOCK(chunk, chunk->cut);
	block->cells = chunk->first + (size_t)chunk->cut * IL2X_GC_BLOCK_SIZE;
	block->cell = 0;
	block->count = 0;
	chunk->cut += 1;
	if (chunk->cut == chunk->blocks) il2x_gc_chunk_cutting = 0;
	block->chunk = chunk;
	block->next = 0;
	block->previous = 0;
	block->listed = 0;
	il2x_gc_block_table_put(il2x_gc_blocks, il2x_gc_block_slots, block);
	il2x_gc_block_count += 1;
	return block;
}

/*
 * At the end of a sweep, under the heap lock, where the C library may be called (the sweep of a build
 * without stress runs when the other threads run again; a stress build has no chunk to give back). In a
 * collection that counts, a chunk all of whose cut blocks are in the pool and have been since the end
 * of the one that counted before goes back to the C library: its blocks leave the table and the pool first.
 */
static void il2x_gc_chunks_give_back(void)
{
	il2x_gc_chunk** link = &il2x_gc_chunks;
	if (!il2x_gc_collect_asked && il2x_gc_cell_bytes_taken < il2x_gc_block_count * IL2X_GC_BLOCK_SIZE) return;
	il2x_gc_collect_asked = 0;
	il2x_gc_cell_bytes_taken = 0;
	while (*link != 0)
	{
		il2x_gc_chunk* chunk = *link;
		size_t i;
		if (chunk->pooled != chunk->cut)
		{
			chunk->empty = 0;
			link = &chunk->next;
			continue;
		}
		chunk->empty += 1;
		if (chunk->empty < IL2X_GC_CHUNK_EMPTY_COLLECTIONS)
		{
			link = &chunk->next;
			continue;
		}
		for (i = 0; i != chunk->cut; ++i)
		{
			il2x_gc_block* block = IL2X_GC_CHUNK_BLOCK(chunk, i);
			il2x_gc_block_unlink(&il2x_gc_block_pool, block);
#if !defined(IL2X_GC_NEG_CHUNK_TABLE)
			/* Negative control without this: the table still names the blocks of memory that is gone. GcCells must fail. */
			il2x_gc_block_table_take(block);
#endif
			il2x_gc_block_count -= 1;
		}
		il2x_gc_block_last = 0;
		if (il2x_gc_chunk_cutting == chunk) il2x_gc_chunk_cutting = 0;
		*link = chunk->next;
		il2x_gc_chunk_count -= 1;
		IL2X_GC_C_HEAP_CALL("il2x_gc_chunks_give_back");
		free(chunk->memory);
		free(chunk); /* the records of its blocks with it: the table names none of them any more */
	}
}

/*
 * A block of that class with a cell to hand out, or 0 when there is no memory for a new one: the block
 * at the head of the list of the class, then one of the pool, then one that was never used. It is in no
 * list from here on, and whoever asked has it: a thread, until it gives it back
 * (il2x_gc_pool_give_back) or has filled it. Under the heap lock.
 */
static il2x_gc_block* il2x_gc_block_for(size_t cls)
{
	il2x_gc_block* block = il2x_gc_cell_blocks[cls];
	size_t cell;
	if (block != 0)
	{
		il2x_gc_block_unlink(&il2x_gc_cell_blocks[cls], block);
		return block;
	}
	/* a block of the pool, or one that was never used, made anew for this class: none of its cells is taken */
	cell = cls << 4;
	block = il2x_gc_block_pool;
	if (block != 0)
	{
		il2x_gc_block_unlink(&il2x_gc_block_pool, block);
		block->chunk->pooled -= 1;
	}
	else
	{
		block = il2x_gc_block_cut();
		if (block == 0) return 0;
	}
	block->chunk->empty = 0;
	/* the bits first: whatever the block was before, no cell of it holds an object or is marked */
	memset(block->marks, 0, sizeof(block->marks));
	memset(block->taken, 0, sizeof(block->taken));
	block->cell = (il2x_u32)cell;
	block->count = (il2x_u32)(IL2X_GC_BLOCK_SIZE / cell);
	if (block->count > IL2X_GC_BLOCK_BIT_WORDS * 32u) block->count = IL2X_GC_BLOCK_BIT_WORDS * 32u;
	block->cursor = 0;
	block->live = 0;
	block->shares = (il2x_u32)((((size_t)1 << 20) + (cell >> 4) - 1) / (cell >> 4));
	return block;
}

/* Whether the block has no cell left to hand out. A stress build never hands a cell out twice. */
#if defined(IL2X_GC_STRESS)
#define IL2X_GC_BLOCK_FULL(block) ((block)->cursor == (block)->count)
#else
#define IL2X_GC_BLOCK_FULL(block) ((block)->live == (block)->count)
#endif

static void il2x_gc_object_begin(il2x_gc_object* object, size_t size, il2x_u32 flags, const il2x_u32* ref_offsets, il2x_u32 ref_count);

/*
 * A new object in a cell of the block, which is not full and which the caller has. The header and the
 * cleared payload come first and the bit of the cell after them: the cell counts as holding an object
 * from that bit on, and the lookup reads the header of every cell whose bit is set. Nothing in here stops
 * the thread, so a collection, which begins only when every other thread has stopped itself, sees the
 * object whole or not at all.
 *
 * Part of every function that calls it (IL2X_GC_INLINED): GCC keeps it a call otherwise, and a program
 * without threads then needed 986 ms for 100 million small objects where it needed 867 before a thread
 * had blocks of its own, and needs 770 with it inlined (GCC 16 on a Ryzen 7 7735HS). Clang inlines it
 * either way.
 */
#if defined(IL2X_COMPILER_MSVC)
#define IL2X_GC_INLINED static __forceinline
#elif defined(IL2X_GNU_EXTENSIONS)
#define IL2X_GC_INLINED static __inline__ __attribute__((__always_inline__))
#else
#define IL2X_GC_INLINED static
#endif
IL2X_GC_INLINED il2x_gc_object* il2x_gc_block_take(il2x_gc_block* block, size_t size, il2x_u32 flags, const il2x_u32* ref_offsets, il2x_u32 ref_count)
{
	il2x_gc_object* object;
	size_t index;
	il2x_u32 word;
	il2x_u32 bit;
#if defined(IL2X_GC_STRESS)
	/* the next cell that was never used: a cell whose object died is in quarantine for good */
	index = block->cursor;
	block->cursor += 1;
	word = (il2x_u32)(index >> 5);
	bit = (il2x_u32)1 << (index & 31);
#else
	{
		/*
		 * The cell with the lowest address that is not taken. The block has one below count, and the
		 * words in front of the cursor have none, so the first word with a clear bit has it: a clear
		 * bit behind the last cell can only be met in a block that is full.
		 */
		il2x_u32 open;
		word = block->cursor;
		while ((open = ~block->taken[word]) == 0) word += 1;
		block->cursor = word;
		bit = open & (0u - open);
		index = (size_t)word * 32u + il2x_gc_bits_count(bit - 1u);
	}
#endif
	object = (il2x_gc_object*)(block->cells + IL2X_GC_SMALL_FRONT + index * block->cell);
	il2x_gc_object_begin(object, size, flags | IL2X_GC_SMALL, ref_offsets, ref_count);
	block->taken[word] |= bit;
	block->live += 1;
	return object;
}

/* The bytes an object in a cell of that size counts for: what the cell can hold. */
#define IL2X_GC_CELL_HOLDS(cell) ((size_t)(cell) - IL2X_GC_SMALL_FRONT - IL2X_GC_OBJECT_SIZE - IL2X_GC_ALLOC_PAD)

/*
 * The pools of a thread.
 *
 * A thread takes its small objects from blocks of its own, one for each class of cells
 * (il2x_gc_thread.pool), and for that it needs no lock: il2x_gc_alloc_common finds the block, the cell
 * and the room in the record of the thread. With the heap lock for every object, a program that can
 * start threads spent most of an allocation on the lock, which is more than a mutex here: a thread that
 * waits for it has to count as stopped, so it first leaves its registers and the end of its stack for
 * the collector (il2x_gc_heap_lock_for). One thread made 25 million small objects in a second that way
 * where a program without threads made 140 million, and eight threads that allocated at once made fewer
 * objects together than one of them alone.
 * With blocks of its own that thread makes 140 million as well, and eight threads together 420 million
 * (msvc on a Core i7-12700K; 100 million objects of one thread 3930 -> 707 ms, 10 million of each of
 * eight threads 9859 -> 190 ms).
 *
 * What makes that sound:
 *
 *   - A thread is stopped by nobody but itself (il2x_gc_cooperate, the heap lock, a blocking region),
 *     and between the first byte it writes into a cell and the bit that says the cell holds an object
 *     it does not stop (il2x_gc_block_take). The collector reads the bits and the cells of a block only
 *     while every other thread counts as stopped, so it never meets a cell that is half made.
 *   - A thread has its blocks only until the next collection. With the other threads stopped, the
 *     collection takes the blocks of every thread back into the lists of their classes and adds up what
 *     each thread has taken (il2x_gc_pools_take_back). So the sweep, which runs when the threads run
 *     again and with the heap lock, changes no bit a thread could be writing: a thread has no block
 *     until it has asked for one with the heap lock, which the collection holds to its end. So, too, a
 *     thread that ended without a word, one of the host that is between two calls, and one that waits
 *     for hours keep nothing: there is nothing to remember about them.
 *   - A thread that detaches gives its blocks back itself (il2x_gc_pool_give_back), with the heap lock.
 *
 * What a thread has taken is counted in its own record (pool_bytes, pool_count) and added to the counts
 * of the heap whenever the thread has the heap lock anyway (il2x_gc_pool_settle): when it needs a block,
 * when its allowance is used up, when it makes a large object, and at a collection. The allowance
 * (pool_allowance) is what keeps the collections where they were: a thread may take that many bytes
 * before it has to ask, and asking is where a collection begins when one is due.
 *
 *   - While the program has one thread, the allowance is all that is left up to the threshold. The
 *     thread then asks at exactly the object at which il2x_gc_allocated used to pass the threshold, and
 *     since a block that is taken back goes to the head of the list of its class, where the thread
 *     takes it again, a program with one thread gets the same cells in the same order as it did when
 *     every object was taken from the lists: the same collections, the same addresses.
 *   - With more threads it is at most IL2X_GC_POOL_SLICE, and what the other threads have not told yet
 *     is not counted: a collection can come later than the threshold says, by a slice for each other
 *     thread at most. il2x_gc_heap_size leaves those bytes out for the same reason.
 *
 * A stress build collects at every allocation, so its allowance is always 0 and every object goes the
 * long way: the collection takes the blocks back, the thread asks for one again, and takes its cell
 * with the lock still held (il2x_gc_alloc_slow says why). Before each mark it counts the bits of every
 * block against what the block and the heap say, and it ends the program when a thread still has a
 * block or a block with a cell to hand out is in no list (il2x_gc_cells_selfcheck).
 *
 * Negative controls, each published by hand with --define, as the others of this file:
 *   IL2X_GC_NEG_POOL_KEPT    a collection leaves the threads their blocks. The check before the mark
 *                            ends the program where there is one; where there is none, the sweep
 *                            changes the bits of a block a thread is filling.
 *   IL2X_GC_NEG_POOL_COUNTS  a collection forgets what the threads have taken since they last told.
 *                            The check ends the program; without it the mark has no room.
 *   IL2X_GC_NEG_POOL_DETACH  a thread that ends keeps its blocks. GcThreadPools must fail: every
 *                            thread that ends takes a block of each class it used with it.
 */
#define IL2X_GC_POOL_SLICE ((size_t)256 * 1024)

/* Under the heap lock: what the thread has taken from its blocks since it last told is counted. */
static void il2x_gc_pool_flush(il2x_gc_thread* thread)
{
	il2x_gc_allocated += thread->pool_bytes;
	il2x_gc_small_count += thread->pool_count;
	thread->allocated_before += thread->pool_bytes;
	/* the cells themselves: what each holds, and the header and the pad of its object */
	il2x_gc_cell_bytes_taken += thread->pool_bytes + thread->pool_count * (IL2X_GC_SMALL_FRONT + IL2X_GC_OBJECT_SIZE + IL2X_GC_ALLOC_PAD);
	thread->pool_bytes = 0;
	thread->pool_count = 0;
}

/*
 * Under the heap lock, by the thread itself: its counts are added to those of the heap, and it is told
 * how many bytes of small objects it may take before it asks again.
 */
static void il2x_gc_pool_settle(il2x_gc_thread* thread)
{
	size_t room = 0;
	il2x_gc_pool_flush(thread);
#if !defined(IL2X_GC_STRESS)
	/* up to where il2x_gc_alloc_common would collect: the threshold, or the end of a back-off behind it */
	if (il2x_gc_threshold > il2x_gc_allocated) room = il2x_gc_threshold - il2x_gc_allocated;
	if (il2x_gc_stw_backoff_until > il2x_gc_allocated && il2x_gc_stw_backoff_until - il2x_gc_allocated > room)
		room = il2x_gc_stw_backoff_until - il2x_gc_allocated;
	/* no collection begins while they are suspended, however often the thread asks */
	if (room == 0 && il2x_gc_suspended) room = IL2X_GC_POOL_SLICE;
	if (il2x_gc_thread_count > 1 && room > IL2X_GC_POOL_SLICE) room = IL2X_GC_POOL_SLICE;
#endif
	thread->pool_allowance = room;
}

/*
 * Under the heap lock, by the thread itself or while it is stopped: the thread has no block afterwards,
 * and all it has taken is counted. A block a thread has is never full, so each has a cell to hand out
 * and goes to the head of the list of its class.
 */
static void il2x_gc_pool_give_back(il2x_gc_thread* thread)
{
	size_t cls;
	il2x_gc_pool_flush(thread);
	thread->pool_allowance = 0;
	for (cls = 0; cls != IL2X_GC_CELL_CLASSES; ++cls)
	{
		il2x_gc_block* block = thread->pool[cls];
		if (block == 0) continue;
		thread->pool[cls] = 0;
		il2x_gc_block_link(&il2x_gc_cell_blocks[cls], block);
	}
}

/* Under the heap lock, by a thread that ends: its record is freed next. */
static void il2x_gc_pool_leave(il2x_gc_thread* thread)
{
#if defined(IL2X_GC_NEG_POOL_DETACH)
	/* Negative control: the blocks of the thread stay out of the lists, with the cells they have left. GcThreadPools must fail. */
	il2x_gc_pool_flush(thread);
#else
	il2x_gc_pool_give_back(thread);
#endif
}

/* At the beginning of a collection, under the heap lock, when the other threads have stopped. */
static void il2x_gc_pools_take_back(void)
{
	il2x_gc_thread* thread;
	for (thread = il2x_gc_threads; thread != 0; thread = thread->next)
	{
#if defined(IL2X_GC_NEG_POOL_COUNTS)
		/* Negative control: what the threads have taken since they last told is forgotten. The tests must fail. */
		thread->pool_bytes = 0;
		thread->pool_count = 0;
#endif
#if defined(IL2X_GC_NEG_POOL_KEPT)
		/* Negative control: the threads keep their blocks through the collection. The tests must fail. */
		il2x_gc_pool_flush(thread);
		thread->pool_allowance = 0;
#else
		il2x_gc_pool_give_back(thread);
#endif
	}
}

#if defined(IL2X_GC_STRESS)
static void il2x_gc_diag_quarantine(il2x_gc_object* object);
#endif

/*
 * The sweep of the small objects, under the heap lock: a cell that is taken and not marked held an
 * object that is dead, and it is not taken from here on. The bits say all of it; no cell is read or
 * written, and a block with no mark goes to the pool as it is. Every mark is clear afterwards.
 * A stress build goes to each dead cell as well, to poison the object and keep it in quarantine.
 */
static void il2x_gc_cells_sweep(void)
{
	il2x_gc_chunk* chunk;
	for (chunk = il2x_gc_chunks; chunk != 0; chunk = chunk->next)
	{
		il2x_u32 i;
		for (i = 0; i != chunk->cut; ++i)
		{
			il2x_gc_block* block = IL2X_GC_CHUNK_BLOCK(chunk, i);
			il2x_u32 words;
			il2x_u32 word;
			il2x_u32 dead = 0;
			if (block->cell == 0) continue;
			words = (block->count + 31u) >> 5;
			for (word = 0; word != words; ++word)
			{
				il2x_u32 marks = block->marks[word];
				il2x_u32 gone = block->taken[word] & ~marks;
				il2x_u32 stays = marks;
#if defined(IL2X_GC_NEG_TAKEN_BITS)
				/* Negative control: every eighth cell stays taken when its object has died. GcCells must fail. */
				stays |= gone & 0x80808080u;
#endif
				dead += il2x_gc_bits_count(gone & ~stays);
#if defined(IL2X_GC_STRESS)
				while (gone != 0)
				{
					il2x_u32 bit = gone & (0u - gone);
					il2x_gc_object* object = (il2x_gc_object*)(block->cells + IL2X_GC_SMALL_FRONT + ((size_t)word * 32u + il2x_gc_bits_count(bit - 1u)) * block->cell);
					gone ^= bit;
					/* poisoned and in quarantine: never handed out again, so that a use after the death shows the pattern */
					il2x_gc_diag_quarantine(object);
					object->flags |= IL2X_GC_CELL_FREE;
				}
#endif
				block->taken[word] = stays;
				block->marks[word] = 0;
			}
			if (dead == 0) continue;
			il2x_gc_allocated -= (size_t)dead * IL2X_GC_CELL_HOLDS(block->cell);
			il2x_gc_small_count -= dead;
			block->live -= dead;
#if !defined(IL2X_GC_STRESS)
			{
				size_t cls = block->cell >> 4;
				block->cursor = 0;
#if defined(IL2X_GC_NEG_BLOCK_GIVE_BACK)
				/* Negative control: a block goes to the pool while one of its objects is alive. GcCells must fail. */
				if (block->live == 1) block->live = 0;
#endif
				if (block->live == 0)
				{
					if (block->listed) il2x_gc_block_unlink(&il2x_gc_cell_blocks[cls], block);
					il2x_gc_block_to_pool(block);
				}
				else if (!block->listed)
				{
					il2x_gc_block_link(&il2x_gc_cell_blocks[cls], block);
				}
			}
#endif
		}
	}
}

#if defined(IL2X_GC_STRESS) || defined(IL2X_GC_TEST_DIRECTORY_OOM)
static il2x_gc_object* il2x_gc_find_object(void* pointer);

static void il2x_gc_cells_selfcheck_failed(const char* what)
{
	fprintf(stderr, "PortableGC selfcheck: %s\n", what);
	fflush(stderr);
	abort();
}

/*
 * Before each mark of a stress build, with the other threads stopped: the bits and the cells agree. A
 * cell that is taken was handed out, has the header of a small object that fits it, and each of its
 * addresses leads to that object; no mark is left. This is what the sweep of a build without stress
 * takes from the bits without looking at a cell. For one block each time, in turn, the cells that were
 * handed out and are not taken are read as well: each holds an object of the quarantine, no address
 * leads to it, and its poison is whole. A stress build collects at every allocation and never hands a
 * dead cell out again, so to read all the dead each time would take longer with every object that dies.
 *
 * The part about the cells that are taken also runs in a build without stress that has the functions
 * for the tests (IL2X_GC_TEST_DIRECTORY_OOM: GcCells, GcPageTableGrowth, GcDirectoryOutOfMemory). There
 * a small object has the short header alone, which a stress build never has, so this is where a field
 * read at the wrong place is found: the size in the flags has to be the one that puts the object into
 * the class of its cell, and the first and the last byte of the cell's object have to lead to it.
 */
static void il2x_gc_cells_selfcheck(void)
{
	il2x_gc_chunk* chunk;
	il2x_gc_thread* thread;
	size_t number = 0;
	size_t objects = 0;
#if defined(IL2X_GC_STRESS)
	size_t turn = il2x_gc_block_count != 0 ? (size_t)(il2x_gc_collect_serial % il2x_gc_block_count) : 0;
#endif
	/* the collection has taken the blocks of the threads back, and has counted what they took (il2x_gc_pools_take_back) */
	for (thread = il2x_gc_threads; thread != 0; thread = thread->next)
	{
		size_t cls;
		if (thread->pool_bytes != 0 || thread->pool_count != 0)
			il2x_gc_cells_selfcheck_failed("a thread has taken small objects the heap has not counted, and a collection runs");
		for (cls = 0; cls != IL2X_GC_CELL_CLASSES; ++cls)
		{
			if (thread->pool[cls] != 0) il2x_gc_cells_selfcheck_failed("a thread has a block of cells of its own while a collection runs");
		}
	}
	for (chunk = il2x_gc_chunks; chunk != 0; chunk = chunk->next)
	{
		il2x_u32 i;
		for (i = 0; i != chunk->cut; ++i, ++number)
		{
			il2x_gc_block* block = IL2X_GC_CHUNK_BLOCK(chunk, i);
			il2x_u32 word;
			il2x_u32 index;
			il2x_u32 held = 0;
			if (block->cell == 0) continue;
			/* no thread has a block now, so one with a cell to hand out is in the list of its class and a full one is not */
			if ((block->listed != 0) == (IL2X_GC_BLOCK_FULL(block) ? 1 : 0))
				il2x_gc_cells_selfcheck_failed(block->listed != 0 ? "a block that is full is in the list of its class" : "a block with a cell to hand out is in no list, and no thread has it");
			for (word = 0; word != IL2X_GC_BLOCK_BIT_WORDS; ++word)
			{
				il2x_u32 taken = block->taken[word];
				if (block->marks[word] != 0) il2x_gc_cells_selfcheck_failed("a mark of a cell was left by the collection before");
				while (taken != 0)
				{
					il2x_u32 bit = taken & (0u - taken);
					il2x_gc_object* object;
					il2x_u8* payload;
					taken ^= bit;
					held += 1;
					index = word * 32u + il2x_gc_bits_count(bit - 1u);
#if defined(IL2X_GC_STRESS)
					if (index >= block->cursor) il2x_gc_cells_selfcheck_failed("a cell that was never handed out counts as holding an object");
#else
					if (index >= block->count) il2x_gc_cells_selfcheck_failed("a cell behind the last one counts as holding an object");
#endif
					object = (il2x_gc_object*)(block->cells + IL2X_GC_SMALL_FRONT + (size_t)index * block->cell);
					payload = (il2x_u8*)il2x_gc_payload(object);
					/* the size is the one of an object of this class: with header and pad it fills the cell to less than 16 bytes */
					if ((object->flags & (IL2X_GC_SMALL | IL2X_GC_CELL_FREE)) != IL2X_GC_SMALL
						|| il2x_gc_size(object) == 0
						|| ((IL2X_GC_SMALL_FRONT + IL2X_GC_OBJECT_SIZE + il2x_gc_size(object) + IL2X_GC_ALLOC_PAD + 15) & ~(size_t)15) != block->cell)
						il2x_gc_cells_selfcheck_failed("a cell that counts as holding an object has no header of one");
					/* every address of a cell leads to its object: the first and the last byte, and what lies between */
					if (il2x_gc_find_object((il2x_u8*)object - IL2X_GC_SMALL_FRONT) != object || il2x_gc_find_object(payload) != object
						|| il2x_gc_find_object(payload + il2x_gc_size(object) + IL2X_GC_ALLOC_PAD - 1) != object)
						il2x_gc_cells_selfcheck_failed("the blocks of cells do not name an object that lies in one");
#if defined(IL2X_GC_STRESS)
					/* a stress build has the size a second time, in the part in front */
					if (IL2X_GC_LONG(object)->size != IL2X_GC_SMALL_SIZE(object))
						il2x_gc_cells_selfcheck_failed("the two sizes of a small object differ");
					IL2X_GC_LONG(object)->hint_stack_slot = 0;
#endif
				}
			}
			/* counted in the walk above, which a stress build makes at every allocation: nothing more is read for it */
			if (held != block->live) il2x_gc_cells_selfcheck_failed("a block does not hold as many objects as it has counted");
			objects += held;
#if defined(IL2X_GC_STRESS)
			if (number != turn) continue;
			for (index = 0; index != block->cursor; ++index)
			{
				il2x_gc_object* object = (il2x_gc_object*)(block->cells + IL2X_GC_SMALL_FRONT + (size_t)index * block->cell);
				il2x_u8* payload = (il2x_u8*)il2x_gc_payload(object);
				size_t at;
				if (((block->taken[index >> 5] >> (index & 31)) & 1u) != 0) continue;
				if ((object->flags & (IL2X_GC_SMALL | IL2X_GC_CELL_FREE)) != (IL2X_GC_SMALL | IL2X_GC_CELL_FREE))
					il2x_gc_cells_selfcheck_failed("a cell that holds no object is not one of the quarantine");
				if (il2x_gc_find_object(payload) != 0)
					il2x_gc_cells_selfcheck_failed("an address in a dead cell leads to an object");
				for (at = 0; at != il2x_gc_size(object); ++at)
				{
					if (payload[at] != (il2x_u8)IL2X_GC_POISON_BYTE)
						il2x_gc_cells_selfcheck_failed("a dead object in a cell is not poisoned: something wrote to it after it died");
				}
			}
#endif
		}
	}
	if (objects != il2x_gc_small_count) il2x_gc_cells_selfcheck_failed("the blocks do not hold as many small objects as the heap has counted");
	(void)number;
}
#endif

#if defined(IL2X_GC_STRESS)
/* Takes back the marks il2x_gc_diag_conservative_report has set for its report (flag 0x100). */
static void il2x_gc_cells_diag_unmark(void)
{
	il2x_gc_chunk* chunk;
	for (chunk = il2x_gc_chunks; chunk != 0; chunk = chunk->next)
	{
		il2x_u32 i;
		for (i = 0; i != chunk->cut; ++i)
		{
			il2x_gc_block* block = IL2X_GC_CHUNK_BLOCK(chunk, i);
			il2x_u32 word;
			if (block->cell == 0) continue;
			for (word = 0; word != IL2X_GC_BLOCK_BIT_WORDS; ++word)
			{
				il2x_u32 marks = block->marks[word];
				while (marks != 0)
				{
					il2x_u32 bit = marks & (0u - marks);
					il2x_gc_object* object = (il2x_gc_object*)(block->cells + IL2X_GC_SMALL_FRONT + ((size_t)word * 32u + il2x_gc_bits_count(bit - 1u)) * block->cell);
					marks ^= bit;
					if ((object->flags & 0x100u) == 0) continue;
					object->flags &= ~0x100u;
					block->marks[word] &= ~bit;
				}
			}
		}
	}
}
#endif

#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
/*
 * For the test GcCells: how many blocks of cells have been cut, those of the pool included. With refuse no
 * new chunk is asked for, as if the C library had no memory left, until an allocation has failed because
 * of it or 0 is passed.
 */
int il2x_gc_test_cell_blocks(int refuse);
int il2x_gc_test_cell_blocks(int refuse)
{
	il2x_gc_test_blocks_refused = refuse;
	return (int)il2x_gc_block_count;
}

/* How many of the blocks are in the pool: they belong to no class and hold nothing. */
int il2x_gc_test_cell_pool(void);
int il2x_gc_test_cell_pool(void)
{
	il2x_gc_block* block;
	int count = 0;
	IL2X_GC_HEAP_LOCK();
	for (block = il2x_gc_block_pool; block != 0; block = block->next) count += 1;
	IL2X_GC_HEAP_UNLOCK();
	return count;
}

/* Whether a block whose objects are dead goes to the pool and an empty chunk back to the C library: not in a stress build. */
int il2x_gc_test_gives_back(void);
int il2x_gc_test_gives_back(void)
{
#if defined(IL2X_GC_STRESS)
	return 0;
#else
	return 1;
#endif
}

/* How many chunks the blocks are cut from. */
int il2x_gc_test_cell_chunks(void);
int il2x_gc_test_cell_chunks(void)
{
	return (int)il2x_gc_chunk_count;
}

/* Whether the stacks are read word by word, so that an address one past the end of an object keeps it. */
int il2x_gc_test_scans_stacks(void);
int il2x_gc_test_scans_stacks(void)
{
#if defined(IL2X_GC_CONSERVATIVE)
	return 1;
#else
	return 0;
#endif
}

static il2x_gc_object* il2x_gc_find_object(void* pointer);

/*
 * What the collector makes of an address: 0 nothing, 1 an address in a block of cells that belongs to no
 * object, 2 a small object, 3 a large object. With the heap lock, as every lookup.
 */
int il2x_gc_test_address(void* address);
int il2x_gc_test_address(void* address)
{
	il2x_gc_object* object = 0;
	int answer;
	IL2X_GC_HEAP_LOCK();
	if (il2x_gc_cell_find(address, &object)) answer = object != 0 ? 2 : 1;
	else answer = il2x_gc_find_object(address) != 0 ? 3 : 0;
	IL2X_GC_HEAP_UNLOCK();
	return answer;
}
#endif
#if !defined(IL2X_GC_NEG_DIRECTORY_OOM)
/* Takes the object out of the pages from its first one up to end, where it is in them. */
static void il2x_gc_page_take_back(il2x_gc_object* object, il2x_u8* end)
{
	il2x_u8* page;
	for (page = (il2x_u8*)il2x_gc_page_key(object); page < end; page += IL2X_GC_PAGE_SIZE)
	{
		il2x_gc_page* entry = il2x_gc_pages[il2x_gc_page_hash(page)];
		il2x_gc_page_ref** link;
		while (entry != 0 && entry->key != (void*)page) entry = entry->next;
		if (entry == 0) continue;
		for (link = &entry->refs; *link != 0; link = &(*link)->next)
		{
			il2x_gc_page_ref* ref = *link;
			if (ref->object != object) continue;
			*link = ref->next;
			ref->next = il2x_gc_ref_free;
			il2x_gc_ref_free = ref;
			break;
		}
	}
}
#endif

/*
 * Lists the object under every page it lies on, and returns whether it did. When a node cannot be had
 * the object is under none of them afterwards. The caller must not keep such an object: the collector
 * finds an object only here (il2x_gc_find_object), so it would never mark it and would free it while
 * the program uses it.
 */
static int il2x_gc_page_add(il2x_gc_object* object, int fresh)
{
	/* from the first byte of its memory, which is the part in front of a large object */
	il2x_u8* start = (il2x_u8*)IL2X_GC_LONG(object);
	/* Include trailing alloc pad so one-past-end payload pointers still resolve (conservative). */
	il2x_u8* end = (il2x_u8*)il2x_gc_payload(object) + il2x_gc_size(object) + IL2X_GC_ALLOC_PAD;
	il2x_u8* page;
	int listed = 1;

	for (page = (il2x_u8*)il2x_gc_page_key(start); page < end; page += IL2X_GC_PAGE_SIZE)
	{
		size_t bucket = il2x_gc_page_hash(page);
		il2x_gc_page* entry = il2x_gc_pages[bucket];
		il2x_gc_page_ref* ref;
		while (entry != 0 && entry->key != (void*)page) entry = entry->next;
		if (entry == 0)
		{
			entry = il2x_gc_page_acquire(fresh);
			if (entry == 0)
			{
				listed = 0;
				continue;
			}
			entry->key = page;
			entry->refs = 0;
			entry->next = il2x_gc_pages[bucket];
			il2x_gc_pages[bucket] = entry;
			il2x_gc_page_count += 1;
		}
		ref = il2x_gc_ref_acquire(fresh);
		if (ref == 0)
		{
			listed = 0;
			continue;
		}
		ref->object = object;
		ref->next = entry->refs;
		entry->refs = ref;
	}
#if defined(IL2X_GC_NEG_DIRECTORY_OOM)
	/* Negative control: the object is kept as it is, under fewer pages than it lies on. */
	(void)listed;
	return 1;
#else
	if (listed) return 1;
	il2x_gc_page_take_back(object, end);
	return 0;
#endif
}

#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
/* After an allocation has failed for want of a node: no page may still name its object. */
static void il2x_gc_test_directory_unlisted(il2x_gc_object* object)
{
	size_t bucket;
	for (bucket = 0; bucket != il2x_gc_page_buckets; ++bucket)
	{
		il2x_gc_page* entry;
		for (entry = il2x_gc_pages[bucket]; entry != 0; entry = entry->next)
		{
			il2x_gc_page_ref* ref;
			for (ref = entry->refs; ref != 0; ref = ref->next)
			{
				if (ref->object != object) continue;
				fprintf(stderr, "PortableGC selfcheck: the page directory names an object whose allocation failed\n");
				fflush(stderr);
				abort();
			}
		}
	}
}
#endif

/* The large object the address belongs to, or 0: what the page directory says. */
static il2x_gc_object* il2x_gc_find_large(void* pointer)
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
		/* Half-open [its memory, payload+size+pad): address equal to logical end hits the pad word. */
		il2x_u8* end = (il2x_u8*)il2x_gc_payload(object) + il2x_gc_size(object) + IL2X_GC_ALLOC_PAD;
		if (p >= (il2x_u8*)IL2X_GC_LONG(object) && p < end) return object;
	}
	return 0;
}

static il2x_gc_object* il2x_gc_find_object(void* pointer)
{
	il2x_gc_object* small;
	if (pointer == 0) return 0;
	if (il2x_gc_cell_find(pointer, &small)) return small;
	return il2x_gc_find_large(pointer);
}

/*
 * The table of object starts: every object of il2x_gc_all by its own address, found in one or two reads.
 * A reference in an object names the start of an object, so the mark asks here first and asks the page
 * directory only for what it does not find here (il2x_gc_mark_reference); a word of a stack, which may
 * point into an object or be no address at all, goes to the directory as before.
 *
 * The table lives for one collection. The walk that clears the marks fills it, from the list of all
 * objects, and the sweep ends it: nothing is done for it when an object is created or dies (a table kept
 * up to date all the time cost every allocation about 10 ns, a fifth of a small object in a small heap),
 * and it cannot differ from the list. Its room is made before the walk, where the C library may still be
 * called (see il2x_gc_collect_world), and kept for the next collection; it never shrinks. A collection
 * that gets no room, or that expects to keep less than a quarter of the objects, as the collection before
 * it did, goes without the table: every lookup is then answered by the directory, as right and only
 * slower. To fill a table with every object is more work than it saves when nearly all of them are dead
 * (GcMutatorBench, 7000 collections of a small heap: 9 % more time for the allocations with the table).
 *
 * Open addressing with linear probing, at most three quarters full.
 */
#define IL2X_GC_STARTS_LEAST 1024 /* a power of two, as every size of the table is */
static il2x_gc_object** il2x_gc_starts;
static size_t il2x_gc_start_capacity;  /* slots there is room for */
static size_t il2x_gc_start_slots;     /* slots of the table of the collection that runs; 0: it has none */
static size_t il2x_gc_object_count;    /* large objects of il2x_gc_all: the ones the table is for */
static size_t il2x_gc_marked;          /* large objects the collection that runs has marked: the ones that stay */
static size_t il2x_gc_kept_before;     /* il2x_gc_marked of the collection before */

#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
static int il2x_gc_test_start_table_refused;
static size_t il2x_gc_test_start_table_last;
#endif

static size_t il2x_gc_start_slot(il2x_gc_object* object, size_t slots)
{
	il2x_native_uint value = (il2x_native_uint)(il2x_u8*)object >> 4;
	value ^= value >> 15;
	value *= (il2x_native_uint)0x9E3779B1u;
	value ^= value >> 13;
	return (size_t)(value & (il2x_native_uint)(slots - 1));
}

/* The object whose payload begins at this address, or 0 when the table knows none. */
static il2x_gc_object* il2x_gc_start_find(void* payload)
{
	il2x_gc_object* wanted = (il2x_gc_object*)((il2x_u8*)payload - IL2X_GC_OBJECT_SIZE);
	size_t mask = il2x_gc_start_slots - 1;
	size_t slot = il2x_gc_start_slot(wanted, il2x_gc_start_slots);
	for (;;)
	{
		il2x_gc_object* object = il2x_gc_starts[slot];
		if (object == wanted) return object;
		if (object == 0) return 0;
		slot = (slot + 1) & mask;
	}
}

static void il2x_gc_start_put(il2x_gc_object* object)
{
	size_t mask = il2x_gc_start_slots - 1;
	size_t slot = il2x_gc_start_slot(object, il2x_gc_start_slots);
#if defined(IL2X_GC_NEG_START_TABLE)
	/* Negative control: the table does not get every object. GcPageTableGrowth must fail. */
	if ((slot & 7) == 0) return;
#endif
	while (il2x_gc_starts[slot] != 0) slot = (slot + 1) & mask;
	il2x_gc_starts[slot] = object;
}

/*
 * Before the walk that clears the marks, under the heap lock, while the C library may be called: an empty
 * table for the objects there are, or none (il2x_gc_start_slots 0). The walk fills it.
 */
static void il2x_gc_starts_begin(int always)
{
	size_t slots = IL2X_GC_STARTS_LEAST;
	il2x_gc_start_slots = 0;
	if (!always && il2x_gc_kept_before < il2x_gc_object_count / 4) return;
	while (slots / 4 * 3 < il2x_gc_object_count)
	{
		if (slots > ((size_t)-1) / sizeof(il2x_gc_object*) / 2) return;
		slots *= 2;
	}
	if (slots > il2x_gc_start_capacity)
	{
		il2x_gc_object** table;
#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
		if (il2x_gc_test_start_table_refused) return;
#endif
		IL2X_GC_C_HEAP_CALL("il2x_gc_starts_begin");
		/* nothing of the old table is needed: a new one in its place, and the old one stays when there is no memory */
		table = (il2x_gc_object**)malloc(slots * sizeof(il2x_gc_object*));
		if (table == 0) return;
		free(il2x_gc_starts);
		il2x_gc_starts = table;
		il2x_gc_start_capacity = slots;
	}
	memset(il2x_gc_starts, 0, slots * sizeof(il2x_gc_object*));
	il2x_gc_start_slots = slots;
}

#if defined(IL2X_GC_STRESS) || defined(IL2X_GC_TEST_DIRECTORY_OOM)
/* Whether the table of the collection that runs names every object of il2x_gc_all. */
static int il2x_gc_starts_are_right(void)
{
	il2x_gc_object* object;
	size_t count = 0;
	for (object = il2x_gc_all; object != 0; object = IL2X_GC_LONG(object)->next_all)
	{
		if ((object->flags & IL2X_GC_SMALL) != 0) continue;
		if (il2x_gc_start_find(il2x_gc_payload(object)) != object) return 0;
		count += 1;
	}
	return count == il2x_gc_object_count;
}
#endif

#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
/*
 * For the test GcPageTableGrowth: how many slots the table of object starts had in the last collection, 0
 * when that collection went without it. With refuse the table gets no memory to grow, as if the C library
 * had none left, until it is 0 again.
 */
int il2x_gc_test_start_table_slots(int refuse);
int il2x_gc_test_start_table_slots(int refuse)
{
	il2x_gc_test_start_table_refused = refuse;
	return (int)il2x_gc_test_start_table_last;
}

/* Fills a table as a collection does and returns 1 when it names every object, 0 when not, -1 when there is no room for it. */
int il2x_gc_test_start_table_right(void);
int il2x_gc_test_start_table_right(void)
{
	il2x_gc_object* object;
	int right = -1;
	IL2X_GC_HEAP_LOCK();
	il2x_gc_starts_begin(1);
	if (il2x_gc_start_slots != 0)
	{
		for (object = il2x_gc_all; object != 0; object = IL2X_GC_LONG(object)->next_all)
		{
			if ((object->flags & IL2X_GC_SMALL) == 0) il2x_gc_start_put(object);
		}
		right = il2x_gc_starts_are_right();
	}
	il2x_gc_start_slots = 0;
	IL2X_GC_HEAP_UNLOCK();
	return right;
}
#endif

static il2x_gc_object** il2x_gc_gray;
static size_t il2x_gc_gray_count;
static size_t il2x_gc_gray_capacity;
/*
 * How many objects the list has when a collection begins. The walk that clears the marks counts them
 * anyway; to count only those that can hold references made that walk about a third slower with msvc.
 */
static size_t il2x_gc_gray_wanted;

/*
 * Room for every object the mark can push (il2x_gc_gray_wanted), made before the mark begins: an object
 * is pushed once at most, when its mark is set. The mark runs while the
 * other threads are stopped and calls nothing of the C library that has a lock (see
 * il2x_gc_collect_world). Returns whether the room is there.
 */
static int il2x_gc_gray_reserve(void)
{
	size_t capacity;
	il2x_gc_object** grown;
	if (il2x_gc_gray_wanted <= il2x_gc_gray_capacity) return 1;
	capacity = il2x_gc_gray_capacity == 0 ? 256 : il2x_gc_gray_capacity * 2;
	if (capacity < il2x_gc_gray_wanted) capacity = il2x_gc_gray_wanted;
	IL2X_GC_C_HEAP_CALL("il2x_gc_gray_reserve");
	grown = (il2x_gc_object**)realloc(il2x_gc_gray, capacity * sizeof(il2x_gc_object*));
	if (grown == 0) return 0;
	il2x_gc_gray = grown;
	il2x_gc_gray_capacity = capacity;
	return 1;
}

static void il2x_gc_gray_push(il2x_gc_object* object)
{
#if defined(IL2X_GC_NEG_HEAP_IN_STOP)
	/* Negative control: see il2x_gc_c_heap_call. */
	if (il2x_gc_gray_count == il2x_gc_gray_capacity)
	{
		il2x_gc_gray_wanted = il2x_gc_gray_count + 1;
		(void)il2x_gc_gray_reserve();
	}
#endif
	if (il2x_gc_gray_count == il2x_gc_gray_capacity)
	{
		/* more objects were pushed than il2x_gc_collect_world counted */
		fprintf(stderr, "PortableGC: the mark has no room for another object (%lu)\n", (unsigned long)il2x_gc_gray_capacity);
		fflush(stderr);
		abort();
	}
	il2x_gc_gray[il2x_gc_gray_count++] = object;
}

/* The bit of the mark of a small object, in the record of its block. */
static il2x_u32* il2x_gc_mark_word(il2x_gc_object* object, il2x_u32* bit)
{
	il2x_gc_block* block = il2x_gc_block_find(object);
	size_t index = (size_t)((((il2x_u32)((il2x_u8*)object - block->cells) >> 4) * block->shares) >> 20);
	*bit = (il2x_u32)1 << (index & 31);
	return &block->marks[index >> 5];
}

/* Whether the collection that runs has marked the object: a large one in its header, a small one in the bits of its block. */
static int il2x_gc_is_marked(il2x_gc_object* object)
{
	if ((object->flags & IL2X_GC_SMALL) != 0)
	{
		il2x_u32 bit;
		il2x_u32* word = il2x_gc_mark_word(object, &bit);
		return (*word & bit) != 0;
	}
	return (object->flags & IL2X_GC_MARK) != 0;
}

/* Marks the object, and returns whether it was not marked before. */
static int il2x_gc_mark_set(il2x_gc_object* object)
{
	if ((object->flags & IL2X_GC_SMALL) != 0)
	{
		il2x_u32 bit;
		il2x_u32* word = il2x_gc_mark_word(object, &bit);
		if ((*word & bit) != 0) return 0;
		*word |= bit;
		return 1;
	}
	if ((object->flags & IL2X_GC_MARK) != 0) return 0;
	object->flags |= IL2X_GC_MARK;
	il2x_gc_marked += 1;
	return 1;
}

#if defined(IL2X_GC_STRESS)
/* For il2x_gc_diag_conservative_report: a mark that is taken back and does not count (il2x_gc_marked). */
static void il2x_gc_diag_mark(il2x_gc_object* object)
{
	if ((object->flags & IL2X_GC_SMALL) != 0) (void)il2x_gc_mark_set(object);
	else object->flags |= IL2X_GC_MARK;
}
#endif

/* Any object, or 0. */
static void il2x_gc_mark_found(il2x_gc_object* object)
{
	if (object == 0) return;
	if (!il2x_gc_mark_set(object)) return;
	if ((object->flags & IL2X_GC_KIND_MASK) == IL2X_GC_KIND_ATOMIC) return;
	il2x_gc_gray_push(object);
}

/*
 * The cell holds an object and the address lies in the cell: marks the object, unless the address lies
 * behind its end. An object that is marked already is not read at all.
 */
static void il2x_gc_mark_cell(il2x_gc_block* block, size_t at, il2x_u8* p)
{
	il2x_u32 bit = (il2x_u32)1 << (at & 31);
	il2x_u32* word = &block->marks[at >> 5];
	il2x_gc_object* object;
	if ((*word & bit) != 0) return;
	object = (il2x_gc_object*)(block->cells + IL2X_GC_SMALL_FRONT + at * block->cell);
	if (p >= (il2x_u8*)il2x_gc_payload(object) + il2x_gc_size(object) + IL2X_GC_ALLOC_PAD) return;
#if defined(IL2X_GC_NEG_MARK_BITS)
	/* Negative control: the object of every eighth cell is not marked. The tests must fail. */
	if ((at & 7) == 7) return;
#endif
	*word |= bit;
	if ((object->flags & IL2X_GC_KIND_MASK) != IL2X_GC_KIND_ATOMIC) il2x_gc_gray_push(object);
}

/* Any word: a reference, an address inside an object or one past its end, or no address at all. */
static void il2x_gc_mark_pointer(void* pointer)
{
	size_t at;
	il2x_gc_block* block;
	if (pointer == 0) return;
	block = il2x_gc_cell_locate(pointer, &at);
	if (block != 0)
	{
		if (at != IL2X_GC_NO_CELL) il2x_gc_mark_cell(block, at, (il2x_u8*)pointer);
		return;
	}
	il2x_gc_mark_found(il2x_gc_find_large(pointer));
}

/* What a reference in an object holds: nearly always the start of an object, which the table of starts knows. */
static void il2x_gc_mark_reference(void* pointer)
{
	il2x_gc_object* object = 0;
	size_t at;
	il2x_gc_block* block;
	if (pointer == 0) return;
	block = il2x_gc_cell_locate(pointer, &at);
	if (block != 0)
	{
		if (at != IL2X_GC_NO_CELL) il2x_gc_mark_cell(block, at, (il2x_u8*)pointer);
		return;
	}
	/* a large object, or none */
	if (il2x_gc_start_slots != 0) object = il2x_gc_start_find(pointer);
	if (object == 0) object = il2x_gc_find_large(pointer);
	il2x_gc_mark_found(object);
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
				il2x_gc_mark_reference(*(void**)(elements + (size_t)index * type->elementSize));
		}
		return;
	}

	for (i = 0; i != type->gc_ref_count; ++i)
		il2x_gc_mark_reference(*(void**)(base + type->gc_ref_offsets[i]));
}

static void il2x_gc_scan_ref_slots(il2x_u8* base, size_t size)
{
	il2x_u8* p;
	il2x_u8* end;
	if (base == 0 || size < sizeof(void*)) return;
	p = (il2x_u8*)(((size_t)base + (sizeof(void*) - 1)) & ~(sizeof(void*) - 1));
	end = base + size;
	for (; p + sizeof(void*) <= end; p += sizeof(void*))
		il2x_gc_mark_reference(*(void**)p);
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
		il2x_gc_scan_ref_slots(base, il2x_gc_size(object));
		return;
	}

	if (kind == IL2X_GC_KIND_RAW)
	{
		for (i = 0; i != object->ref_count; ++i)
		{
			il2x_u32 offset = object->ref_offsets[i];
			if (offset + sizeof(void*) > il2x_gc_size(object)) continue;
			il2x_gc_mark_reference(*(void**)(base + offset));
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

#if defined(IL2X_GC_CONSERVATIVE)
/* Mark from aligned words in [start, end) — interiors / one-past-end resolve via the page directory. */
static void il2x_gc_mark_conservative_words(void* start, void* end)
{
	il2x_u8* p;
	il2x_u8* stop;
	if (start == 0 || end == 0) return;
	if ((il2x_u8*)start > (il2x_u8*)end)
	{
		void* tmp = start;
		start = end;
		end = tmp;
	}
	p = (il2x_u8*)(((size_t)start + (sizeof(void*) - 1)) & ~(sizeof(void*) - 1));
	stop = (il2x_u8*)end;
	for (; p + sizeof(void*) <= stop; p += sizeof(void*))
		il2x_gc_mark_pointer(*(void**)p);
}

IL2X_GC_STOP_FRAME
static void il2x_gc_mark_thread_conservative(il2x_gc_thread* thread)
{
	void* sp;
	void* hi;
	volatile char frame = 0;
	if (thread == 0) return;
	sp = thread->parked_sp;
	hi = thread->stack_hi;
	if (sp == 0 && thread == il2x_gc_self)
	{
		il2x_gc_park_capture(thread, &frame);
		sp = thread->parked_sp;
		hi = thread->stack_hi;
	}
	if (sp != 0 && hi != 0 && (il2x_u8*)sp < (il2x_u8*)hi)
		il2x_gc_mark_conservative_words(sp, hi);
	else if (sp != 0)
	{
		fprintf(stderr, "PortableGC: parked SP %p is not below stack end %p; refusing to guess the scan range\n", sp, hi);
		fflush(stderr);
		abort();
	}
#if defined(IL2X_GC_NATIVE_CAPTURE)
	if (thread->parked_native)
	{
		/* it left for native code: its registers as they were, and nothing of an older stop */
#if !defined(IL2X_GC_NEG_NATIVE_REGISTERS)
		il2x_gc_mark_conservative_words((void*)thread->parked_registers, (void*)(thread->parked_registers + IL2X_GC_NATIVE_REGISTERS));
#endif
	}
	else
#endif
	{
		il2x_gc_mark_conservative_words((void*)&thread->parked_jmp,
			(il2x_u8*)&thread->parked_jmp + sizeof(thread->parked_jmp));
#if !defined(IL2X_GC_NEG_NO_PARK_KEPT)
		/* Negative control: without these ComWrappersObjects under stress loses an object that only a register holds across a native call (NaCl). */
		il2x_gc_mark_conservative_words((void*)thread->parked_kept, (void*)(thread->parked_kept + thread->parked_kept_count));
#endif
	}
#if defined(IL2X_THREADS) && !defined(IL2X_GC_NEG_NO_PARK_KEPT)
	{
		unsigned i;
		for (i = 0; i < thread->outer_count; i++)
		{
			il2x_gc_parked* outer = &thread->outer[i];
#if defined(IL2X_GC_NATIVE_CAPTURE)
			if (outer->native)
			{
#if !defined(IL2X_GC_NEG_NATIVE_REGISTERS)
				il2x_gc_mark_conservative_words((void*)outer->registers, (void*)(outer->registers + IL2X_GC_NATIVE_REGISTERS));
#endif
				continue;
			}
#endif
			il2x_gc_mark_conservative_words((void*)&outer->jmp, (il2x_u8*)&outer->jmp + sizeof(outer->jmp));
			il2x_gc_mark_conservative_words((void*)outer->kept, (void*)(outer->kept + outer->kept_count));
		}
	}
#endif
}
#endif

static void il2x_gc_mark_roots(void)
{
	il2x_gc_thread* thread;
	il2x_gc_root_range* range;

	for (thread = il2x_gc_threads; thread != 0; thread = thread->next)
	{
		unsigned r;
#if defined(IL2X_GC_STRESS) && !defined(IL2X_GC_CONSERVATIVE)
		il2x_gc_frame* snap_shadow = thread->shadow;
		il2x_u32 snap_state = thread->state;
		unsigned snap_blocking_depth = thread->blocking_depth;
		/* Snapshot chain metadata so mid-walk count/slots/previous flips are visible even if top stays put. */
		enum { IL2X_GC_MARK_SNAP_MAX = 64 };
		il2x_gc_frame* snap_frames[IL2X_GC_MARK_SNAP_MAX];
		il2x_u32 snap_counts[IL2X_GC_MARK_SNAP_MAX];
		void** snap_slots[IL2X_GC_MARK_SNAP_MAX];
		il2x_gc_frame* snap_prevs[IL2X_GC_MARK_SNAP_MAX];
		unsigned snap_n = 0;
		{
			il2x_gc_frame* s;
			for (s = thread->shadow; s != 0 && snap_n < IL2X_GC_MARK_SNAP_MAX; s = s->previous)
			{
				snap_frames[snap_n] = s;
				snap_counts[snap_n] = s->count;
				snap_slots[snap_n] = s->slots;
				snap_prevs[snap_n] = s->previous;
				snap_n += 1u;
			}
		}
#endif
		il2x_gc_mark_pointer(thread->retained);
		il2x_gc_mark_pointer(thread->thrown);
		il2x_gc_mark_pointer(thread->blocking_root);
		for (r = 0; r != thread->retain_count; ++r)
			il2x_gc_mark_pointer(IL2X_GC_LOAD_PTR(&thread->retain_stack[r]));
#if defined(IL2X_GC_CONSERVATIVE)
		il2x_gc_mark_thread_conservative(thread);
#else
		{
			il2x_gc_frame* frame;
			il2x_gc_frame* toward_top = 0; /* previous node in the walk (closer to shadow top) */
			for (frame = thread->shadow; frame != 0; toward_top = frame, frame = frame->previous)
			{
				il2x_gc_frame* previous = frame->previous;
				il2x_u32 i;
#if defined(IL2X_GC_STRESS) && defined(_WIN32)
				{
					il2x_u8* frame_bytes = (il2x_u8*)frame;
					int frame_in_stack = 0;
					int stack_mapped = 0;
					int still_registered = 0;
					il2x_gc_thread* walk;
					unsigned long collector_id = 0;
					il2x_gc_memory_basic_information info;
					for (walk = il2x_gc_threads; walk != 0; walk = walk->next)
						if (walk == thread) { still_registered = 1; break; }
					if (thread->stack_lo != 0 && thread->stack_hi != 0
						&& frame_bytes >= (il2x_u8*)thread->stack_lo
						&& frame_bytes < (il2x_u8*)thread->stack_hi)
						frame_in_stack = 1;
					if (thread->stack_lo != 0
						&& VirtualQuery(thread->stack_lo, (void*)&info, sizeof(info)) != 0
						&& info.State == 0x1000u)
						stack_mapped = 1;
					else if (VirtualQuery(frame, (void*)&info, sizeof(info)) != 0 && info.State == 0x1000u)
						stack_mapped = 1;
#if defined(IL2X_THREADS)
					collector_id = il2x_gc_native_thread_id();
#endif
					/*
					 * Barrier-loop AVs: null frame->slots with nonzero count (fault at NULL+i*8).
					 * Older loops: page-aligned unmapped slots. Both are corrupt/stale frame
					 * metadata under a concurrent mutator (or a stopped thread still mutating).
					 */
					if (frame->count != 0 && frame->slots == 0)
					{
						fprintf(stderr,
							"PortableGC mark-null-slots: collector_tid=%lu owning_tid=%lu state=%s "
							"frame=%p count=%u slots=NULL typed_count=%u prev=%p next=%p shadow=%p "
							"blocking_depth=%u\n",
							collector_id,
							thread->native_id,
							il2x_gc_diag_state_name(thread->state),
							(void*)frame,
							(unsigned)frame->count,
							(unsigned)frame->typed_count,
							(void*)previous,
							(void*)toward_top,
							(void*)thread->shadow,
							thread->blocking_depth);
						fflush(stderr);
						abort();
					}
					if (frame->count != 0 && frame->slots != 0)
					{
						void* first = &frame->slots[0];
						void* last = &frame->slots[frame->count - 1];
						if (VirtualQuery(first, (void*)&info, sizeof(info)) == 0
							|| info.State != 0x1000u
							|| (info.Protect & 0xEEu) == 0
							|| VirtualQuery(last, (void*)&info, sizeof(info)) == 0
							|| info.State != 0x1000u)
						{
							fprintf(stderr,
								"PortableGC mark-slots-fault: collector_tid=%lu owning_tid=%lu state=%s registered=%d "
								"stack_mapped=%d stack=%p..%p frame=%p frame_in_stack=%d count=%u slots=%p "
								"index=0 typed_count=%u prev=%p next=%p shadow=%p\n",
								collector_id,
								thread->native_id,
								il2x_gc_diag_state_name(thread->state),
								still_registered,
								stack_mapped,
								thread->stack_lo,
								thread->stack_hi,
								(void*)frame,
								frame_in_stack,
								(unsigned)frame->count,
								(void*)frame->slots,
								(unsigned)frame->typed_count,
								(void*)previous,
								(void*)toward_top,
								(void*)thread->shadow);
							fflush(stderr);
#if defined(IL2X_GC_STRESS_LEAVE_RACE_HOOK)
							abort();
#else
							continue;
#endif
						}
					}
				}
#endif
				for (i = 0; i != frame->count; ++i)
				{
#if defined(IL2X_GC_STRESS) && defined(_WIN32) && defined(IL2X_THREADS)
					{
						il2x_gc_memory_basic_information info;
						void* slot = &frame->slots[i];
						if (VirtualQuery(slot, (void*)&info, sizeof(info)) == 0 || info.State != 0x1000u)
						{
							fprintf(stderr,
								"PortableGC mark-slots-fault: collector_tid=%lu owning_tid=%lu state=%s "
								"frame=%p count=%u slots=%p index=%u slot_addr=%p prev=%p next=%p "
								"shadow=%p stack=%p..%p\n",
								il2x_gc_native_thread_id(),
								thread->native_id,
								il2x_gc_diag_state_name(thread->state),
								(void*)frame,
								(unsigned)frame->count,
								(void*)frame->slots,
								(unsigned)i,
								slot,
								(void*)previous,
								(void*)toward_top,
								(void*)thread->shadow,
								thread->stack_lo,
								thread->stack_hi);
							fflush(stderr);
#if defined(IL2X_GC_STRESS_LEAVE_RACE_HOOK)
							abort();
#else
							break;
#endif
						}
					}
#endif
					il2x_gc_mark_pointer(IL2X_GC_LOAD_PTR(&frame->slots[i]));
				}
				for (i = 0; i != frame->typed_count; ++i)
				{
					il2x_gc_typed_root* typed = &frame->typed[i];
					il2x_u32 tr;
					if (typed->address == 0) continue;
					if (typed->type != 0)
					{
						il2x_gc_mark_refs_at((il2x_u8*)typed->address, typed->type);
						continue;
					}
					for (tr = 0; tr != typed->ref_count; ++tr)
						il2x_gc_mark_pointer(IL2X_GC_LOAD_PTR((il2x_u8*)typed->address + typed->ref_offsets[tr]));
				}
			}
		}
#endif /* !IL2X_GC_CONSERVATIVE — shadow frame walk */
#if defined(IL2X_GC_STRESS) && !defined(IL2X_GC_CONSERVATIVE)
		/*
		 * Mirror of mutator-while-stopped: frame top / frame metadata must not move under the
		 * walk, and a stopped thread must not become RUNNING mid-mark. BLOCKING→SAFEPOINT
		 * (and depth drop) during stop is the legal blocking_leave park path — not a root mutation.
		 */
		{
			int shadow_moved = (thread->shadow != snap_shadow);
			int became_running = (thread->state == IL2X_GC_STATE_RUNNING
				&& snap_state != IL2X_GC_STATE_RUNNING);
			int content_changed = 0;
			unsigned si;
#if defined(IL2X_THREADS)
			/*
			 * A thread that was told to run again just before this collection asked for its stop says
			 * that it runs, reads the request and stops again without touching a frame (the loop of
			 * il2x_gc_cooperate_after). Seen here in between, it is no thread that runs during the mark:
			 * that one stays running, or has moved its frames.
			 */
			if (became_running)
			{
				unsigned waits;
				for (waits = 0; waits != 1000u && *(volatile il2x_u32*)&thread->state == IL2X_GC_STATE_RUNNING; ++waits)
					il2x_gc_yield();
				became_running = *(volatile il2x_u32*)&thread->state == IL2X_GC_STATE_RUNNING;
			}
#endif
			for (si = 0; si != snap_n; ++si)
			{
				il2x_gc_frame* s = snap_frames[si];
				if (s->count != snap_counts[si]
					|| s->slots != snap_slots[si]
					|| s->previous != snap_prevs[si])
				{
					content_changed = 1;
					break;
				}
			}
			if (shadow_moved || became_running || content_changed)
			{
				fprintf(stderr,
					"PortableGC mark-roots-mutated: tid=%lu state_before=%s state_after=%s "
					"shadow_before=%p shadow_after=%p blocking_depth_before=%u after=%u "
					"shadow_moved=%d became_running=%d content_changed=%d snap_n=%u",
					thread->native_id,
					il2x_gc_diag_state_name(snap_state),
					il2x_gc_diag_state_name(thread->state),
					(void*)snap_shadow,
					(void*)thread->shadow,
					snap_blocking_depth,
					thread->blocking_depth,
					shadow_moved,
					became_running,
					content_changed,
					snap_n);
				if (content_changed && si < snap_n)
				{
					il2x_gc_frame* s = snap_frames[si];
					fprintf(stderr,
						" frame=%p count %u→%u slots %p→%p prev %p→%p",
						(void*)s,
						(unsigned)snap_counts[si],
						(unsigned)s->count,
						(void*)snap_slots[si],
						(void*)s->slots,
						(void*)snap_prevs[si],
						(void*)s->previous);
				}
				fprintf(stderr, "\n");
				fflush(stderr);
				abort();
			}
			(void)snap_blocking_depth;
		}
#endif
	}

	for (range = il2x_gc_roots; range != 0; range = range->next)
	{
		void** slot;
		for (slot = range->start; slot != range->end; ++slot)
			il2x_gc_mark_pointer(IL2X_GC_LOAD_PTR(slot));
	}
}

static int il2x_gc_retain_grow(il2x_gc_thread* self)
{
	unsigned next;
	void** grown;
	next = self->retain_capacity == 0 ? IL2X_GC_RETAIN_INITIAL : self->retain_capacity * 2u;
	if (next < self->retain_capacity) return 0; /* overflow */
	grown = (void**)realloc(self->retain_stack, (size_t)next * sizeof(void*));
	if (grown == 0) return 0;
	self->retain_stack = grown;
	self->retain_capacity = next;
	return 1;
}

static void il2x_gc_retain_set_count(il2x_gc_thread* self, unsigned count)
{
	self->retain_count = count;
	il2x_gc_tls_retain_count = count;
}

static void il2x_gc_retain_push(il2x_gc_thread* self, void* value)
{
	unsigned i;
	if (self == 0 || value == 0) return;
#if defined(IL2X_GC_STRESS)
	/* alloc_common calls this directly while holding the heap lock — must still be RUNNING. */
	if (self->state != IL2X_GC_STATE_RUNNING)
		il2x_gc_diag_require_running("retain_push");
#endif
	self->retained = value;
	for (i = 0; i != self->retain_count; ++i)
	{
		if (self->retain_stack[i] == value) return;
	}
	if (self->retain_count >= self->retain_capacity && !il2x_gc_retain_grow(self))
	{
		fprintf(stderr,
			"PortableGC: retain stack OOM (count=%u, high-water=%u) — aborting\n",
			self->retain_count,
			il2x_gc_retain_high_water);
		fflush(stderr);
		abort();
	}
	IL2X_GC_STORE_PTR(&self->retain_stack[self->retain_count], value);
	il2x_gc_retain_set_count(self, self->retain_count + 1);
	if (self->retain_count > il2x_gc_retain_high_water)
		il2x_gc_retain_high_water = self->retain_count;
}

static void il2x_gc_retain_remove(il2x_gc_thread* self, void* value)
{
	unsigned i;
	unsigned w;
	if (self == 0 || value == 0) return;
	if (self->retained == value) self->retained = 0;
	w = 0;
	for (i = 0; i != self->retain_count; ++i)
	{
		if (self->retain_stack[i] != value)
			self->retain_stack[w++] = self->retain_stack[i];
	}
	il2x_gc_retain_set_count(self, w);
	if (self->retained == 0 && self->retain_count != 0)
		self->retained = self->retain_stack[self->retain_count - 1];
}

IL2X_GC_NOINLINE
void il2x_gc_retain(void* value)
{
	if (il2x_gc_self == 0) il2x_gc_thread_attach();
#if defined(IL2X_GC_STRESS)
	il2x_gc_diag_require_running("retain");
#endif
	il2x_gc_retain_push(il2x_gc_self, value);
}

void il2x_gc_set_thrown(void* exception)
{
	if (il2x_gc_self == 0) il2x_gc_thread_attach();
#if defined(IL2X_GC_STRESS)
	il2x_gc_diag_require_running("set_thrown");
#endif
	if (il2x_gc_self != 0) il2x_gc_self->thrown = exception;
}

static void il2x_gc_pages_clear(void)
{
	size_t bucket;
	il2x_gc_page_count = 0;
	for (bucket = 0; bucket != il2x_gc_page_buckets; ++bucket)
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

/*
 * Under the heap lock. Without IL2X_GC_STRESS the other threads run again by now (see
 * il2x_gc_collect_world): the sweep gives the dead objects back to the C library, which it may not do
 * while they are stopped. Nothing they can do meets it: what it frees is unreachable, and the lists it
 * changes are changed under the heap lock only.
 */
static void il2x_gc_sweep(void)
{
	il2x_gc_object** link = &il2x_gc_all; /* the large objects */

	/* the table of object starts ends here: it names objects this loop frees */
	il2x_gc_start_slots = 0;
	il2x_gc_kept_before = il2x_gc_marked;
	/*
	 * The page directory is taken apart and built again out of its own nodes for the large objects that
	 * stay (to take the dead out one by one is a walk of a list for each of them). An object of a cell is
	 * in no page and not in this list: il2x_gc_cells_sweep.
	 */
	il2x_gc_pages_clear();
	while (*link != 0)
	{
		il2x_gc_object* object = *link;
		if ((object->flags & IL2X_GC_MARK) != 0)
		{
			object->flags &= ~IL2X_GC_MARK;
			link = &IL2X_GC_LONG(object)->next_all;
			if (il2x_gc_page_add(object, 0)) continue;
			/* cannot be: every object that stays had all its nodes, and they were just set free */
			fprintf(stderr, "PortableGC: the page directory has no node for an object that stays\n");
			fflush(stderr);
			abort();
		}
		else
		{
			*link = IL2X_GC_LONG(object)->next_all;
			il2x_gc_allocated -= il2x_gc_size(object);
			il2x_gc_object_count -= 1;
#if defined(IL2X_GC_STRESS)
			/* poisoned and in quarantine: never freed under stress, so that a use after the death shows the pattern */
			il2x_gc_diag_quarantine(object);
#else
			free(IL2X_GC_LONG(object));
#endif
		}
	}
	il2x_gc_cells_sweep();
	il2x_gc_chunks_give_back();
}

/* How long a collection waits for the other threads to stop before it gives up and reports it (a bug signal). */
#define IL2X_GC_STW_WAIT_MS 2000ul

static unsigned long il2x_gc_now_ms(void)
{
#if defined(_WIN32)
	return (unsigned long)GetTickCount();
#else
	return (unsigned long)time(0) * 1000ul;
#endif
}

#if defined(IL2X_GC_STRESS)
static void il2x_gc_stress_dump_threads(const char* why)
{
	il2x_gc_thread* stuck;
	fprintf(stderr, "PortableGC hang dump: %s collect=%lu alloc=%lu quarantine=%lu\n",
		why != 0 ? why : "?",
		(unsigned long)il2x_gc_collect_serial,
		(unsigned long)il2x_gc_alloc_serial,
		(unsigned long)il2x_gc_quarantine_count);
	for (stuck = il2x_gc_threads; stuck != 0; stuck = stuck->next)
	{
		fprintf(stderr, "  tid=%lu state=%s shadow=%p parked_sp=%p blocking_depth=%u%s\n",
			(unsigned long)stuck->native_id,
			il2x_gc_diag_state_name(stuck->state),
			(void*)stuck->shadow,
			stuck->parked_sp,
			(unsigned)stuck->blocking_depth,
			stuck == il2x_gc_self ? " (collector)" : "");
#if defined(IL2X_GC_HAS_STACK_SCAN)
		if (stuck->parked_frame_count != 0)
		{
			unsigned i;
			fprintf(stderr, "    parked frames:");
			for (i = 0; i < stuck->parked_frame_count && i < IL2X_GC_DIAG_FRAMES; ++i)
				fprintf(stderr, " %p", stuck->parked_frames[i]);
			fprintf(stderr, "\n");
		}
#endif
	}
	fflush(stderr);
}

/*
 * What the collector has to say while the other threads are stopped, and that does not end the program:
 * kept here and printed when they run again (il2x_gc_stop_messages_print). Written under the heap lock.
 * It is put together here and not by the printf family of the C library, which reads the locale, and
 * the locale has a lock like the streams have (see il2x_gc_collect_world). What does not fit is left out.
 */
#define IL2X_GC_STOP_MESSAGE_ROOM 1024
static char il2x_gc_stop_messages[IL2X_GC_STOP_MESSAGE_ROOM];
static size_t il2x_gc_stop_messages_length;

static void il2x_gc_stop_message_text(const char* text)
{
	while (*text != 0 && il2x_gc_stop_messages_length != IL2X_GC_STOP_MESSAGE_ROOM)
		il2x_gc_stop_messages[il2x_gc_stop_messages_length++] = *text++;
}

static void il2x_gc_stop_message_number(unsigned long value)
{
	char digits[24];
	unsigned count = 0;
	do
	{
		digits[count++] = (char)('0' + (int)(value % 10ul));
		value /= 10ul;
	} while (value != 0ul);
	while (count != 0 && il2x_gc_stop_messages_length != IL2X_GC_STOP_MESSAGE_ROOM)
		il2x_gc_stop_messages[il2x_gc_stop_messages_length++] = digits[--count];
}

/*
 * After the collection, without the heap lock. A function of its own, so that the copy does not lie in
 * the frame of il2x_gc_collect_world (see IL2X_GC_STOP_FRAME).
 */
#if defined(IL2X_GC_HAS_STACK_SCAN)
IL2X_GC_PARK_NOINLINE
#endif
static void il2x_gc_stop_messages_print(void)
{
	char text[IL2X_GC_STOP_MESSAGE_ROOM];
	size_t length;
	IL2X_GC_HEAP_LOCK();
	length = il2x_gc_stop_messages_length;
	memcpy(text, il2x_gc_stop_messages, length);
	il2x_gc_stop_messages_length = 0;
	IL2X_GC_HEAP_UNLOCK();
	if (length == 0) return;
	fwrite(text, 1, length, stderr);
	fflush(stderr);
}

/* Inside a collection, under the heap lock: the line is printed when the collection is over. */
static void il2x_gc_stress_progress(const char* where)
{
	unsigned long now = il2x_gc_now_ms();
	if (il2x_gc_collect_serial == 1ul
		|| (il2x_gc_collect_serial % 1000ul) == 0ul
		|| (now - il2x_gc_stress_last_progress_ms) >= 5000ul)
	{
		il2x_gc_stop_message_text("PortableGC stress progress: collect=");
		il2x_gc_stop_message_number((unsigned long)il2x_gc_collect_serial);
		il2x_gc_stop_message_text(" alloc=");
		il2x_gc_stop_message_number((unsigned long)il2x_gc_alloc_serial);
		il2x_gc_stop_message_text(" quarantine=");
		il2x_gc_stop_message_number((unsigned long)il2x_gc_quarantine_count);
		il2x_gc_stop_message_text(" where=");
		il2x_gc_stop_message_text(where != 0 ? where : "?");
		il2x_gc_stop_message_text(" elapsed_ms=");
		il2x_gc_stop_message_number(now);
		il2x_gc_stop_message_text("\n");
		il2x_gc_stress_last_progress_ms = now;
	}
}

static void il2x_gc_stress_check_hang(const char* where)
{
	unsigned long now = il2x_gc_now_ms();
	if (il2x_gc_stress_collect_begin_ms == 0ul) return;
	if ((now - il2x_gc_stress_collect_begin_ms) < IL2X_GC_STRESS_HANG_MS) return;
	il2x_gc_stress_dump_threads(where);
	fprintf(stderr, "PortableGC: single collection exceeded %lu ms — treating as hang\n",
		(unsigned long)IL2X_GC_STRESS_HANG_MS);
	fflush(stderr);
	abort();
}
#endif

#if defined(IL2X_GC_ENTRY_FRAME_CHECK)
/*
 * Hazard 3 (stress only): the stack end found at attach must lie above the thread's entry frame, or the
 * scan misses the outermost frames; and close to it, or the scan reads memory that is not this stack.
 * Above main / the thread start there are only C library frames and, for main, argv/environment.
 * Negative control: IL2X_GC_NEG_STACK_HI records an end below every caller frame and must abort here.
 */
#ifndef IL2X_GC_STACK_HI_MAX_ABOVE_ENTRY
#define IL2X_GC_STACK_HI_MAX_ABOVE_ENTRY ((size_t)4 * 1024 * 1024)
#endif
void il2x_gc_stress_check_entry_frame(const volatile void* entry_local)
{
	size_t local = (size_t)entry_local;
	size_t hi;
	if (il2x_gc_self == 0 || il2x_gc_self->stack_hi == 0)
	{
		fprintf(stderr, "PortableGC selfcheck: entry frame check on a thread with no stack end recorded\n");
		fflush(stderr);
		abort();
	}
	hi = (size_t)il2x_gc_self->stack_hi;
#if defined(IL2X_GC_STACK_HI_TRACE)
	fprintf(stderr, "PortableGC stack: entry local %p, stack end %p, distance %lu\n",
		(void*)local, (void*)hi, (unsigned long)(hi > local ? hi - local : 0u));
	fflush(stderr);
#endif
	if (!(hi > local && hi - local <= IL2X_GC_STACK_HI_MAX_ABOVE_ENTRY))
	{
		fprintf(stderr,
			"PortableGC selfcheck: stack end %p not within (%p, +%lu] of the entry frame%s\n",
			(void*)hi, (void*)local, (unsigned long)IL2X_GC_STACK_HI_MAX_ABOVE_ENTRY,
#if defined(IL2X_GC_NEG_STACK_HI)
			" (IL2X_GC_NEG_STACK_HI)"
#else
			""
#endif
		);
		fflush(stderr);
		abort();
	}
}
#endif

#if defined(IL2X_GC_CONSERVATIVE) && defined(IL2X_GC_STRESS)
/*
 * Direct hazard checks (stress builds only) that cannot pass by stale stack luck:
 *  2) page lookup on payload+size (one past end) must resolve the object (fails under NEG_NO_PAD).
 *  1) park_capture deeper-SP assert (fails under SHALLOW_PARK_SP).
 * Not run in non-stress conservative builds: pad lookup is cheap but the park-depth abort depends on
 * frame layout; keeping aborting checks to stress avoids false kills on other compilers/OSes.
 */
IL2X_GC_STOP_FRAME
static void il2x_gc_selfcheck_hazards(void)
{
	static const size_t sizes[] = { 1u, 7u, 8u, 15u, 16u, 64u, 128u, 4096u };
	size_t i;
	volatile char frame = 0;
	for (i = 0; i < sizeof(sizes) / sizeof(sizes[0]); ++i)
	{
		void* payload = il2x_gc_alloc_atomic(sizes[i]);
		il2x_gc_object* object;
		void* one_past;
		il2x_gc_object* found;
		if (payload == 0)
		{
			fprintf(stderr, "PortableGC selfcheck: alloc_atomic(%zu) failed\n", sizes[i]);
			fflush(stderr);
			abort();
		}
		object = (il2x_gc_object*)((il2x_u8*)payload - IL2X_GC_OBJECT_SIZE);
		one_past = (il2x_u8*)payload + sizes[i];
		found = il2x_gc_find_object(one_past);
#if defined(IL2X_GC_NEG_NO_PAD)
		if (found == object)
		{
			fprintf(stderr,
				"PortableGC selfcheck: NEG_NO_PAD still maps one-past-end size=%zu (control broken)\n",
				sizes[i]);
			fflush(stderr);
			abort();
		}
		fprintf(stderr,
			"PortableGC selfcheck: NEG_NO_PAD correctly misses one-past-end size=%zu (forced failure)\n",
			sizes[i]);
		fflush(stderr);
		abort();
#else
		if (found != object)
		{
			fprintf(stderr,
				"PortableGC selfcheck: pad lookup missed one-past-end size=%zu payload=%p end=%p\n",
				sizes[i], payload, one_past);
			fflush(stderr);
			abort();
		}
#endif
	}
#if defined(IL2X_GC_HAS_STACK_SCAN)
	if (il2x_gc_self != 0) il2x_gc_park_capture(il2x_gc_self, &frame);
#endif
}
#endif

static void il2x_gc_mark_drain(void)
{
	size_t steps = 0;
	while (il2x_gc_gray_count != 0)
	{
		il2x_gc_object* gray = il2x_gc_gray[--il2x_gc_gray_count];
		il2x_gc_trace_object(gray);
		if (++steps > 100000000) break;
	}
}

#if defined(IL2X_WEAK_REFERENCES)
/*
 * Weak slots and ephemerons (il2x_gc.h). A slot holds the plain pointer: it is an integer field of its
 * owner, so marking never follows it. Both lists are only changed under the heap lock, and a slot is only
 * read and written by a running mutator, which the collector never runs beside.
 */
typedef struct il2x_gc_ephemeron
{
	void** key;
	void** value;
} il2x_gc_ephemeron;

static void*** il2x_gc_weak_slots;
static size_t il2x_gc_weak_count;
static size_t il2x_gc_weak_capacity;
static il2x_gc_ephemeron* il2x_gc_ephemerons;
static size_t il2x_gc_ephemeron_count;
static size_t il2x_gc_ephemeron_capacity;

static void il2x_gc_weak_out_of_memory(void)
{
	fprintf(stderr, "PortableGC: out of memory for the list of weak references - aborting\n");
	fflush(stderr);
	abort();
}

/* Whether the collection that is marking keeps this: it is marked, or it is not a collected object at all. */
static int il2x_gc_weak_is_kept(void* pointer)
{
	il2x_gc_object* object = il2x_gc_find_object(pointer);
	return object == 0 || il2x_gc_is_marked(object);
}

/*
 * After marking from the roots and before the sweep, in three steps. In a program without finalizers they
 * follow each other. With them, il2x_gc_finalizer_process comes between il2x_gc_weak_clear and
 * il2x_gc_weak_finish and marks the objects whose finalizers are due, and il2x_gc_ephemeron_mark runs
 * once more after it.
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
			il2x_gc_ephemeron* ephemeron = &il2x_gc_ephemerons[i];
			void* key = *ephemeron->key;
			void* value = *ephemeron->value;
			if (key == 0 || value == 0) continue;
			if (il2x_gc_weak_is_kept(value)) continue;
			if (!il2x_gc_weak_is_kept(ephemeron->key) || !il2x_gc_weak_is_kept(key)) continue;
			il2x_gc_mark_pointer(value);
			marked = 1;
		}
		il2x_gc_mark_drain();
	} while (marked);
}

#if defined(IL2X_FINALIZERS)
/* A slot that follows its target until the finalizer of the target has run has the lowest bit of its entry set. */
#define IL2X_GC_WEAK_TRACKS(entry) (((size_t)(entry) & (size_t)1) != 0)
#define IL2X_GC_WEAK_SLOT(entry) ((void**)((size_t)(entry) & ~(size_t)1))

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
		slot = (void**)il2x_gc_weak_slots[i];
		if (*slot != 0 && !il2x_gc_weak_is_kept(*slot)) *slot = 0;
	}
}
#else
#define IL2X_GC_WEAK_SLOT(entry) ((void**)(entry))
#endif

/* When everything that stays is marked: what is dead now is freed by the sweep. */
static void il2x_gc_weak_finish(void)
{
	size_t i;
	size_t kept;

	kept = 0;
	for (i = 0; i != il2x_gc_ephemeron_count; ++i)
	{
		il2x_gc_ephemeron ephemeron = il2x_gc_ephemerons[i];
		if (!il2x_gc_weak_is_kept(ephemeron.key)) continue; /* the owner is freed, slots and all */
		if (*ephemeron.key == 0 || !il2x_gc_weak_is_kept(*ephemeron.key))
		{
			*ephemeron.key = 0;
			*ephemeron.value = 0;
		}
		il2x_gc_ephemerons[kept++] = ephemeron;
	}
	il2x_gc_ephemeron_count = kept;

	kept = 0;
	for (i = 0; i != il2x_gc_weak_count; ++i)
	{
		void** slot = IL2X_GC_WEAK_SLOT(il2x_gc_weak_slots[i]);
		if (!il2x_gc_weak_is_kept(slot)) continue;
		if (*slot != 0 && !il2x_gc_weak_is_kept(*slot)) *slot = 0;
		il2x_gc_weak_slots[kept++] = il2x_gc_weak_slots[i];
	}
	il2x_gc_weak_count = kept;
}

static void il2x_gc_weak_add_entry(void** entry)
{
	IL2X_GC_HEAP_LOCK();
	if (il2x_gc_weak_count == il2x_gc_weak_capacity)
	{
		size_t capacity = il2x_gc_weak_capacity == 0 ? 64 : il2x_gc_weak_capacity * 2;
		void*** grown = (void***)realloc(il2x_gc_weak_slots, capacity * sizeof(void**));
		if (grown == 0) il2x_gc_weak_out_of_memory();
		il2x_gc_weak_slots = grown;
		il2x_gc_weak_capacity = capacity;
	}
	il2x_gc_weak_slots[il2x_gc_weak_count++] = entry;
	IL2X_GC_HEAP_UNLOCK();
}

void il2x_gc_weak_add(void* slot)
{
	il2x_gc_weak_add_entry((void**)slot);
}

#if defined(IL2X_FINALIZERS)
void il2x_gc_weak_add_tracking(void* slot)
{
	il2x_gc_weak_add_entry((void**)((size_t)slot | (size_t)1));
}
#endif

void il2x_gc_ephemeron_add(void* key_slot, void* value_slot)
{
	IL2X_GC_HEAP_LOCK();
	if (il2x_gc_ephemeron_count == il2x_gc_ephemeron_capacity)
	{
		size_t capacity = il2x_gc_ephemeron_capacity == 0 ? 64 : il2x_gc_ephemeron_capacity * 2;
		il2x_gc_ephemeron* grown = (il2x_gc_ephemeron*)realloc(il2x_gc_ephemerons, capacity * sizeof(il2x_gc_ephemeron));
		if (grown == 0) il2x_gc_weak_out_of_memory();
		il2x_gc_ephemerons = grown;
		il2x_gc_ephemeron_capacity = capacity;
	}
	il2x_gc_ephemerons[il2x_gc_ephemeron_count].key = (void**)key_slot;
	il2x_gc_ephemerons[il2x_gc_ephemeron_count].value = (void**)value_slot;
	il2x_gc_ephemeron_count += 1;
	IL2X_GC_HEAP_UNLOCK();
}

void il2x_gc_weak_set(void* slot, void* target)
{
	IL2X_GC_STORE_PTR(slot, target);
}

/*
 * No safepoint lies between reading the slot and returning, so the target cannot be freed in between.
 * With precise roots the caller's C temporary is no root: the target goes on the retain set like a new
 * object does, until the caller stores it.
 */
void* il2x_gc_weak_get(void* slot)
{
	void* target = IL2X_GC_LOAD_PTR(slot);
#if !defined(IL2X_GC_CONSERVATIVE)
	if (target != 0) il2x_gc_retain(target);
#endif
	return target;
}
#endif /* IL2X_WEAK_REFERENCES */

#if defined(IL2X_FINALIZERS)
/*
 * Finalizers (il2x_gc.h). An object whose finalizer has still to run has IL2X_GC_FINALIZE set and is on
 * the list of such objects (IL2X_GC_FINALIZE_LISTED); taking the finalizer back only clears the first, so
 * that costs nothing. A collection moves the dead objects of the list that still have it set to the queue
 * of the objects whose finalizers are due and marks them, and drops the dead ones that do not.
 *
 * The queue keeps its objects alive like a root. It always has room for every object of the list, so a
 * collection never has to make it larger.
 */
#define IL2X_GC_FINALIZE 0x10u
#define IL2X_GC_FINALIZE_LISTED 0x20u

volatile il2x_bool il2x_gc_finalizers_due = 0;

static il2x_gc_object** il2x_gc_finalizable;
static size_t il2x_gc_finalizable_count;
static size_t il2x_gc_finalizable_capacity;
static il2x_gc_object** il2x_gc_finalizer_queue;
static size_t il2x_gc_finalizer_queue_first;
static size_t il2x_gc_finalizer_queue_end;
static size_t il2x_gc_finalizer_queue_capacity;

static void il2x_gc_finalizer_out_of_memory(void)
{
	fprintf(stderr, "PortableGC: out of memory for the list of objects with finalizers - aborting\n");
	fflush(stderr);
	abort();
}

static void il2x_gc_mark_object(il2x_gc_object* object)
{
	if (!il2x_gc_mark_set(object)) return;
	if ((object->flags & IL2X_GC_KIND_MASK) != IL2X_GC_KIND_ATOMIC) il2x_gc_gray_push(object);
}

/* With the roots: the objects whose finalizers are due and have not been taken yet. */
static void il2x_gc_finalizer_mark_queue(void)
{
	size_t i;
	for (i = il2x_gc_finalizer_queue_first; i != il2x_gc_finalizer_queue_end; ++i) il2x_gc_mark_object(il2x_gc_finalizer_queue[i]);
}

/* After marking from the roots. Returns whether it has marked anything. */
static int il2x_gc_finalizer_process(void)
{
	size_t i;
	size_t kept = 0;
	size_t found;

	/* the queue starts at the front again, which is the room the list was promised */
	if (il2x_gc_finalizer_queue_first != 0)
	{
		size_t count = il2x_gc_finalizer_queue_end - il2x_gc_finalizer_queue_first;
		memmove(il2x_gc_finalizer_queue, il2x_gc_finalizer_queue + il2x_gc_finalizer_queue_first, count * sizeof(il2x_gc_object*));
		il2x_gc_finalizer_queue_first = 0;
		il2x_gc_finalizer_queue_end = count;
	}
	found = il2x_gc_finalizer_queue_end;

	for (i = 0; i != il2x_gc_finalizable_count; ++i)
	{
		il2x_gc_object* object = il2x_gc_finalizable[i];
		if (il2x_gc_is_marked(object))
		{
			il2x_gc_finalizable[kept++] = object;
			continue;
		}
		object->flags &= ~IL2X_GC_FINALIZE_LISTED;
		if ((object->flags & IL2X_GC_FINALIZE) == 0) continue; /* nothing to run: freed by the sweep */
		object->flags &= ~IL2X_GC_FINALIZE;
		il2x_gc_finalizer_queue[il2x_gc_finalizer_queue_end++] = object;
	}
	il2x_gc_finalizable_count = kept;
	if (found == il2x_gc_finalizer_queue_end) return 0;

	for (i = found; i != il2x_gc_finalizer_queue_end; ++i) il2x_gc_mark_object(il2x_gc_finalizer_queue[i]);
	il2x_gc_mark_drain();
	il2x_gc_finalizers_due = 1;
	return 1;
}

void il2x_gc_finalizer_add(void* object)
{
	il2x_gc_object* header = (il2x_gc_object*)((il2x_u8*)object - IL2X_GC_OBJECT_SIZE);
	IL2X_GC_HEAP_LOCK();
	if ((header->flags & IL2X_GC_FINALIZE_LISTED) == 0)
	{
		size_t wanted;
		if (il2x_gc_finalizable_count == il2x_gc_finalizable_capacity)
		{
			size_t capacity = il2x_gc_finalizable_capacity == 0 ? 64 : il2x_gc_finalizable_capacity * 2;
			il2x_gc_object** grown = (il2x_gc_object**)realloc(il2x_gc_finalizable, capacity * sizeof(il2x_gc_object*));
			if (grown == 0) il2x_gc_finalizer_out_of_memory();
			il2x_gc_finalizable = grown;
			il2x_gc_finalizable_capacity = capacity;
		}
		wanted = il2x_gc_finalizer_queue_end - il2x_gc_finalizer_queue_first + il2x_gc_finalizable_count + 1;
		if (il2x_gc_finalizer_queue_capacity < wanted)
		{
			size_t capacity = il2x_gc_finalizer_queue_capacity == 0 ? 64 : il2x_gc_finalizer_queue_capacity * 2;
			il2x_gc_object** grown;
			if (capacity < wanted) capacity = wanted;
			grown = (il2x_gc_object**)realloc(il2x_gc_finalizer_queue, capacity * sizeof(il2x_gc_object*));
			if (grown == 0) il2x_gc_finalizer_out_of_memory();
			il2x_gc_finalizer_queue = grown;
			il2x_gc_finalizer_queue_capacity = capacity;
		}
		il2x_gc_finalizable[il2x_gc_finalizable_count++] = header;
		header->flags |= IL2X_GC_FINALIZE_LISTED;
	}
	header->flags |= IL2X_GC_FINALIZE;
	IL2X_GC_HEAP_UNLOCK();
}

void il2x_gc_finalizer_remove(void* object)
{
	il2x_gc_object* header = (il2x_gc_object*)((il2x_u8*)object - IL2X_GC_OBJECT_SIZE);
	IL2X_GC_HEAP_LOCK();
	header->flags &= ~IL2X_GC_FINALIZE;
	IL2X_GC_HEAP_UNLOCK();
}

/* With precise roots the caller's C temporary is no root: see il2x_gc_weak_get. */
void* il2x_gc_finalizer_take(void)
{
	void* object = 0;
	IL2X_GC_HEAP_LOCK();
	if (il2x_gc_finalizer_queue_first != il2x_gc_finalizer_queue_end)
	{
		object = il2x_gc_payload(il2x_gc_finalizer_queue[il2x_gc_finalizer_queue_first++]);
		if (il2x_gc_finalizer_queue_first == il2x_gc_finalizer_queue_end)
		{
			il2x_gc_finalizer_queue_first = 0;
			il2x_gc_finalizer_queue_end = 0;
		}
	}
	IL2X_GC_HEAP_UNLOCK();
#if !defined(IL2X_GC_CONSERVATIVE)
	if (object != 0) il2x_gc_retain(object);
#endif
	return object;
}

il2x_bool il2x_gc_finalizer_pending(void)
{
	il2x_bool pending;
	IL2X_GC_HEAP_LOCK();
	pending = (il2x_bool)(il2x_gc_finalizer_queue_first != il2x_gc_finalizer_queue_end);
	IL2X_GC_HEAP_UNLOCK();
	return pending;
}
#endif /* IL2X_FINALIZERS */

/* Under the heap lock: no collection for the next 256 KiB that are allocated, unless one is asked for. */
static void il2x_gc_collect_back_off(void)
{
	size_t until = il2x_gc_allocated + 256 * 1024;
	if (until > il2x_gc_stw_backoff_until) il2x_gc_stw_backoff_until = until;
}

/*
 * From the moment the other threads are stopped until they run again, the collector calls nothing of the
 * C library that takes a lock: not malloc, realloc or free, and no stream. A thread that is stopped from
 * outside (where the system can do that) can be in the middle of such a call and hold the lock, and
 * would keep it until the collection is over. So:
 *
 *   - the mark has its room before it begins (il2x_gc_gray_reserve), and the lists it fills during a
 *     collection have theirs from the time an object was added to them (il2x_gc_finalizer_add);
 *   - the sweep, which frees the dead objects, runs when the other threads run again, still under the
 *     heap lock (a stress build frees nothing and sweeps before that);
 *   - the thread that collects makes the room for what it leaves of itself before it asks the others to
 *     stop (il2x_gc_park_prepare), and leaves it where it always did, in front of the mark;
 *   - a message is kept and printed afterwards (il2x_gc_stop_message_text).
 *
 * What is left are the messages in front of abort(), and the reports of IL2X_GC_STRESS.
 *
 * due_for: 0 for a collection that was asked for. Otherwise the collection is one the heap is due for,
 * and that many bytes are what the thread is about to allocate: it has read the counts of the heap
 * without the lock and found them past the threshold, and when it has the lock it reads them again
 * (see below).
 */
IL2X_GC_STOP_FRAME
static void il2x_gc_collect_world_for(size_t due_for)
{
	il2x_gc_object* object;
	il2x_u32 previous_state = IL2X_GC_STATE_RUNNING;
#if defined(IL2X_GC_STRESS)
	size_t messages = 0;
#endif
#if defined(IL2X_GC_HAS_STACK_SCAN)
	volatile char frame = 0;
#endif

	if (il2x_gc_suspended)
	{
		il2x_gc_deferred = 1;
		return;
	}

#if defined(IL2X_THREADS)
	if (!il2x_gc_heap_lock_for(1)) return; /* another thread collects */
#else
	IL2X_GC_HEAP_LOCK();
#endif
	if (il2x_gc_collecting)
	{
		IL2X_GC_HEAP_UNLOCK();
		il2x_gc_cooperate();
		return;
	}
	if (due_for != 0)
	{
		/*
		 * The test of il2x_gc_alloc_slow once more, with the lock. A thread that stopped for a
		 * collection runs again while that collection still sweeps: the heap then still counts its
		 * dead objects, the thread finds it past the threshold and waits here for the lock, and
		 * without this every thread that allocates would collect once more behind each collection,
		 * one after the other, with nothing to free. With one thread the answer is the one it had.
		 */
		size_t allocated = il2x_gc_allocated;
		if (il2x_gc_self != 0) allocated += il2x_gc_self->pool_bytes;
		if (!(allocated + due_for > il2x_gc_threshold && allocated >= il2x_gc_stw_backoff_until))
		{
			IL2X_GC_HEAP_UNLOCK();
			return;
		}
	}
	il2x_gc_collecting = 1;
	il2x_gc_stw_owner = il2x_gc_self; /* cooperate/heap_lock: only this thread skips the park path */
	IL2X_GC_HEAP_UNLOCK();

#if defined(IL2X_GC_HAS_STACK_SCAN)
	/* what the capture below would ask of the C library, while that is still allowed (see above) */
	if (il2x_gc_self != 0) il2x_gc_park_prepare(il2x_gc_self);
#endif

#if defined(IL2X_THREADS)
	il2x_gc_stop_requested = 1;
	/* Stop must be globally visible before any load of mutator state (Dekker with set_running). */
	IL2X_GC_FULL_BARRIER();
	/* and where the threads have no barrier of their own, each of them gets one now */
	il2x_gc_flush_others();
	if (il2x_gc_self != 0)
	{
		previous_state = il2x_gc_self->state;
		il2x_gc_self->state = IL2X_GC_STATE_SAFEPOINT;
	}
	/* Never hold the heap mutex while waiting — mutators need it to reach safepoints via alloc. */
	{
		unsigned spins = 0;
		unsigned long wait_begin_ms = 0;
		while (!il2x_gc_all_mutators_stopped())
		{
			il2x_gc_yield();
			/*
			 * How long to wait is a matter of time, not of how often this thread got to look: on a busy
			 * machine a thread that is about to reach its safepoint may not have run at all in 20000 looks.
			 * The clock is read from then on, every 1024 looks.
			 */
			spins += 1;
			if (spins == 20000) wait_begin_ms = il2x_gc_now_ms();
			if (spins > 20000 && (spins & 1023u) == 0 && il2x_gc_now_ms() - wait_begin_ms >= IL2X_GC_STW_WAIT_MS)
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
				il2x_gc_stw_owner = 0;
				IL2X_GC_HEAP_UNLOCK();
				return;
			}
		}
	}
#if defined(IL2X_GC_STRESS_LEAVE_RACE_HOOK)
	/*
	 * Widen the leave TOCTOU: world already decided stopped; pause before mark so a leaving
	 * thread can flip to RUNNING (OLD leave) and mutate frames under the walk.
	 */
	il2x_gc_stress_leave_race_pause();
#endif
#endif

	IL2X_GC_HEAP_LOCK();

	/*
	 * Every other thread has stopped, none of them in the middle of an object: the blocks they took
	 * their small objects from go back to the lists, and what they took is counted, before anything
	 * here reads a count or a list. From here to the end of the sweep no thread has a block.
	 */
	il2x_gc_pools_take_back();

#if defined(IL2X_GC_STRESS)
	il2x_gc_stress_collect_begin_ms = il2x_gc_now_ms();
#endif
	il2x_gc_starts_begin(0);
#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
	il2x_gc_test_start_table_last = il2x_gc_start_slots;
#endif
	{
		size_t walked = 0;
		/* the large objects: the marks of the small ones are bits the sweep has left clear, and nothing of them is walked */
		for (object = il2x_gc_all; object != 0; object = IL2X_GC_LONG(object)->next_all)
		{
			object->flags &= ~IL2X_GC_MARK;
			if (il2x_gc_start_slots != 0) il2x_gc_start_put(object);
#if defined(IL2X_GC_STRESS)
			IL2X_GC_LONG(object)->hint_stack_slot = 0;
			if ((walked & 0xFFFFu) == 0u) il2x_gc_stress_check_hang("clear_marks");
#endif
			if (++walked > 100000000) break; /* corrupt next_all cycle guard */
		}
		il2x_gc_gray_wanted = walked + il2x_gc_small_count;
		il2x_gc_marked = 0;
	}
#if defined(IL2X_GC_TEST_DIRECTORY_OOM) && !defined(IL2X_GC_STRESS)
	il2x_gc_cells_selfcheck();
#endif
#if defined(IL2X_GC_STRESS)
	il2x_gc_cells_selfcheck();
	if (il2x_gc_start_slots != 0 && !il2x_gc_starts_are_right())
	{
		fprintf(stderr, "PortableGC selfcheck: the table of object starts does not name every object\n");
		fflush(stderr);
		abort();
	}
#endif

	/*
	 * The threads have stopped themselves, none of them inside the C library with a lock of it, and no
	 * object is added from here on: the last moment for the room of the mark. Where threads are stopped
	 * from outside, this lies before the first of them is stopped.
	 */
#if !defined(IL2X_GC_NEG_HEAP_IN_STOP)
	if (!il2x_gc_gray_reserve())
	{
		/* No memory for it. Nothing is marked yet, so nothing is freed: the collection is given up. */
		il2x_gc_collect_back_off();
		il2x_gc_collecting = 0;
		il2x_gc_stw_owner = 0;
#if defined(IL2X_GC_STRESS)
		il2x_gc_stress_collect_begin_ms = 0;
#endif
		IL2X_GC_HEAP_UNLOCK();
#if defined(IL2X_THREADS)
		il2x_gc_stop_requested = 0;
		if (il2x_gc_self != 0) il2x_gc_self->state = previous_state;
#endif
		return;
	}
#endif
#if defined(IL2X_GC_STRESS)
	il2x_gc_others_stopped = 1;
#endif

	il2x_gc_collections_completed += 1u;
#if defined(IL2X_GC_STRESS)
	il2x_gc_collect_serial = il2x_gc_collections_completed;
	/* what the threads stored before they said that they stopped is read from here on */
	IL2X_GC_FULL_BARRIER();
	il2x_gc_stress_progress("collect_begin");
#endif

	il2x_gc_gray_count = 0;
#if defined(IL2X_GC_HAS_STACK_SCAN)
	/*
	 * Collector may hold C temps across this collect; capture its stack/registers before mark. Every
	 * other thread has stopped and nobody else reads what this one leaves.
	 */
	if (il2x_gc_self != 0) il2x_gc_park_capture(il2x_gc_self, &frame);
#endif
#if defined(IL2X_GC_STRESS_LEAVE_RACE_HOOK)
	{
		il2x_gc_thread* t;
		il2x_gc_thread* running = 0;
		/* Quiet check every collect; full dump only on the fatal RUNNING case (stderr volume). */
		for (t = il2x_gc_threads; t != 0; t = t->next)
		{
			if (t != il2x_gc_self && t->state == IL2X_GC_STATE_RUNNING)
			{
				running = t;
				break;
			}
		}
		if (running != 0)
		{
			fprintf(stderr, "PortableGC leave-race: mark begin collect=%lu\n",
				(unsigned long)il2x_gc_collect_serial);
			for (t = il2x_gc_threads; t != 0; t = t->next)
			{
				fprintf(stderr, "  tid=%lu state=%s shadow=%p%s\n",
					t->native_id,
					il2x_gc_diag_state_name(t->state),
					(void*)t->shadow,
					t == il2x_gc_self ? " (collector)" : "");
			}
			fprintf(stderr, "PortableGC leave-race: FATAL mutator RUNNING at mark begin\n");
			fflush(stderr);
			abort();
		}
	}
#endif
	il2x_gc_mark_roots();
	/* Re-sample after mark: a leave/cooperate TOCTOU can flip RUNNING mid-walk. */
#if defined(IL2X_GC_STRESS_LEAVE_RACE_OLD)
	{
		il2x_gc_thread* t;
		for (t = il2x_gc_threads; t != 0; t = t->next)
		{
			if (t != il2x_gc_self && t->state == IL2X_GC_STATE_RUNNING)
			{
				fprintf(stderr,
					"PortableGC leave-race: FATAL mutator RUNNING after mark_roots tid=%lu\n",
					t->native_id);
				fflush(stderr);
				abort();
			}
		}
	}
#endif
#if defined(IL2X_FINALIZERS)
	il2x_gc_finalizer_mark_queue();
#endif
	il2x_gc_mark_drain();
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
#if defined(IL2X_GC_STRESS)
	/*
	 * Report-only: anything a conservative stack/register scan reaches that precise mark missed
	 * is a missing root. Must run before sweep. Never sets lasting marks / never keeps objects alive.
	 */
	il2x_gc_diag_conservative_report();
#endif
#if defined(IL2X_GC_STRESS)
	il2x_gc_stress_check_hang("before_sweep");
	/*
	 * A stress build frees nothing (il2x_gc_diag_quarantine), and what is dead has to be poisoned
	 * before a thread can touch it again: its sweep runs while the others are stopped.
	 */
	il2x_gc_sweep();
	il2x_gc_stress_progress("collect_end");
	il2x_gc_stress_collect_begin_ms = 0;
	messages = il2x_gc_stop_messages_length;
	il2x_gc_others_stopped = 0;
#endif

	/*
	 * The other threads run again from here. The heap lock is kept: everything that is marked stays,
	 * and what is not can no longer be reached, so the rest of the collection needs no thread stopped,
	 * only the lists as they are. A thread that allocates, attaches or collects waits for the lock.
	 */
#if defined(IL2X_THREADS)
	il2x_gc_stop_requested = 0;
	if (il2x_gc_self != 0) il2x_gc_self->state = previous_state;
#endif

#if !defined(IL2X_GC_STRESS)
	il2x_gc_sweep();
#endif

	if (il2x_gc_allocated * 2 > il2x_gc_threshold)
		il2x_gc_threshold = il2x_gc_allocated * 2;
	if (il2x_gc_threshold < 1024 * 1024)
		il2x_gc_threshold = 1024 * 1024;

	il2x_gc_deferred = 0;
	il2x_gc_collecting = 0;
	il2x_gc_stw_owner = 0;
	il2x_gc_stw_backoff_until = 0; /* a completed collect clears timeout backoff */
	IL2X_GC_HEAP_UNLOCK();

#if defined(IL2X_GC_STRESS)
	if (messages != 0) il2x_gc_stop_messages_print();
#endif
}

#define il2x_gc_collect_world() il2x_gc_collect_world_for(0)

/* The header of a new object, and its payload cleared. */
static void il2x_gc_object_begin(il2x_gc_object* object, size_t size, il2x_u32 flags, const il2x_u32* ref_offsets, il2x_u32 ref_count)
{
#if !defined(IL2X_GC_STRESS)
	if ((flags & IL2X_GC_SMALL) == 0)
#endif
	{
		IL2X_GC_LONG(object)->next_all = 0;
		IL2X_GC_LONG(object)->size = size;
	}
	if ((flags & IL2X_GC_SMALL) != 0) flags |= (il2x_u32)size << IL2X_GC_SMALL_SIZE_SHIFT;
	object->flags = flags;
	object->ref_count = ref_count;
	object->ref_offsets = ref_offsets;
	memset(il2x_gc_payload(object), 0, size + IL2X_GC_ALLOC_PAD);
}

#if defined(IL2X_GC_STRESS)
/* in il2x_gc_alloc_common itself, so that the frames are the ones of its callers */
#define IL2X_GC_OBJECT_DIAG(object, serial) \
	do \
	{ \
		IL2X_GC_LONG(object)->alloc_serial = (serial); \
		IL2X_GC_LONG(object)->type_name = 0; \
		il2x_gc_diag_capture_frames(IL2X_GC_LONG(object)->alloc_frames, &IL2X_GC_LONG(object)->alloc_frame_count, IL2X_GC_DIAG_FRAMES, 2u); \
		IL2X_GC_LONG(object)->alloc_site = IL2X_GC_LONG(object)->alloc_frame_count != 0 ? IL2X_GC_LONG(object)->alloc_frames[0] : 0; \
	} while (0)
#else
#define IL2X_GC_OBJECT_DIAG(object, serial) ((void)0)
#endif

/*
 * The long way of an allocation: every large object, and a small one when the thread has to ask first,
 * for a block or for more bytes, or has to stop (see "The pools of a thread"). A stress build collects at
 * every allocation and has no other way, so there this is il2x_gc_alloc_common itself, and the frames
 * its reports name are counted from it as before.
 */
#if defined(IL2X_GC_STRESS)
static void* il2x_gc_alloc_common(size_t size, il2x_u32 kind, const il2x_u32* ref_offsets, il2x_u32 ref_count)
#else
IL2X_NOINLINE
static void* il2x_gc_alloc_slow(size_t size, il2x_u32 kind, const il2x_u32* ref_offsets, il2x_u32 ref_count)
#endif
{
	il2x_gc_thread* self;
	il2x_gc_object* object = 0;
	void* payload;
	size_t bytes;
#if defined(IL2X_GC_STRESS)
	volatile char diag_probe;
	unsigned long serial;
#endif

	if (size == 0) size = 1;
	bytes = IL2X_GC_SMALL_FRONT + IL2X_GC_OBJECT_SIZE + size + IL2X_GC_ALLOC_PAD; /* what a cell has to hold */

	il2x_gc_cooperate();

#if defined(IL2X_GC_STRESS)
	/*
	 * Exclude this frame and collect_world from the conservative report (stale object/payload
	 * slots from the previous alloc_common call look like missing roots otherwise).
	 */
	if (il2x_gc_self != 0) il2x_gc_self->diag_above = (void*)&diag_probe;
	il2x_gc_collect_world();
	if (il2x_gc_self != 0) il2x_gc_self->diag_above = 0;
#else
	{
		/* with what this thread has taken and not told yet; what the others have not told is not counted */
		size_t allocated = il2x_gc_allocated;
		if (il2x_gc_self != 0) allocated += il2x_gc_self->pool_bytes;
		if (allocated + size > il2x_gc_threshold && allocated >= il2x_gc_stw_backoff_until)
			il2x_gc_collect_world_for(size);
	}
#endif

	if (bytes <= IL2X_GC_CELL_MOST)
	{
		size_t cls = (bytes + 15) >> 4;
		il2x_gc_block* block;
		IL2X_GC_HEAP_LOCK();
		/* read with the lock: a collection this thread stopped for on its way here has taken its blocks back */
		self = il2x_gc_self;
		block = self != 0 ? self->pool[cls] : 0;
		if (block == 0)
		{
			block = il2x_gc_block_for(cls);
			if (block == 0)
			{
				/*
				 * No memory for a new block. As with a large object: a collection, which sets cells free,
				 * and once more. Then the allocation has failed, and the caller throws OutOfMemoryException.
				 */
				IL2X_GC_HEAP_UNLOCK();
				il2x_gc_collect_world();
				IL2X_GC_HEAP_LOCK();
				block = il2x_gc_block_for(cls);
				if (block == 0)
				{
#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
					il2x_gc_test_blocks_refused = 0;
#endif
					if (self != 0) il2x_gc_pool_settle(self);
					IL2X_GC_HEAP_UNLOCK();
					return 0;
				}
			}
		}
#if defined(IL2X_GC_STRESS)
		il2x_gc_alloc_serial += 1u;
		serial = il2x_gc_alloc_serial;
#endif
		if (self != 0)
		{
			self->pool[cls] = block;
			il2x_gc_pool_settle(self);
			/*
			 * The block is this thread's own from here on, and the thread runs: the cell is taken without
			 * the lock, as on the short way, and nothing stops the thread before the object is whole.
			 *
			 * A stress build keeps the lock until the object and its notes are written, as every build
			 * did when the cells were taken from the lists. It collects at every allocation, so a thread
			 * that allocates in a loop is at its next collection a moment after it has given the lock
			 * up, and with the lock given up here a thread that waited for the collection before found
			 * the next one begun nearly every time: GcThreadAttachStress took 30 seconds to more than
			 * ten minutes on a Cortex-A720 with Linux 6.6 where it takes 3 seconds (a million
			 * collections in place of 25 thousand), and nothing of the kind on x64 or on a CPU of Apple.
			 */
#if !defined(IL2X_GC_STRESS)
			IL2X_GC_HEAP_UNLOCK();
#endif
			object = il2x_gc_block_take(block, size, kind, ref_offsets, ref_count);
			if (IL2X_GC_BLOCK_FULL(block)) self->pool[cls] = 0;
			self->pool_bytes += IL2X_GC_CELL_HOLDS(block->cell);
			self->pool_count += 1;
		}
		else
		{
			/* a thread the collector does not know has no blocks of its own: all of it with the lock */
			object = il2x_gc_block_take(block, size, kind, ref_offsets, ref_count);
			if (!IL2X_GC_BLOCK_FULL(block)) il2x_gc_block_link(&il2x_gc_cell_blocks[cls], block);
			/* in no list; it counts for what its cell can hold, because the sweep reads no cell and cannot ask an object for its size */
			il2x_gc_allocated += IL2X_GC_CELL_HOLDS(block->cell);
			il2x_gc_small_count += 1;
			il2x_gc_cell_bytes_taken += block->cell;
#if !defined(IL2X_GC_STRESS)
			IL2X_GC_HEAP_UNLOCK();
#endif
		}
		IL2X_GC_OBJECT_DIAG(object, serial);
		payload = il2x_gc_payload(object);
#if defined(IL2X_GC_STRESS)
		IL2X_GC_HEAP_UNLOCK();
#endif
	}
	else
	{
		/* malloc outside the heap lock — a slow/failing allocator must not block STW as RUNNING. */
		il2x_u8* memory;
		bytes += IL2X_GC_LONG_SIZE - IL2X_GC_SMALL_FRONT; /* a large object has the part in front */
		memory = (il2x_u8*)malloc(bytes);
		if (memory == 0)
		{
			il2x_gc_collect_world();
			memory = (il2x_u8*)malloc(bytes);
			if (memory == 0) return 0;
		}
		object = (il2x_gc_object*)(memory + IL2X_GC_LONG_SIZE);
		il2x_gc_object_begin(object, size, kind, ref_offsets, ref_count);
		IL2X_GC_HEAP_LOCK();
		/* a bucket for every page the directory has, with the ones this object can add */
		if (il2x_gc_page_count + (bytes >> IL2X_GC_PAGE_SHIFT) + 2 > il2x_gc_page_buckets)
			il2x_gc_pages_grow(il2x_gc_page_count + (bytes >> IL2X_GC_PAGE_SHIFT) + 2);
		if (!il2x_gc_page_add(object, 1))
		{
			/*
			 * No memory for a node of the page directory. As with the object itself: a collection,
			 * which sets nodes free, and once more. Then the allocation has failed, and the caller
			 * throws OutOfMemoryException: an object the directory does not name is never handed out.
			 */
			IL2X_GC_HEAP_UNLOCK();
			il2x_gc_collect_world();
			IL2X_GC_HEAP_LOCK();
			if (!il2x_gc_page_add(object, 1))
			{
#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
				il2x_gc_test_directory_unlisted(object);
				il2x_gc_test_directory_countdown = 0;
#endif
				IL2X_GC_HEAP_UNLOCK();
				free(IL2X_GC_LONG(object));
				return 0;
			}
#if defined(IL2X_GC_TEST_DIRECTORY_OOM)
			il2x_gc_test_directory_retried += 1;
#endif
		}
#if defined(IL2X_GC_STRESS)
		il2x_gc_alloc_serial += 1u;
		serial = il2x_gc_alloc_serial;
#endif
		IL2X_GC_OBJECT_DIAG(object, serial);
		il2x_gc_object_count += 1;
		IL2X_GC_LONG(object)->next_all = il2x_gc_all;
		il2x_gc_all = object;
		il2x_gc_allocated += size;
		/* the heap has changed under this thread: its small objects are counted, and it is told anew how far it may go */
		if (il2x_gc_self != 0)
		{
			il2x_gc_self->allocated_before += size;
			il2x_gc_pool_settle(il2x_gc_self);
		}
		payload = il2x_gc_payload(object);
		IL2X_GC_HEAP_UNLOCK();
	}

#if !defined(IL2X_GC_CONSERVATIVE)
	/*
	 * Shadow only: retained root covers alloc→publish. Strings are ATOMIC
	 * (il2x_allocate(..., noReferences=1)); without this, a collect between
	 * allocate and the caller's IL2X_GC_STORE/field store sweeps the object —
	 * C locals are not roots under shadow. Conservative scans the return path.
	 * The list is the thread's own, and nothing stops the thread between the object and this.
	 */
	il2x_gc_retain_push(il2x_gc_self, payload);
#endif
	return payload;
}

#if !defined(IL2X_GC_STRESS)
/*
 * The short way of a small object: a cell of the block the thread has for the class, with no lock and
 * no call but the one that clears the cell. See "The pools of a thread".
 */
static void* il2x_gc_alloc_common(size_t size, il2x_u32 kind, const il2x_u32* ref_offsets, il2x_u32 ref_count)
{
	il2x_gc_thread* self = il2x_gc_self;
	size_t wanted = size != 0 ? size : 1;
	size_t bytes = IL2X_GC_SMALL_FRONT + IL2X_GC_OBJECT_SIZE + wanted + IL2X_GC_ALLOC_PAD;
	if (bytes <= IL2X_GC_CELL_MOST && self != 0
#if defined(IL2X_THREADS)
		/* an allocation is a place where a thread stops for a collection, and only a thread that counts as running goes on without the lock */
		&& !il2x_gc_stop_requested && self->state == IL2X_GC_STATE_RUNNING
#endif
		)
	{
		size_t cls = (bytes + 15) >> 4;
		il2x_gc_block* block = self->pool[cls];
		/* the test of il2x_gc_alloc_slow for a collection, with the threshold as this thread was told it */
		if (block != 0 && self->pool_bytes + wanted <= self->pool_allowance)
		{
			il2x_gc_object* object = il2x_gc_block_take(block, wanted, kind, ref_offsets, ref_count);
			void* payload = il2x_gc_payload(object);
			if (IL2X_GC_BLOCK_FULL(block)) self->pool[cls] = 0;
			self->pool_bytes += IL2X_GC_CELL_HOLDS(block->cell);
			self->pool_count += 1;
#if !defined(IL2X_GC_CONSERVATIVE)
			il2x_gc_retain_push(self, payload); /* see il2x_gc_alloc_slow */
#endif
			return payload;
		}
	}
	return il2x_gc_alloc_slow(size, kind, ref_offsets, ref_count);
}
#endif

IL2X_GC_NOINLINE
void il2x_gc_publish(void** local, void** slot, void* value)
{
#if defined(IL2X_GC_STRESS)
	il2x_gc_diag_require_running("publish");
#endif
	/* Install the shadow root before cooperating — value must be rooted at the safepoint. */
	if (slot != 0) IL2X_GC_STORE_PTR(slot, value);
	if (local != 0) IL2X_GC_STORE_PTR(local, value);
	il2x_gc_retain_remove(il2x_gc_self, value);
	if (il2x_gc_self != 0 && il2x_gc_self->thrown == value)
		il2x_gc_self->thrown = 0;
	if (il2x_gc_stop_requested) il2x_gc_cooperate();
}

void il2x_gc_init(void)
{
#if defined(IL2X_THREADS)
	il2x_gc_flush_init();
#endif
	il2x_gc_thread_attach();
#if defined(IL2X_GC_STRESS)
	il2x_gc_diag_install_fault_handler();
	il2x_gc_stress_last_progress_ms = il2x_gc_now_ms();
#if defined(IL2X_GC_CONSERVATIVE)
	il2x_gc_selfcheck_hazards();
#endif
#endif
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
	fprintf(stderr, "PortableGC: collections=%lu retain high-water=%u\n",
		(unsigned long)il2x_gc_collections_completed, il2x_gc_retain_high_water);
	fflush(stderr);
#if defined(IL2X_GC_STRESS)
	fprintf(stderr,
		"PortableGC stress diag: collections=%lu missing-root reports=%lu quarantined blocks=%lu allocs=%lu retain-high-water=%u\n",
		(unsigned long)il2x_gc_collections_completed,
		il2x_gc_missing_root_reports, il2x_gc_quarantine_count, il2x_gc_alloc_serial,
		il2x_gc_retain_high_water);
	fflush(stderr);
#endif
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

#if defined(IL2X_THREAD_STATICS)
/* the block lies behind its range, in one piece of memory */
void* il2x_gc_alloc_roots(size_t size)
{
	il2x_gc_root_range* range;
	size = (size + sizeof(void*) - 1) / sizeof(void*) * sizeof(void*);
	if (size == 0) size = sizeof(void*);
	range = (il2x_gc_root_range*)calloc(1, sizeof(il2x_gc_root_range) + size);
	if (range == 0) return 0;
	range->start = (void**)(range + 1);
	range->end = (void**)((char*)(range + 1) + size);
	IL2X_GC_HEAP_LOCK();
	range->next = il2x_gc_roots;
	il2x_gc_roots = range;
	IL2X_GC_HEAP_UNLOCK();
	return range->start;
}

void il2x_gc_free_roots(void* block)
{
	il2x_gc_root_range** link;
	il2x_gc_root_range* range = 0;
	if (block == 0) return;
	IL2X_GC_HEAP_LOCK();
	for (link = &il2x_gc_roots; *link != 0; link = &(*link)->next)
	{
		if ((void*)(*link)->start == block)
		{
			range = *link;
			*link = range->next;
			break;
		}
	}
	IL2X_GC_HEAP_UNLOCK();
	if (range != 0 && (void*)(range + 1) == block) free(range);
}
#endif

void il2x_gc_collect(void)
{
#if defined(IL2X_GC_STRESS)
	volatile char diag_probe;
#endif
#if defined(IL2X_GC_STRESS)
	if (il2x_gc_self != 0) il2x_gc_self->diag_above = (void*)&diag_probe;
#endif
	il2x_gc_collect_asked = 1; /* for il2x_gc_chunks_give_back */
	il2x_gc_collect_world();
#if defined(IL2X_GC_STRESS)
	if (il2x_gc_self != 0) il2x_gc_self->diag_above = 0;
#endif
}

size_t il2x_gc_heap_size(void)
{
	size_t size;
	IL2X_GC_HEAP_LOCK();
	/* with all this thread has taken; what the other threads have taken since they last told is not in it */
	if (il2x_gc_self != 0) il2x_gc_pool_settle(il2x_gc_self);
	size = il2x_gc_allocated;
	IL2X_GC_HEAP_UNLOCK();
	return size;
}

/*
 * Without the heap lock: the two counts are the thread's own. A collection adds one to the other
 * (il2x_gc_pool_flush), and it does that while this thread is stopped, which it is not in here.
 * A small object counts for what its cell can hold, as it does for il2x_gc_heap_size.
 */
il2x_u64 il2x_gc_thread_allocated(void)
{
	il2x_gc_thread* self = il2x_gc_self;
	if (self == 0) return 0;
	return self->allocated_before + self->pool_bytes;
}

unsigned long il2x_gc_collection_count(void)
{
	return il2x_gc_collections_completed;
}

int il2x_gc_stress_active(void)
{
#if defined(IL2X_GC_STRESS)
	return 1;
#else
	return 0;
#endif
}

il2x_bool il2x_gc_thread_attach(void)
{
	return il2x_gc_thread_attach_below(0);
}

il2x_bool il2x_gc_thread_attach_below(const volatile void* stack_marker)
{
	il2x_gc_thread* thread;
	if (il2x_gc_self != 0) return 1;
	thread = (il2x_gc_thread*)calloc(1, sizeof(il2x_gc_thread));
	if (thread == 0) return 0;
	thread->state = IL2X_GC_STATE_RUNNING;
#if defined(IL2X_GC_NATIVE_CAPTURE)
	thread->native_state = (void*)&thread->state;
#endif
#if defined(IL2X_GC_STRESS) && defined(IL2X_THREADS)
	thread->native_id = il2x_gc_native_thread_id();
#endif
#if defined(IL2X_GC_HAS_STACK_SCAN)
	il2x_gc_stack_bounds(&thread->stack_lo, &thread->stack_hi);
#if defined(__native_client__)
	/*
	 * pthread_get_stack_end_np reports the end of the whole stack block, and newlib hands a freed larger
	 * block to a thread that asked for less, so for started threads the end can lie far above the real
	 * stack. The marker is exact; the API end stays as the upper sanity bound. Set before linking, so no
	 * collection ever scans this thread with the overshooting end.
	 */
	if (stack_marker != 0)
	{
		if ((size_t)stack_marker > (size_t)thread->stack_hi)
		{
			fprintf(stderr, "PortableGC: thread stack marker %p above pthread_get_stack_end_np end %p\n",
				(const void*)stack_marker, thread->stack_hi);
			fflush(stderr);
			abort();
		}
#if !defined(IL2X_GC_NEG_NO_STACK_CLAMP)
		/* Negative control: keep the overshooting API end; GcStackReuse under stress must abort. */
		thread->stack_hi = (void*)stack_marker;
#endif
	}
#endif
#endif
	(void)stack_marker;
#if defined(IL2X_GC_STRESS_ATTACH_RACE_HOOK) && defined(IL2X_THREADS)
	/*
	 * Proof: poll under the raw heap mutex for stop/collecting, then link as SAFEPOINT in
	 * the same critical section so the join cannot miss the STW epoch.
	 * raw_mutex only — il2x_gc_heap_lock with self==0 spins on stop without linking and
	 * stalled Start→attach until CLI timeout (hang ≠ mutator-while-stopped).
	 * GcThreadAttachStress runs a background allocator so collects overlap Start's attach wait.
	 */
	{
		unsigned ms = 0;
#if defined(IL2X_GC_STRESS_ATTACH_RACE_OLD)
		const unsigned limit = 500u; /* OLD aborts on first SAFEPOINT hit */
#else
		const unsigned limit = 100u;
#endif
		for (;;)
		{
			il2x_raw_mutex_lock(&il2x_gc_heap_mutex);
			if (il2x_gc_stop_requested || il2x_gc_collecting || ms >= limit)
			{
				if (il2x_gc_stop_requested || il2x_gc_collecting)
					thread->state = IL2X_GC_STATE_SAFEPOINT;
				thread->next = il2x_gc_threads;
				il2x_gc_threads = thread;
				il2x_gc_thread_count += 1;
				il2x_gc_self = thread;
				il2x_gc_tls_retain_count = 0;
				il2x_raw_mutex_unlock(&il2x_gc_heap_mutex);
				break;
			}
			il2x_raw_mutex_unlock(&il2x_gc_heap_mutex);
#if defined(_WIN32)
			Sleep(1u);
#else
			usleep(1000u);
#endif
			ms += 1u;
		}
	}
#if defined(IL2X_GC_STRESS_ATTACH_RACE_OLD)
	if (thread->state == IL2X_GC_STATE_SAFEPOINT)
	{
		il2x_gc_diag_require_running("attach_race_old");
		return 1;
	}
#endif
	il2x_gc_cooperate();
	return 1;
#else
	IL2X_GC_HEAP_LOCK();
	/*
	 * Join an in-flight STW as stopped. A prior cooperate early-return on
	 * (collecting && SAFEPOINT) was meant only for the STW owner; a new mutator that
	 * took that path ran Thread_Run→frame_push mid-mark (mutator-while-stopped).
	 */
	if (il2x_gc_stop_requested || il2x_gc_collecting)
		thread->state = IL2X_GC_STATE_SAFEPOINT;
	thread->next = il2x_gc_threads;
	il2x_gc_threads = thread;
	il2x_gc_thread_count += 1;
	il2x_gc_self = thread;
	il2x_gc_tls_retain_count = 0;
	IL2X_GC_HEAP_UNLOCK();
	/* Cooperate parks until !stop and publishes RUNNING (stw_owner-only skip). */
	il2x_gc_cooperate();
	return 1;
#endif
}

void il2x_gc_thread_detach(void)
{
	il2x_gc_thread** link;
	if (il2x_gc_self == 0) return;
	il2x_gc_cooperate();
	IL2X_GC_HEAP_LOCK();
	il2x_gc_pool_leave(il2x_gc_self);
	link = &il2x_gc_threads;
	while (*link != 0)
	{
		if (*link == il2x_gc_self)
		{
			*link = il2x_gc_self->next;
			il2x_gc_thread_count -= 1;
			break;
		}
		link = &(*link)->next;
	}
	free(il2x_gc_self->retain_stack);
#if defined(IL2X_GC_HAS_STACK_SCAN)
	free(il2x_gc_self->outer);
#endif
	free(il2x_gc_self);
	il2x_gc_self = 0;
	il2x_gc_tls_retain_count = 0;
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
	if (il2x_gc_self == 0) return;
#if defined(IL2X_GC_STRESS)
	/*
	 * longjmp must not skip blocking_leave: a thread left BLOCKING while managed code resumes
	 * is counted stopped and free to mutate frames under mark. Force RUNNING restore first.
	 */
	il2x_gc_diag_require_running("unwind_shadow");
	if (il2x_gc_self->blocking_depth != 0)
	{
		fprintf(stderr,
			"PortableGC unwind-while-blocking: tid=%lu blocking_depth=%u shadow=%p checkpoint=%p\n",
			il2x_gc_self->native_id,
			il2x_gc_self->blocking_depth,
			(void*)il2x_gc_self->shadow,
			checkpoint);
		fflush(stderr);
		abort();
	}
#endif
	il2x_gc_self->shadow = (il2x_gc_frame*)checkpoint;
	/* Same bound as statement-end reset: drop retains from frames longjmp skipped. */
	if (il2x_gc_self->shadow != 0) il2x_gc_retain_reset(il2x_gc_self->shadow);
	else
	{
		il2x_gc_retain_set_count(il2x_gc_self, 0);
		il2x_gc_self->retained = 0;
	}
}

void il2x_gc_set_blocking_root(void* object)
{
	if (il2x_gc_self == 0) il2x_gc_thread_attach();
	if (il2x_gc_self != 0) il2x_gc_self->blocking_root = object;
}

/*
 * frame is the address of a local of the function that the code going into the region called: that
 * function returns, and the code goes on (calls native code, waits) while the thread counts as stopped.
 */
static void il2x_gc_blocking_enter_from(const volatile void* frame)
{
#if defined(IL2X_THREADS)
	if (il2x_gc_self != 0)
	{
		/*
		 * Depth-counted: state is a flag, so a nested enter/leave pair must not flip the outer
		 * region back to RUNNING while an outer OS wait is still in progress.
		 */
		il2x_gc_self->blocking_depth += 1u;
		if (il2x_gc_self->blocking_depth == 1u)
		{
			/*
			 * Frame top already published while RUNNING; barrier then BLOCKING so mark sees it.
			 * The capture comes before the state: see il2x_gc_cooperate.
			 */
#if defined(IL2X_GC_HAS_STACK_SCAN)
			if (il2x_gc_self->state == IL2X_GC_STATE_RUNNING) il2x_gc_park_capture(il2x_gc_self, frame);
#endif
			il2x_gc_set_blocking(il2x_gc_self);
		}
	}
#endif
	(void)frame;
}

IL2X_GC_STOP_FRAME
void il2x_gc_blocking_enter(void)
{
	volatile char frame = 0;
	il2x_gc_blocking_enter_from(&frame);
}

void il2x_gc_blocking_leave(void)
{
#if defined(IL2X_THREADS)
	if (il2x_gc_self == 0) return;
	if (il2x_gc_self->blocking_depth == 0)
	{
#if defined(IL2X_GC_STRESS)
		fprintf(stderr, "PortableGC blocking_leave underflow: tid=%lu state=%s\n",
			il2x_gc_self->native_id, il2x_gc_diag_state_name(il2x_gc_self->state));
		fflush(stderr);
		abort();
#else
		return;
#endif
	}
	il2x_gc_self->blocking_depth -= 1u;
	if (il2x_gc_self->blocking_depth != 0u) return; /* still inside an outer blocking region */
	/* Clear hazard-3 slot when leaving the outermost blocking region. */
	il2x_gc_self->blocking_root = 0;
#if defined(IL2X_GC_STRESS_LEAVE_RACE_OLD)
	/*
	 * Intentionally broken leave (proof only): wait for !stop while BLOCKING, sleep in that
	 * window when a collection is in flight, flip to RUNNING without SAFEPOINT/barrier, then
	 * sleep again before cooperate so mark begin can observe RUNNING.
	 */
	while (il2x_gc_stop_requested)
		il2x_gc_yield();
	il2x_gc_stress_leave_race_pause_if_collecting();
	il2x_gc_self->state = IL2X_GC_STATE_RUNNING; /* no barrier — proof only */
	il2x_gc_stress_leave_race_pause_if_collecting();
	il2x_gc_cooperate();
#else
	/*
	 * BLOCKING counts as stopped for STW. Going BLOCKING→RUNNING after only observing
	 * !stop_requested is a TOCTOU: the collector can set stop_requested, see this thread still
	 * BLOCKING, and begin mark_roots while we flip to RUNNING and push/pop shadow frames. That
	 * overwrites the C stack under the collector's frame walk (garbage count/slots → AV on an
	 * unmapped page-aligned address inside the slots load). Stay "stopped" by moving to SAFEPOINT
	 * first, wait out the collection, then RUNNING with a full barrier before re-checking stop
	 * via cooperate.
	 *
	 * What the thread left when it went into the region stays as it is: the collector may be reading
	 * it, and it still holds, because the code that went into the region has the registers it had.
	 */
	il2x_gc_self->state = IL2X_GC_STATE_SAFEPOINT;
	while (il2x_gc_stop_requested)
		il2x_gc_yield();
#if defined(IL2X_GC_STRESS_LEAVE_RACE)
	/* Same pre-flip pause as OLD, but state is still SAFEPOINT — mark must not see RUNNING. */
	il2x_gc_stress_leave_race_pause_if_collecting();
#endif
	il2x_gc_set_running(il2x_gc_self);
	il2x_gc_cooperate_after(0);
#endif
#endif
}

IL2X_GC_STOP_FRAME
int il2x_gc_mutex_block_enter(void)
{
#if defined(IL2X_THREADS)
	volatile char frame = 0;
	/*
	 * Poll first so we are not RUNNING through a STW, then count the OS wait as BLOCKING.
	 * Only RUNNING mutators enter: SAFEPOINT is the collector; BLOCKING is already stopped.
	 * Use blocking_enter so nesting depth stays consistent with blocking_leave.
	 */
	if (il2x_gc_self == 0 || il2x_gc_self->state != IL2X_GC_STATE_RUNNING) return 0;
	il2x_gc_cooperate();
	if (il2x_gc_self->state != IL2X_GC_STATE_RUNNING) return 0;
	il2x_gc_blocking_enter_from(&frame);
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

#if defined(IL2X_THREADS)
#if defined(IL2X_GC_NATIVE_CAPTURE)
/*
 * ---- il2x_gc_native_capture ----
 *
 * void il2x_gc_native_capture(void** left): see "Leaving for native code". left is what
 * il2x_gc_native_begin returned, and the function writes
 *
 *   left[1]       the stack pointer of its caller
 *   left[2] on    the registers a called function has to keep (IL2X_GC_NATIVE_REGISTERS words)
 *   *left[0]      IL2X_GC_STATE_BLOCKING, a number of 32 bits, last: whoever reads that state reads the
 *                 words above (x64 keeps the stores in order, ARM64 has the store that releases, RISC-V
 *                 the barrier in front of it)
 *
 * and nothing else: no frame, no other register but ones a call may change, no flag a caller relies on.
 * It is assembly for Clang and GCC and the same instructions as bytes for the C compiler of Microsoft,
 * which has no assembly in a C file. The bytes are what Clang's assembler makes of the text beside them
 * (clang --target=x86_64-pc-windows-msvc -c, llvm-objdump -d); a change is made in both.
 */
#if defined(IL2X_COMPILER_MSVC)
#pragma section(".text$il2x", read, execute)
#if defined(_M_X64)
__declspec(allocate(".text$il2x")) const unsigned char il2x_gc_native_capture_code[] =
{
	0x48, 0x89, 0x59, 0x10,                         /* mov [rcx+16], rbx */
	0x48, 0x89, 0x69, 0x18,                         /* mov [rcx+24], rbp */
	0x48, 0x89, 0x71, 0x20,                         /* mov [rcx+32], rsi */
	0x48, 0x89, 0x79, 0x28,                         /* mov [rcx+40], rdi */
	0x4C, 0x89, 0x61, 0x30,                         /* mov [rcx+48], r12 */
	0x4C, 0x89, 0x69, 0x38,                         /* mov [rcx+56], r13 */
	0x4C, 0x89, 0x71, 0x40,                         /* mov [rcx+64], r14 */
	0x4C, 0x89, 0x79, 0x48,                         /* mov [rcx+72], r15 */
	0x0F, 0x11, 0x71, 0x50,                         /* movups [rcx+80], xmm6 */
	0x0F, 0x11, 0x79, 0x60,                         /* movups [rcx+96], xmm7 */
	0x44, 0x0F, 0x11, 0x41, 0x70,                   /* movups [rcx+112], xmm8 */
	0x44, 0x0F, 0x11, 0x89, 0x80, 0x00, 0x00, 0x00, /* movups [rcx+128], xmm9 */
	0x44, 0x0F, 0x11, 0x91, 0x90, 0x00, 0x00, 0x00, /* movups [rcx+144], xmm10 */
	0x44, 0x0F, 0x11, 0x99, 0xA0, 0x00, 0x00, 0x00, /* movups [rcx+160], xmm11 */
	0x44, 0x0F, 0x11, 0xA1, 0xB0, 0x00, 0x00, 0x00, /* movups [rcx+176], xmm12 */
	0x44, 0x0F, 0x11, 0xA9, 0xC0, 0x00, 0x00, 0x00, /* movups [rcx+192], xmm13 */
	0x44, 0x0F, 0x11, 0xB1, 0xD0, 0x00, 0x00, 0x00, /* movups [rcx+208], xmm14 */
	0x44, 0x0F, 0x11, 0xB9, 0xE0, 0x00, 0x00, 0x00, /* movups [rcx+224], xmm15 */
	0x48, 0x8D, 0x44, 0x24, 0x08,                   /* lea rax, [rsp+8] */
	0x48, 0x89, 0x41, 0x08,                         /* mov [rcx+8], rax */
	0x48, 0x8B, 0x01,                               /* mov rax, [rcx] */
	0xC7, 0x00, 0x02, 0x00, 0x00, 0x00,             /* mov dword ptr [rax], 2 */
	0xC3                                            /* ret */
};
#else
__declspec(allocate(".text$il2x")) const unsigned int il2x_gc_native_capture_code[] =
{
	0xA9015013u, /* stp x19, x20, [x0, #16] */
	0xA9025815u, /* stp x21, x22, [x0, #32] */
	0xA9036017u, /* stp x23, x24, [x0, #48] */
	0xA9046819u, /* stp x25, x26, [x0, #64] */
	0xA905701Bu, /* stp x27, x28, [x0, #80] */
	0xF900301Du, /* str x29, [x0, #96] */
	0x6D06A408u, /* stp d8, d9, [x0, #104] */
	0x6D07AC0Au, /* stp d10, d11, [x0, #120] */
	0x6D08B40Cu, /* stp d12, d13, [x0, #136] */
	0x6D09BC0Eu, /* stp d14, d15, [x0, #152] */
	0x910003E9u, /* mov x9, sp */
	0xF9000409u, /* str x9, [x0, #8] */
	0xF9400009u, /* ldr x9, [x0] */
	0x5280004Au, /* mov w10, #2 */
	0x889FFD2Au, /* stlr w10, [x9] */
	0xD65F03C0u  /* ret */
};
#endif
/* the name the callers know it by: they declare a function, and this file cannot define data of that name */
#pragma comment(linker, "/alternatename:il2x_gc_native_capture=il2x_gc_native_capture_code")
#else
/* how a function begins and ends in the assembly of each kind of object file */
#if defined(__APPLE__)
#define IL2X_GC_ASM_BEGIN(name) ".text\n.private_extern _" name "\n.globl _" name "\n.p2align 4\n_" name ":\n"
#define IL2X_GC_ASM_END(name) ""
#elif defined(_WIN32)
#define IL2X_GC_ASM_BEGIN(name) ".text\n.def " name ";\n.scl 2;\n.type 32;\n.endef\n.globl " name "\n.p2align 4\n" name ":\n"
#define IL2X_GC_ASM_END(name) ""
#else
#define IL2X_GC_ASM_BEGIN(name) ".pushsection .text\n.hidden " name "\n.globl " name "\n.type " name ", %function\n.p2align 4\n" name ":\n"
#define IL2X_GC_ASM_END(name) ".size " name ", .-" name "\n.popsection\n"
#endif
/* the text of a function is one string, longer than the 509 characters C89 promises a string may have */
#pragma GCC diagnostic push
#pragma GCC diagnostic ignored "-Woverlength-strings"
#if defined(__x86_64__) && defined(_WIN32)
__asm__(
	IL2X_GC_ASM_BEGIN("il2x_gc_native_capture")
	"	movq %rbx, 16(%rcx)\n"
	"	movq %rbp, 24(%rcx)\n"
	"	movq %rsi, 32(%rcx)\n"
	"	movq %rdi, 40(%rcx)\n"
	"	movq %r12, 48(%rcx)\n"
	"	movq %r13, 56(%rcx)\n"
	"	movq %r14, 64(%rcx)\n"
	"	movq %r15, 72(%rcx)\n"
	"	movups %xmm6, 80(%rcx)\n"
	"	movups %xmm7, 96(%rcx)\n"
	"	movups %xmm8, 112(%rcx)\n"
	"	movups %xmm9, 128(%rcx)\n"
	"	movups %xmm10, 144(%rcx)\n"
	"	movups %xmm11, 160(%rcx)\n"
	"	movups %xmm12, 176(%rcx)\n"
	"	movups %xmm13, 192(%rcx)\n"
	"	movups %xmm14, 208(%rcx)\n"
	"	movups %xmm15, 224(%rcx)\n"
	"	leaq 8(%rsp), %rax\n"
	"	movq %rax, 8(%rcx)\n"
	"	movq (%rcx), %rax\n"
	"	movl $2, (%rax)\n"
	"	ret\n"
	IL2X_GC_ASM_END("il2x_gc_native_capture")
);
#elif defined(__x86_64__)
__asm__(
	IL2X_GC_ASM_BEGIN("il2x_gc_native_capture")
	"	movq %rbx, 16(%rdi)\n"
	"	movq %rbp, 24(%rdi)\n"
	"	movq %r12, 32(%rdi)\n"
	"	movq %r13, 40(%rdi)\n"
	"	movq %r14, 48(%rdi)\n"
	"	movq %r15, 56(%rdi)\n"
	"	leaq 8(%rsp), %rax\n"
	"	movq %rax, 8(%rdi)\n"
	"	movq (%rdi), %rax\n"
	"	movl $2, (%rax)\n"
	"	ret\n"
	IL2X_GC_ASM_END("il2x_gc_native_capture")
);
#elif defined(__aarch64__)
__asm__(
	IL2X_GC_ASM_BEGIN("il2x_gc_native_capture")
	"	stp x19, x20, [x0, #16]\n"
	"	stp x21, x22, [x0, #32]\n"
	"	stp x23, x24, [x0, #48]\n"
	"	stp x25, x26, [x0, #64]\n"
	"	stp x27, x28, [x0, #80]\n"
	"	str x29, [x0, #96]\n"
	"	stp d8, d9, [x0, #104]\n"
	"	stp d10, d11, [x0, #120]\n"
	"	stp d12, d13, [x0, #136]\n"
	"	stp d14, d15, [x0, #152]\n"
	"	mov x9, sp\n"
	"	str x9, [x0, #8]\n"
	"	ldr x9, [x0]\n"
	"	mov w10, #2\n"
	"	stlr w10, [x9]\n"
	"	ret\n"
	IL2X_GC_ASM_END("il2x_gc_native_capture")
);
#else
__asm__(
	IL2X_GC_ASM_BEGIN("il2x_gc_native_capture")
	"	sd s0, 16(a0)\n"
	"	sd s1, 24(a0)\n"
	"	sd s2, 32(a0)\n"
	"	sd s3, 40(a0)\n"
	"	sd s4, 48(a0)\n"
	"	sd s5, 56(a0)\n"
	"	sd s6, 64(a0)\n"
	"	sd s7, 72(a0)\n"
	"	sd s8, 80(a0)\n"
	"	sd s9, 88(a0)\n"
	"	sd s10, 96(a0)\n"
	"	sd s11, 104(a0)\n"
	"	fsd fs0, 112(a0)\n"
	"	fsd fs1, 120(a0)\n"
	"	fsd fs2, 128(a0)\n"
	"	fsd fs3, 136(a0)\n"
	"	fsd fs4, 144(a0)\n"
	"	fsd fs5, 152(a0)\n"
	"	fsd fs6, 160(a0)\n"
	"	fsd fs7, 168(a0)\n"
	"	fsd fs8, 176(a0)\n"
	"	fsd fs9, 184(a0)\n"
	"	fsd fs10, 192(a0)\n"
	"	fsd fs11, 200(a0)\n"
	"	sd sp, 8(a0)\n"
	"	ld t0, 0(a0)\n"
	"	li t1, 2\n"
	"	fence rw, rw\n"
	"	sw t1, 0(t0)\n"
	"	ret\n"
	IL2X_GC_ASM_END("il2x_gc_native_capture")
);
#endif
#pragma GCC diagnostic pop
#endif

/*
 * For a thread il2x_gc_native_capture has nothing to write for: one the collector does not know, one
 * that is inside a blocking region already, or one that does not count as running. The words are
 * written by any such thread at any time and read by nobody.
 */
static volatile il2x_u32 il2x_gc_native_nobody_state;
static void* il2x_gc_native_nobody[2 + IL2X_GC_NATIVE_REGISTERS] = { (void*)&il2x_gc_native_nobody_state };

/* Where the thread puts aside what it left further out: it is inside a call from native code and stops for the first time there. */
IL2X_GC_PARK_NOINLINE
static void il2x_gc_native_begin_inside(il2x_gc_thread* self)
{
	if (self->stack_hi == 0) il2x_gc_stack_bounds(&self->stack_lo, &self->stack_hi);
	while (self->outer_count < self->outer_wanted) il2x_gc_park_outer_push(self);
}

/*
 * The first half of il2x_gc_native_enter: all of il2x_gc_blocking_enter but what the thread leaves and
 * the state, which il2x_gc_native_capture writes when this has returned.
 */
void** il2x_gc_native_begin(void)
{
	il2x_gc_thread* self = il2x_gc_self;
	if (self == 0) return il2x_gc_native_nobody;
	self->blocking_depth += 1u;
	if (self->blocking_depth != 1u) return il2x_gc_native_nobody;
	if (self->state != IL2X_GC_STATE_RUNNING)
	{
		il2x_gc_set_blocking(self);
		return il2x_gc_native_nobody;
	}
	if (self->outer_count != self->outer_wanted || self->stack_hi == 0) il2x_gc_native_begin_inside(self);
	self->parked_native = 1;
#if defined(IL2X_GC_STRESS)
	il2x_gc_diag_capture_frames(self->parked_frames, &self->parked_frame_count, IL2X_GC_DIAG_FRAMES, 1u);
#endif
	return &self->native_state;
}
#else
IL2X_GC_STOP_FRAME
void il2x_gc_native_enter(void)
{
	volatile char frame = 0;
	il2x_gc_blocking_enter_from(&frame);
}
#endif

/* The thread has to wait for a collection, or is inside more than one blocking region. */
IL2X_NOINLINE
static void il2x_gc_native_leave_slow(void)
{
	/* waiting out a collection calls into the system, and the caller may be about to read the error code */
#if defined(_WIN32)
	unsigned long error = GetLastError();
	il2x_gc_blocking_leave();
	SetLastError(error);
#else
	int error = errno;
	il2x_gc_blocking_leave();
	errno = error;
#endif
}

/*
 * il2x_gc_blocking_leave for the one region of a native call. As long as no collection asks the thread
 * to stop, this is the end of that function alone: the thread says that it runs and looks once more
 * (il2x_gc_set_running, il2x_gc_cooperate_after). Nothing calls the system then, so the error code the
 * native function left is as it was. A thread that reads the request before it has said anything takes
 * the whole function, which keeps it stopped until the collection is over.
 */
void il2x_gc_native_leave(void)
{
#if defined(IL2X_GC_STRESS_LEAVE_RACE) || defined(IL2X_GC_STRESS_LEAVE_RACE_OLD)
	il2x_gc_native_leave_slow();
#else
	il2x_gc_thread* self = il2x_gc_self;
	if (self == 0) return;
	if (self->blocking_depth == 1u && !il2x_gc_stop_requested)
	{
#if defined(IL2X_GC_NEG_NO_FLUSH)
		/* the read of the request is done, and the store below is on its way for a while */
		{
			volatile unsigned spins = 20000u;
			while (spins != 0u)
				spins -= 1u;
		}
		self->blocking_depth = 0u;
		self->blocking_root = 0;
		il2x_gc_set_running(self);
		return;
#else
		self->blocking_depth = 0u;
		self->blocking_root = 0;
		il2x_gc_set_running(self);
		if (!il2x_gc_stop_requested) return;
#endif
		/* a collection asked in between: stop again, with what the thread left when it went into native code */
#if defined(_WIN32)
		{
			unsigned long error = GetLastError();
			il2x_gc_cooperate_after(0);
			SetLastError(error);
		}
#else
		{
			int error = errno;
			il2x_gc_cooperate_after(0);
			errno = error;
		}
#endif
		return;
	}
	il2x_gc_native_leave_slow();
#endif
}
#endif

void il2x_gc_callback_enter(il2x_gc_callback* saved)
{
#if defined(IL2X_THREADS)
	il2x_gc_thread* self = il2x_gc_self;
	saved->blocking_root = 0;
	saved->blocking_depth = 0;
	saved->attached = 0;
	if (self == 0)
	{
		/*
		 * A thread the collector has never seen: native code started it. It stays attached when the
		 * call returns, as a thread that is outside compiled code with nothing to scan (see leave).
		 * saved lies in a function that holds no managed references, so it can be the stack end.
		 */
		if (!il2x_gc_thread_attach_below(saved))
		{
			fprintf(stderr, "PortableGC: out of memory for a thread that native code called the program on\n");
			fflush(stderr);
			abort();
		}
		self = il2x_gc_self;
		self->foreign = 1;
		saved->attached = 1;
		return;
	}

	if (self->foreign_idle)
	{
		/* the next call on a thread that native code started, which may come from higher up its stack */
		self->foreign_idle = 0;
		saved->attached = 1;
#if defined(IL2X_GC_HAS_STACK_SCAN)
		if ((size_t)(void*)saved > (size_t)self->stack_hi) self->stack_hi = (void*)saved;
#endif
	}
	else
	{
		if (self->blocking_depth == 0u) return; /* called by compiled code itself, or through [SuppressGCTransition] */
		/* the depth and the root of the blocking region the thread was called from are put back by leave */
		saved->blocking_depth = self->blocking_depth;
		saved->blocking_root = self->blocking_root;
	}

	/*
	 * Out of the blocking region, in the steps of il2x_gc_blocking_leave (see there for why SAFEPOINT
	 * comes first).
	 */
	self->blocking_depth = 0u;
	self->state = IL2X_GC_STATE_SAFEPOINT;
	while (il2x_gc_stop_requested)
		il2x_gc_yield();
	il2x_gc_set_running(self);
#if defined(IL2X_GC_HAS_STACK_SCAN)
	/*
	 * The code that went into native code is still on the stack, and what it left is the only place
	 * where the collector finds the references it holds in registers. The call that begins here stops
	 * with registers of its own, so that is put aside when it first does (il2x_gc_park_capture) and
	 * put back when the call returns (il2x_gc_callback_leave).
	 */
	if (saved->blocking_depth != 0u) self->outer_wanted += 1u;
#endif
	il2x_gc_cooperate_after(0);
#else
	saved->blocking_root = 0;
	saved->blocking_depth = 0;
	saved->attached = 0;
#endif
}

void il2x_gc_callback_leave(il2x_gc_callback* saved)
{
#if defined(IL2X_THREADS)
	il2x_gc_thread* self = il2x_gc_self;
	if (self == 0) return;

	/* an exception that leaves the call does not come here: it ends the program (il2x_callback_enter) */
	if (saved->attached)
	{
		/*
		 * The thread goes back to the native code that owns it, and no compiled code is left on its
		 * stack: it counts as stopped and has nothing to scan. Its stack is not looked at again before
		 * the next call comes in, so the thread may end without telling anybody.
		 */
		self->shadow = 0;
		self->retained = 0;
		il2x_gc_retain_set_count(self, 0);
		il2x_gc_tls_retain_count = 0;
#if defined(IL2X_GC_HAS_STACK_SCAN)
		self->parked_sp = 0;
		memset((void*)&self->parked_jmp, 0, sizeof(self->parked_jmp));
		self->parked_kept_count = 0;
#if defined(IL2X_GC_NATIVE_CAPTURE)
		self->parked_native = 0;
#endif
#endif
		self->blocking_root = 0;
		self->blocking_depth = 1u;
		self->foreign_idle = 1;
		il2x_gc_set_blocking(self);
	}
	else if (saved->blocking_depth != 0u)
	{
		/* back into the blocking region, as il2x_gc_blocking_enter goes into one */
		/*
		 * With what the thread left when it went into that region, before the state (see
		 * il2x_gc_cooperate). What it left at its stops inside the call is of no use: once native code
		 * has returned, the code that called it has its registers back and may hold its only reference
		 * to an object in one of them, and the frames in between are gone.
		 */
		self->blocking_root = saved->blocking_root;
		self->blocking_depth = saved->blocking_depth;
#if defined(IL2X_GC_HAS_STACK_SCAN)
		if (self->outer_count == self->outer_wanted) il2x_gc_park_outer_pop(self);
		self->outer_wanted -= 1u;
#endif
		il2x_gc_set_blocking(self);
	}
#else
	(void)saved;
#endif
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

void il2x_gc_stress_wait_for_stw(void)
{
	/*
	 * Kept for il2x_thread.c call sites. The real ATTACH_RACE wait lives inside
	 * il2x_gc_thread_attach (lock + re-check) so SAFEPOINT join cannot miss the epoch.
	 */
}

IL2X_GC_NOINLINE
void il2x_gc_retain_reset(il2x_gc_frame* frame)
{
	if (il2x_gc_self == 0 || frame == 0) return;
#if defined(IL2X_GC_STRESS)
	il2x_gc_diag_require_running("retain_reset");
#endif
	if (il2x_gc_self->retain_count > frame->retain_base)
		il2x_gc_retain_set_count(il2x_gc_self, frame->retain_base);
	if (il2x_gc_self->retain_count == 0) il2x_gc_self->retained = 0;
	else il2x_gc_self->retained = IL2X_GC_LOAD_PTR(&il2x_gc_self->retain_stack[il2x_gc_self->retain_count - 1]);
	il2x_gc_tls_retain_count = il2x_gc_self->retain_count;
}

IL2X_GC_NOINLINE
void il2x_gc_frame_push(il2x_gc_frame* frame)
{
	/*
	 * Link first; do not safepoint here. Callers install parameter/local slots after
	 * push (IL2X_GC_SLOT / STORE). A cooperate before that — or before the link —
	 * frees managed args that exist only in C registers after the caller's frame_pop
	 * (e.g. return SocketAddressNative.Create(address, port)). The first publish/alloc
	 * after slot install is the defined safepoint with roots present.
	 */
	if (il2x_gc_self == 0) il2x_gc_thread_attach();
#if defined(IL2X_GC_STRESS)
	il2x_gc_diag_require_running("frame_push");
#endif
	frame->previous = il2x_gc_self->shadow;
	frame->retain_base = il2x_gc_self->retain_count;
	il2x_gc_self->shadow = frame;
}

IL2X_GC_NOINLINE
void il2x_gc_frame_pop(il2x_gc_frame* frame)
{
	if (il2x_gc_self == 0) return;
#if defined(IL2X_GC_STRESS)
	il2x_gc_diag_require_running("frame_pop");
#endif
	/* Cooperate while this frame is still linked so its slots are scanned. */
	il2x_gc_cooperate();
	if (il2x_gc_self->shadow == frame) il2x_gc_self->shadow = frame->previous;
}

void* il2x_gc_emulation_current(void)
{
	return (void*)il2x_gc_self;
}

void* il2x_gc_emulation_create_mutator(void)
{
	il2x_gc_thread* thread;
#if !defined(IL2X_THREADS)
	return 0;
#else
	thread = (il2x_gc_thread*)calloc(1, sizeof(il2x_gc_thread));
	if (thread == 0) return 0;
	/* Not yet scheduled: STW must see it stopped until the scheduler activates it. */
	thread->state = IL2X_GC_STATE_BLOCKING;
#if defined(IL2X_GC_NATIVE_CAPTURE)
	thread->native_state = (void*)&thread->state;
#endif
#if defined(IL2X_GC_STRESS)
	thread->native_id = il2x_gc_native_thread_id();
#endif
#if defined(IL2X_GC_HAS_STACK_SCAN)
	/* Logical threads share the OS C stack; bounds unused under shadow-stack asm.js. */
	il2x_gc_stack_bounds(&thread->stack_lo, &thread->stack_hi);
#endif
	IL2X_GC_HEAP_LOCK();
	thread->next = il2x_gc_threads;
	il2x_gc_threads = thread;
	il2x_gc_thread_count += 1;
	IL2X_GC_HEAP_UNLOCK();
	return (void*)thread;
#endif
}

IL2X_GC_STOP_FRAME
void il2x_gc_emulation_switch(void* leaving, void* entering)
{
#if !defined(IL2X_THREADS)
	(void)leaving;
	(void)entering;
#else
	il2x_gc_thread* from = (il2x_gc_thread*)leaving;
	il2x_gc_thread* to = (il2x_gc_thread*)entering;
#if defined(IL2X_GC_HAS_STACK_SCAN)
	volatile char frame = 0;
#endif

	if (from == to)
	{
		if (to != 0) il2x_gc_self = to;
		return;
	}

	if (from != 0 && from == il2x_gc_self)
	{
		/* Keep retain_count in the thread record; TLS follows the active mutator. */
		from->retain_count = il2x_gc_tls_retain_count;
		/*
		 * Park without nesting blocking_depth: logical leave is not an OS wait region.
		 * STW walks this thread's shadow chain while it stays BLOCKING.
		 */
		if (from->blocking_depth == 0)
			il2x_gc_set_blocking(from);
	}

	il2x_gc_self = to;
	if (to == 0)
	{
		il2x_gc_tls_retain_count = 0;
		return;
	}

	il2x_gc_tls_retain_count = to->retain_count;
	if (to == il2x_gc_stw_owner)
		return;

	/*
	 * Resume like blocking_leave without depth: SAFEPOINT, wait out stop (should be clear under
	 * cooperative emulation — the collector does not switch away mid-STW), then RUNNING.
	 */
	if (to->state == IL2X_GC_STATE_BLOCKING || to->state == IL2X_GC_STATE_SAFEPOINT)
	{
		to->state = IL2X_GC_STATE_SAFEPOINT;
#if defined(IL2X_GC_HAS_STACK_SCAN)
		/* one thread of the system runs them all, so nobody reads this meanwhile */
		il2x_gc_park_capture(to, &frame);
#endif
		while (il2x_gc_stop_requested)
			il2x_gc_yield();
		il2x_gc_set_running(to);
		il2x_gc_cooperate();
	}
#endif
}

void il2x_gc_emulation_detach(void* handle)
{
#if !defined(IL2X_THREADS)
	(void)handle;
#else
	il2x_gc_thread* thread = (il2x_gc_thread*)handle;
	il2x_gc_thread** link;
	if (thread == 0) return;

	if (il2x_gc_self != thread)
		il2x_gc_emulation_switch(il2x_gc_self, thread);

	il2x_gc_cooperate();
	IL2X_GC_HEAP_LOCK();
	il2x_gc_pool_leave(thread);
	link = &il2x_gc_threads;
	while (*link != 0)
	{
		if (*link == thread)
		{
			*link = thread->next;
			il2x_gc_thread_count -= 1;
			break;
		}
		link = &(*link)->next;
	}
	free(thread->retain_stack);
#if defined(IL2X_GC_HAS_STACK_SCAN)
	free(thread->outer);
#endif
	free(thread);
	if (il2x_gc_self == thread)
	{
		il2x_gc_self = 0;
		il2x_gc_tls_retain_count = 0;
	}
	IL2X_GC_HEAP_UNLOCK();
#endif
}

void il2x_gc_emulation_trim_shadow(const void* low, const void* high)
{
	il2x_gc_frame* frame;
	if (il2x_gc_self == 0) return;
	frame = il2x_gc_self->shadow;
	if (frame == 0 || (const char*)frame < (const char*)low || (const char*)frame >= (const char*)high) return;
	while (frame != 0 && (const char*)frame >= (const char*)low && (const char*)frame < (const char*)high)
		frame = frame->previous;
	/* same as il2x_gc_unwind_shadow: the retains of the dropped frames go with them */
	il2x_gc_unwind_shadow((void*)frame);
}

void il2x_gc_emulation_retain(void* object)
{
	/*
	 * Below the retain base of every frame the thread pushes later, so no statement-end reset
	 * or frame pop drops it.
	 */
	if (il2x_gc_self != 0 && object != 0) il2x_gc_retain(object);
}
