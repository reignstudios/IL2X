/*
 * IL2X GC backend: Boehm-Demers-Weiser conservative collector (3rdParty/bdwgc).
 */
#include "il2x_gc.h"

#include <string.h>
#include <gc.h>

void il2x_gc_init(void)
{
	GC_INIT();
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
