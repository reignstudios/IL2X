/*
 * PortableGC helpers used by generated C when --gc portable is selected.
 * Root mode is platform-table driven: shadow-stack platforms emit precise slots here; conservative
 * platforms scan native stacks/registers in il2x_gc_portable.c (IL2X_GC_CONSERVATIVE) and skip frames.
 * Under IL2X_GC_STRESS (shadow), a report-only conservative scan can log missing roots; unmarked
 * payloads are poisoned and quarantined (never reused).
 * Content is gated on IL2X_PORTABLE_GC so an accidental merge into boehm/none single-file builds is inert.
 */
#ifndef IL2X_GC_PORTABLE_H
#define IL2X_GC_PORTABLE_H

#include "il2x_gc.h"

#if defined(IL2X_PORTABLE_GC)

/* Full il2x_type is in il2x_runtime.h; generated code includes that before marking uses these roots. */
/* once: C89 has no second typedef of a name, and both headers need this one */
#ifndef IL2X_TYPE_DECLARED
#define IL2X_TYPE_DECLARED
typedef struct il2x_type il2x_type;
#endif

/*
 * Address-taken struct locals (ContainsReferences) live in method storage registered here.
 * Prefer the type's gc_ref_offsets when a runtime type exists; otherwise ref_offsets/ref_count
 * (emitter offsetof table) mark the live fields. Writes through &local update that storage in place.
 */
typedef struct il2x_gc_typed_root
{
	void* address;
	const il2x_type* type;       /* null → use ref_offsets */
	const il2x_u32* ref_offsets; /* byte offsets from address; used when type is null */
	il2x_u32 ref_count;
} il2x_gc_typed_root;

typedef struct il2x_gc_frame
{
	struct il2x_gc_frame* previous;
	il2x_u32 count;
	void** slots; /* count pointers; null entries are ignored */
	il2x_u32 typed_count;
	il2x_gc_typed_root* typed; /* typed_count entries; may be null when typed_count is 0 */
	/* retain_count at frame_push; statement end / return / longjmp unwind truncate back to this. */
	unsigned retain_base;
} il2x_gc_frame;

void il2x_gc_frame_push(il2x_gc_frame* frame);
void il2x_gc_frame_pop(il2x_gc_frame* frame);

/*
 * Truncate the thread retain stack to frame->retain_base. Emitter emits IL2X_GC_RETAIN_RESET after
 * every statement and before a return-bridge retain; longjmp unwind uses the catching frame the
 * same way. The macro fast-path loads il2x_gc_tls_retain_count and skips the out-of-line call when
 * depth <= base (keeps SIMD live across statement ends). Define IL2X_GC_FORCE_RETAIN_RESET_CALL
 * (e.g. IL2X_EXTRA_CFLAGS) to always call — reproduces Vectors Clamp uninit under dense call barriers.
 */
void il2x_gc_retain_reset(il2x_gc_frame* frame);

/* Mirror of the thread retain_count for the statement-end fast path (synced on push/remove/reset). */
extern IL2X_THREAD_LOCAL unsigned il2x_gc_tls_retain_count;

/*
 * Install a managed reference into a destination (local and/or shadow slot), then drop it from the
 * retain set. Writes before cooperating so the value is rooted at the next safepoint. Used for
 * locals, fields, and array elements — retain removal is required even when heap maps already
 * cover the destination. Not a mutator write barrier for concurrent marking.
 */
void il2x_gc_publish(void** local, void** slot, void* value);

/*
 * Temporary precise root for the alloc→publish and callee-return→caller-publish bridges only.
 * Not a general root for address-taken locals (those are frame-backed). Lifetime is bounded by
 * the active frame's retain_base (statement-end / return / unwind reset); publish may drop earlier.
 * The buffer grows with nesting; never age-drops. Abort only on out-of-memory while growing.
 */
void il2x_gc_retain(void* value);

/* In-flight exception across longjmp (cleared when the catch publishes the object). */
void il2x_gc_set_thrown(void* exception);

#define IL2X_GC_SLOT(frame, index, pointer) il2x_gc_publish(0, &(frame).slots[(index)], (void*)(pointer))
#define IL2X_GC_STORE(local, frame, index, pointer) il2x_gc_publish((void**)&(local), &(frame).slots[(index)], (void*)(pointer))
#if defined(IL2X_GC_FORCE_RETAIN_RESET_CALL)
#define IL2X_GC_RETAIN_RESET(frame) il2x_gc_retain_reset(&(frame))
#else
/* No local decl: callers often expand this after labels / in C89 statement lists. */
#define IL2X_GC_RETAIN_RESET(frame) do { \
	if (il2x_gc_tls_retain_count > (frame).retain_base) il2x_gc_retain_reset(&(frame)); \
} while (0)
#endif

/*
 * Runtime C helpers that allocate more than once (or allocate while a managed pointer lives only in a C
 * local) must keep those pointers in the retain set. HOLD after each alloc/result that must survive the
 * next allocate; DROP when the value is installed into a traced location (or before return if retain
 * already covers the return bridge — prefer leaving the newest alloc on retain for the caller).
 *
 * Example: HOLD(a, alloc_atomic(...)); HOLD(b, alloc_refs(...)); install into rooted table; DROP(a); DROP(b);
 */
#define IL2X_GC_HOLD(local, expr) \
	do { (local) = (expr); il2x_gc_retain((void*)(local)); } while (0)
#define IL2X_GC_DROP(local) \
	do { il2x_gc_publish(0, 0, (void*)(local)); (local) = 0; } while (0)

/*
 * Fast path: loop polls skip a call when no collection is waiting (precise; still cooperates when flagged).
 *
 * Only a collection in a program built for threads asks anyone to stop: il2x_gc_stop_requested is written
 * under IL2X_THREADS alone (collect_world in il2x_gc_portable.c), and asm.js thread emulation is built
 * with IL2X_THREADS too. Without it the flag stays 0 for the life of the program, so the poll is nothing.
 * It has to be left out here and cannot be left to the C compiler: the read is volatile, so the compiler
 * keeps it, and a loop with a volatile read in it is not vectorized.
 */
extern volatile int il2x_gc_stop_requested;
void il2x_gc_safepoint_slow(void);
#undef il2x_gc_safepoint
#if defined(IL2X_THREADS)
#define il2x_gc_safepoint() do { if (il2x_gc_stop_requested) il2x_gc_safepoint_slow(); } while (0)
#else
#define il2x_gc_safepoint() ((void)0)
#endif

#endif /* IL2X_PORTABLE_GC */

#endif
