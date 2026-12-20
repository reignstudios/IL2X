/*
 * IL2X native memory support implemented on malloc, calloc, realloc and free, so it works wherever there is
 * a C heap. See il2x_memory.h.
 */
#include "il2x_memory.h"

#include <stdlib.h>
#include <string.h>

/* ---- blocks ---- */

void* il2x_memory_alloc(size_t byteCount)
{
	/* what malloc(0) returns is up to the C library; a block of one byte is a block everywhere */
	return malloc(byteCount != 0 ? byteCount : 1);
}

void* il2x_memory_alloc_zeroed(size_t elementCount, size_t elementSize)
{
	if (elementCount == 0 || elementSize == 0) return calloc(1, 1);

	/* calloc is not required to notice that the product does not fit */
	if (elementCount > (size_t)-1 / elementSize) return 0;
	return calloc(elementCount, elementSize);
}

void* il2x_memory_realloc(void* block, size_t byteCount)
{
	return realloc(block, byteCount != 0 ? byteCount : 1);
}

void il2x_memory_free(void* block)
{
	if (block != 0) free(block);
}

/* ---- aligned blocks ---- */

#if defined(_WIN32)

/*
 * The aligned blocks of the C runtime of Windows, which is what .NET uses there: a block native code got from
 * _aligned_malloc can be released by managed code and the other way around.
 */
#include <malloc.h>

void* il2x_memory_aligned_alloc(size_t byteCount, size_t alignment)
{
	if (alignment == 0 || (alignment & (alignment - 1)) != 0) return 0;
	return _aligned_malloc(byteCount != 0 ? byteCount : 1, alignment);
}

void il2x_memory_aligned_free(void* block)
{
	if (block != 0) _aligned_free(block);
}

void* il2x_memory_aligned_realloc(void* block, size_t byteCount, size_t alignment)
{
	if (alignment == 0 || (alignment & (alignment - 1)) != 0) return 0;
	return _aligned_realloc(block, byteCount != 0 ? byteCount : 1, alignment);
}

#else

/* What is stored in front of an aligned block. It is copied in and out: the place need not be aligned for it. */
typedef struct il2x_memory_aligned_header
{
	void* start;      /* the block of the C heap */
	size_t byteCount; /* size the aligned block was asked for */
} il2x_memory_aligned_header;

void* il2x_memory_aligned_alloc(size_t byteCount, size_t alignment)
{
	il2x_memory_aligned_header header;
	unsigned char* start;
	unsigned char* aligned;
	size_t extra;
	size_t misalignment;

	/* a power of two has exactly one bit set */
	if (alignment == 0 || (alignment & (alignment - 1)) != 0) return 0;

	/* the header, and up to alignment - 1 bytes to get from any address to an aligned one */
	extra = sizeof(il2x_memory_aligned_header) + (alignment - 1);
	if (extra < alignment || byteCount > (size_t)-1 - extra) return 0;

	start = (unsigned char*)malloc(byteCount + extra);
	if (start == 0) return 0;

	aligned = start + sizeof(il2x_memory_aligned_header);
	misalignment = (size_t)aligned & (alignment - 1);
	if (misalignment != 0) aligned += alignment - misalignment;

	header.start = start;
	header.byteCount = byteCount;
	memcpy(aligned - sizeof(il2x_memory_aligned_header), &header, sizeof(il2x_memory_aligned_header));
	return aligned;
}

void il2x_memory_aligned_free(void* block)
{
	il2x_memory_aligned_header header;
	if (block == 0) return;

	memcpy(&header, (unsigned char*)block - sizeof(il2x_memory_aligned_header), sizeof(il2x_memory_aligned_header));
	free(header.start);
}

void* il2x_memory_aligned_realloc(void* block, size_t byteCount, size_t alignment)
{
	il2x_memory_aligned_header header;
	void* result;

	/* realloc cannot be used: the block could move to an address where the content is no longer aligned */
	result = il2x_memory_aligned_alloc(byteCount, alignment);
	if (result == 0 || block == 0) return result;

	memcpy(&header, (unsigned char*)block - sizeof(il2x_memory_aligned_header), sizeof(il2x_memory_aligned_header));
	memcpy(result, block, header.byteCount < byteCount ? header.byteCount : byteCount);
	free(header.start);
	return result;
}

#endif

/* ---- arrays ---- */

void* il2x_memory_array_data(il2x_array* array)
{
	return IL2X_ARRAY_ELEMENTS(array);
}

il2x_i32 il2x_memory_array_value_size(il2x_array* array)
{
	const il2x_type* type = array->object.type;
	const il2x_type* elementType = type->elementType;

	if ((type->flags & IL2X_TYPE_NO_REFERENCES) == 0) return 0;
	if (elementType != 0 && (elementType->flags & IL2X_TYPE_VALUE_TYPE) == 0) return 0;
	return (il2x_i32)type->elementSize;
}

void* il2x_memory_object_data(il2x_object* object)
{
	if ((object->type->flags & IL2X_TYPE_ARRAY) != 0) return IL2X_ARRAY_ELEMENTS(object);
	return (il2x_u8*)object + sizeof(il2x_object);
}

il2x_bool il2x_memory_same_type(il2x_object* a, il2x_object* b)
{
	return (il2x_bool)(a->type == b->type);
}
