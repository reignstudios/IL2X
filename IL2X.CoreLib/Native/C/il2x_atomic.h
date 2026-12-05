/*
 * IL2X atomic operations (System.Threading.Interlocked).
 *
 * The add functions return the new value. The exchange functions return the value the location held before;
 * compare_exchange only stores the new value when the location holds the comparand.
 */
#ifndef IL2X_ATOMIC_H
#define IL2X_ATOMIC_H

#include "il2x_platform.h"

il2x_i32 il2x_atomic_add_i32(il2x_i32* location, il2x_i32 value);
il2x_i64 il2x_atomic_add_i64(il2x_i64* location, il2x_i64 value);

il2x_i32 il2x_atomic_exchange_i32(il2x_i32* location, il2x_i32 value);
il2x_i64 il2x_atomic_exchange_i64(il2x_i64* location, il2x_i64 value);
void* il2x_atomic_exchange_pointer(void** location, void* value);

il2x_i32 il2x_atomic_compare_exchange_i32(il2x_i32* location, il2x_i32 value, il2x_i32 comparand);
il2x_i64 il2x_atomic_compare_exchange_i64(il2x_i64* location, il2x_i64 value, il2x_i64 comparand);
void* il2x_atomic_compare_exchange_pointer(void** location, void* value, void* comparand);

/* What was written before the call is visible to every thread after it, and the other way around. */
void il2x_atomic_memory_barrier(void);

#endif
