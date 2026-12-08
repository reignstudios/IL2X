/*
 * PortableGC: precise shadow-stack helpers used by generated C when --gc portable is selected.
 * Root discovery is exact (slots written by the emitter). Never scans native stacks or registers.
 * Content is gated on IL2X_PORTABLE_GC so a accidental merge into boehm/none single-file builds is inert.
 */
#ifndef IL2X_GC_PORTABLE_H
#define IL2X_GC_PORTABLE_H

#include "il2x_gc.h"

#if defined(IL2X_PORTABLE_GC)

typedef struct il2x_gc_frame
{
	struct il2x_gc_frame* previous;
	il2x_u32 count;
	void** slots; /* count pointers; null entries are ignored */
} il2x_gc_frame;

void il2x_gc_frame_push(il2x_gc_frame* frame);
void il2x_gc_frame_pop(il2x_gc_frame* frame);

/*
 * Publish a managed reference into a local and its shadow slot under the GC lock so a collection cannot
 * observe the store half-done. Evaluates the value once.
 */
void il2x_gc_publish(void** local, void** slot, void* value);

#define IL2X_GC_SLOT(frame, index, pointer) il2x_gc_publish(0, &(frame).slots[(index)], (void*)(pointer))
#define IL2X_GC_STORE(local, frame, index, pointer) il2x_gc_publish((void**)&(local), &(frame).slots[(index)], (void*)(pointer))

/* Fast path: loop polls skip a call when no collection is waiting (precise; still cooperates when flagged). */
extern volatile int il2x_gc_stop_requested;
void il2x_gc_safepoint_slow(void);
#undef il2x_gc_safepoint
#define il2x_gc_safepoint() do { if (il2x_gc_stop_requested) il2x_gc_safepoint_slow(); } while (0)

#endif /* IL2X_PORTABLE_GC */

#endif
