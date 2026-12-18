/*
 * IL2X native memory support (System.Runtime.InteropServices.NativeMemory and Marshal, System.Buffer).
 * Only linked into programs that use it.
 *
 * The memory comes from the C heap. The garbage collector does not manage it and does not look into it: a
 * reference to a managed object that is only stored in native memory does not keep the object alive.
 */
#ifndef IL2X_MEMORY_H
#define IL2X_MEMORY_H

#include "il2x_platform.h"
#include "il2x_runtime.h"

/* ---- blocks: every function that allocates returns 0 when there is not enough memory ---- */

/* Allocates a block that is not initialized. A block of 0 bytes is a valid block of its own. */
void* il2x_memory_alloc(size_t byteCount);

/* Allocates a block of elementCount * elementSize bytes that is zeroed. */
void* il2x_memory_alloc_zeroed(size_t elementCount, size_t elementSize);

/*
 * Changes the size of a block; the content is kept up to the smaller of both sizes. The block may move.
 * A null block is allocated. When the function fails the block stays as it is.
 */
void* il2x_memory_realloc(void* block, size_t byteCount);

/* Releases a block of il2x_memory_alloc, il2x_memory_alloc_zeroed or il2x_memory_realloc. Null is ignored. */
void il2x_memory_free(void* block);

/*
 * ---- aligned blocks ----
 * The address of an aligned block is a multiple of alignment, which must be a power of two. Aligned blocks
 * are only valid for the aligned functions and the other way around.
 *
 * On Windows these are _aligned_malloc, _aligned_realloc and _aligned_free of the C runtime, like in .NET, so
 * that native code can release a block managed code allocated and the other way around.
 *
 * Everywhere else: C89 has no aligned allocation, so a larger block of the C heap is used and the start of
 * that block and the size are kept in front of the aligned address; native code cannot release such a block.
 * The alignment is computed from the address converted to size_t, which is right wherever that conversion
 * gives the address as a number (every flat address space).
 */
void* il2x_memory_aligned_alloc(size_t byteCount, size_t alignment);
void* il2x_memory_aligned_realloc(void* block, size_t byteCount, size_t alignment);
void il2x_memory_aligned_free(void* block);

/* ---- arrays ---- */

/* Address of the first element, also of an array without elements. */
void* il2x_memory_array_data(il2x_array* array);

/* Size of one element in bytes when the elements are values without references to managed objects, otherwise 0. */
il2x_i32 il2x_memory_array_value_size(il2x_array* array);

/*
 * Address of the data of an object: the first element of an array, otherwise the memory behind the object
 * header, which is where the first field is unless that field needs more alignment than a pointer.
 */
void* il2x_memory_object_data(il2x_object* object);

/* Whether two objects, neither of them null, are of exactly the same type. */
il2x_bool il2x_memory_same_type(il2x_object* a, il2x_object* b);

#endif
