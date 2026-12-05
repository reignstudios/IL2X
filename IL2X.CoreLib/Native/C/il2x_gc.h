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

/* Allocates zeroed memory that may contain references to managed objects. Returns 0 when out of memory. */
void* il2x_gc_alloc(size_t size);

/* Allocates zeroed memory that never contains references to managed objects. Returns 0 when out of memory. */
void* il2x_gc_alloc_atomic(size_t size);

/*
 * Tells the collector that [start, end) is static storage that may hold references to managed objects.
 * The generated startup code registers every static field that can hold a reference.
 * Backends that discover static data on their own may ignore this.
 */
void il2x_gc_add_roots(void* start, void* end);

/* Runs a full collection if the backend supports collecting. */
void il2x_gc_collect(void);

/* Bytes currently reserved for the managed heap. */
size_t il2x_gc_heap_size(void);

#endif
