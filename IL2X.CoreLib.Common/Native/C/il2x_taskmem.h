/*
 * IL2X memory that managed and native code hand to each other (System.Runtime.InteropServices.Marshal):
 * a block one side allocates and the other side releases, which only works when both use the same allocator.
 * Only linked into programs that use it.
 *
 * The allocators are the ones .NET uses on each system:
 *
 *   Windows        task memory is the COM task allocator (CoTaskMemAlloc, CoTaskMemRealloc, CoTaskMemFree of
 *                  ole32.dll), local memory is LocalAlloc, LocalReAlloc and LocalFree of kernel32.dll.
 *                  ole32.dll is loaded when task memory is used for the first time and is not linked.
 *   anything else  both are the C heap: malloc, realloc and free.
 */
#ifndef IL2X_TASKMEM_H
#define IL2X_TASKMEM_H

#include "il2x_platform.h"

/* ---- task memory: Marshal.AllocCoTaskMem and what the marshalling of P/Invoke hands over ---- */

/* Allocates a block that is not initialized. Returns 0 when there is not enough memory. */
void* il2x_taskmem_alloc(size_t byteCount);

/*
 * Changes the size of a block, which may move; a null block is allocated. Returns 0 when there is not enough
 * memory, and the block stays as it is then. On Windows a size of 0 releases the block and returns 0.
 */
void* il2x_taskmem_realloc(void* block, size_t byteCount);

/* Releases a block. Null is ignored, and so is a value below 64K on Windows (an atom, not an address). */
void il2x_taskmem_free(void* block);

/* ---- local memory: Marshal.AllocHGlobal ---- */

void* il2x_taskmem_local_alloc(size_t byteCount);

/* The block must not be null. Returns 0 when there is not enough memory, and the block stays as it is then. */
void* il2x_taskmem_local_realloc(void* block, size_t byteCount);

/* Releases a block. Null is ignored, and so is a value below 64K on Windows. */
void il2x_taskmem_local_free(void* block);

#endif
