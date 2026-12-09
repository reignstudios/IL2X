/*
 * PortableGC: precise shadow-stack helpers used by generated C when --gc portable is selected.
 * Root discovery is exact (slots written by the emitter). Never scans native stacks or registers
 * for reachability. Under IL2X_GC_STRESS, a report-only conservative stack/register scan can log
 * missing roots, and unmarked payloads are poisoned and quarantined (never reused).
 * Content is gated on IL2X_PORTABLE_GC so a accidental merge into boehm/none single-file builds is inert.
 */
#ifndef IL2X_GC_PORTABLE_H
#define IL2X_GC_PORTABLE_H

#include "il2x_gc.h"

#if defined(IL2X_PORTABLE_GC)

/* Full il2x_type is in il2x_runtime.h; generated code includes that before marking uses these roots. */
typedef struct il2x_type il2x_type;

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
 * Truncate the thread retain stack to frame->retain_base. Emitter calls this after statements that
 * may have pushed retains (alloc / managed call / explicit retain), and before installing a
 * return-bridge retain. Pure non-allocating statements skip it so live SIMD values are not forced
 * across an empty call boundary. longjmp unwind uses the catching frame the same way.
 */
void il2x_gc_retain_reset(il2x_gc_frame* frame);

/*
 * Emitter may skip IL2X_GC_RETAIN_RESET when it believes nothing was retained. Under IL2X_GC_STRESS
 * every elided site still calls this: abort if retain_count > frame->retain_base (wrong "clean" —
 * leftovers the RESET would have truncated). count < base after publish is allowed; RESET is a no-op
 * then. Without stress the macro is a no-op so release builds stay free of the check call.
 */
#if defined(IL2X_GC_STRESS)
void il2x_gc_retain_elide_check(const il2x_gc_frame* frame);
#define IL2X_GC_RETAIN_ELIDE_CHECK(frame) il2x_gc_retain_elide_check(&(frame))
#else
#define IL2X_GC_RETAIN_ELIDE_CHECK(frame) ((void)0)
#endif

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
#define IL2X_GC_RETAIN_RESET(frame) il2x_gc_retain_reset(&(frame))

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

/* Fast path: loop polls skip a call when no collection is waiting (precise; still cooperates when flagged). */
extern volatile int il2x_gc_stop_requested;
void il2x_gc_safepoint_slow(void);
#undef il2x_gc_safepoint
#define il2x_gc_safepoint() do { if (il2x_gc_stop_requested) il2x_gc_safepoint_slow(); } while (0)

#endif /* IL2X_PORTABLE_GC */

#endif
