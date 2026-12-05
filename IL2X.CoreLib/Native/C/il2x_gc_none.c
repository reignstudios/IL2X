/*
 * IL2X GC backend: none. Memory comes from the C heap and is never reclaimed.
 * Useful for short lived programs, for bring-up on a new platform and to tell GC bugs from compiler bugs.
 */
#include "il2x_gc.h"

#include <stdlib.h>

static size_t il2x_gc_none_allocated;

void il2x_gc_init(void)
{
}

void il2x_gc_shutdown(void)
{
}

void* il2x_gc_alloc(size_t size)
{
	void* memory = calloc(1, size != 0 ? size : 1);
	if (memory != 0) il2x_gc_none_allocated += size;
	return memory;
}

void* il2x_gc_alloc_atomic(size_t size)
{
	return il2x_gc_alloc(size);
}

void il2x_gc_add_roots(void* start, void* end)
{
	(void)start;
	(void)end;
}

void il2x_gc_collect(void)
{
}

size_t il2x_gc_heap_size(void)
{
	return il2x_gc_none_allocated;
}
