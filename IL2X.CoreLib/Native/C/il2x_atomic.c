/*
 * IL2X atomic operations. C89 has none, so every compiler needs its own spelling:
 *
 *   GCC 4.7 and later, Clang   the __atomic builtins
 *   older GCC                  the __sync builtins
 *   Visual C++                 the _Interlocked intrinsics
 *   anything else              plain operations, which is correct as long as the program has one thread.
 *                              Programs that start threads (IL2X_THREADS) do not compile until the
 *                              compiler gets a block of its own here.
 *
 * On 32 bit targets without 64 bit atomic instructions GCC and Clang call into libatomic for the 64 bit
 * functions; add it to the libraries of the build (-latomic) when the linker asks for it.
 */
#include "il2x_atomic.h"

#if defined(IL2X_GNU_EXTENSIONS) && (defined(__clang__) || __GNUC__ > 4 || (__GNUC__ == 4 && __GNUC_MINOR__ >= 7))

il2x_i32 il2x_atomic_add_i32(il2x_i32* location, il2x_i32 value)
{
	return __atomic_add_fetch(location, value, __ATOMIC_SEQ_CST);
}

il2x_i64 il2x_atomic_add_i64(il2x_i64* location, il2x_i64 value)
{
	return __atomic_add_fetch(location, value, __ATOMIC_SEQ_CST);
}

il2x_i32 il2x_atomic_exchange_i32(il2x_i32* location, il2x_i32 value)
{
	return __atomic_exchange_n(location, value, __ATOMIC_SEQ_CST);
}

il2x_i64 il2x_atomic_exchange_i64(il2x_i64* location, il2x_i64 value)
{
	return __atomic_exchange_n(location, value, __ATOMIC_SEQ_CST);
}

void* il2x_atomic_exchange_pointer(void** location, void* value)
{
	return __atomic_exchange_n(location, value, __ATOMIC_SEQ_CST);
}

il2x_i32 il2x_atomic_compare_exchange_i32(il2x_i32* location, il2x_i32 value, il2x_i32 comparand)
{
	/* on failure the builtin stores the value it found in comparand */
	__atomic_compare_exchange_n(location, &comparand, value, 0, __ATOMIC_SEQ_CST, __ATOMIC_SEQ_CST);
	return comparand;
}

il2x_i64 il2x_atomic_compare_exchange_i64(il2x_i64* location, il2x_i64 value, il2x_i64 comparand)
{
	__atomic_compare_exchange_n(location, &comparand, value, 0, __ATOMIC_SEQ_CST, __ATOMIC_SEQ_CST);
	return comparand;
}

void* il2x_atomic_compare_exchange_pointer(void** location, void* value, void* comparand)
{
	__atomic_compare_exchange_n(location, &comparand, value, 0, __ATOMIC_SEQ_CST, __ATOMIC_SEQ_CST);
	return comparand;
}

void il2x_atomic_memory_barrier(void)
{
	__atomic_thread_fence(__ATOMIC_SEQ_CST);
}

#elif defined(IL2X_GNU_EXTENSIONS)

il2x_i32 il2x_atomic_add_i32(il2x_i32* location, il2x_i32 value)
{
	return __sync_add_and_fetch(location, value);
}

il2x_i64 il2x_atomic_add_i64(il2x_i64* location, il2x_i64 value)
{
	return __sync_add_and_fetch(location, value);
}

/* __sync_lock_test_and_set is not a full exchange on every target, so the exchanges are built from compare and swap */

il2x_i32 il2x_atomic_exchange_i32(il2x_i32* location, il2x_i32 value)
{
	il2x_i32 old;
	do old = *location; while (__sync_val_compare_and_swap(location, old, value) != old);
	return old;
}

il2x_i64 il2x_atomic_exchange_i64(il2x_i64* location, il2x_i64 value)
{
	il2x_i64 old;
	do old = *location; while (__sync_val_compare_and_swap(location, old, value) != old);
	return old;
}

void* il2x_atomic_exchange_pointer(void** location, void* value)
{
	void* old;
	do old = *location; while (__sync_val_compare_and_swap(location, old, value) != old);
	return old;
}

il2x_i32 il2x_atomic_compare_exchange_i32(il2x_i32* location, il2x_i32 value, il2x_i32 comparand)
{
	return __sync_val_compare_and_swap(location, comparand, value);
}

il2x_i64 il2x_atomic_compare_exchange_i64(il2x_i64* location, il2x_i64 value, il2x_i64 comparand)
{
	return __sync_val_compare_and_swap(location, comparand, value);
}

void* il2x_atomic_compare_exchange_pointer(void** location, void* value, void* comparand)
{
	return __sync_val_compare_and_swap(location, comparand, value);
}

void il2x_atomic_memory_barrier(void)
{
	__sync_synchronize();
}

#elif defined(IL2X_COMPILER_MSVC)

#include <intrin.h>

/* long is 32 bits wide with this compiler */

il2x_i32 il2x_atomic_add_i32(il2x_i32* location, il2x_i32 value)
{
	return (il2x_i32)_InterlockedExchangeAdd((long*)location, (long)value) + value;
}

il2x_i32 il2x_atomic_exchange_i32(il2x_i32* location, il2x_i32 value)
{
	return (il2x_i32)_InterlockedExchange((long*)location, (long)value);
}

il2x_i32 il2x_atomic_compare_exchange_i32(il2x_i32* location, il2x_i32 value, il2x_i32 comparand)
{
	return (il2x_i32)_InterlockedCompareExchange((long*)location, (long)value, (long)comparand);
}

il2x_i64 il2x_atomic_compare_exchange_i64(il2x_i64* location, il2x_i64 value, il2x_i64 comparand)
{
	return _InterlockedCompareExchange64(location, value, comparand);
}

#if defined(_M_X64) || defined(_M_ARM64)

il2x_i64 il2x_atomic_add_i64(il2x_i64* location, il2x_i64 value)
{
	return _InterlockedExchangeAdd64(location, value) + value;
}

il2x_i64 il2x_atomic_exchange_i64(il2x_i64* location, il2x_i64 value)
{
	return _InterlockedExchange64(location, value);
}

#else

/* 32 bit processors only have the 64 bit compare and swap */

il2x_i64 il2x_atomic_add_i64(il2x_i64* location, il2x_i64 value)
{
	il2x_i64 old;
	do old = *location; while (_InterlockedCompareExchange64(location, old + value, old) != old);
	return old + value;
}

il2x_i64 il2x_atomic_exchange_i64(il2x_i64* location, il2x_i64 value)
{
	il2x_i64 old;
	do old = *location; while (_InterlockedCompareExchange64(location, value, old) != old);
	return old;
}

#endif

void* il2x_atomic_exchange_pointer(void** location, void* value)
{
	return _InterlockedExchangePointer(location, value);
}

void* il2x_atomic_compare_exchange_pointer(void** location, void* value, void* comparand)
{
	return _InterlockedCompareExchangePointer(location, value, comparand);
}

void il2x_atomic_memory_barrier(void)
{
	/* every interlocked operation is a full barrier */
	long barrier = 0;
	_InterlockedExchange(&barrier, 1);
}

#else

#if defined(IL2X_THREADS)
#error "IL2X: no atomic operations known for this compiler; add them to il2x_atomic.c"
#endif

il2x_i32 il2x_atomic_add_i32(il2x_i32* location, il2x_i32 value)
{
	return *location += value;
}

il2x_i64 il2x_atomic_add_i64(il2x_i64* location, il2x_i64 value)
{
	return *location += value;
}

il2x_i32 il2x_atomic_exchange_i32(il2x_i32* location, il2x_i32 value)
{
	il2x_i32 old = *location;
	*location = value;
	return old;
}

il2x_i64 il2x_atomic_exchange_i64(il2x_i64* location, il2x_i64 value)
{
	il2x_i64 old = *location;
	*location = value;
	return old;
}

void* il2x_atomic_exchange_pointer(void** location, void* value)
{
	void* old = *location;
	*location = value;
	return old;
}

il2x_i32 il2x_atomic_compare_exchange_i32(il2x_i32* location, il2x_i32 value, il2x_i32 comparand)
{
	il2x_i32 old = *location;
	if (old == comparand) *location = value;
	return old;
}

il2x_i64 il2x_atomic_compare_exchange_i64(il2x_i64* location, il2x_i64 value, il2x_i64 comparand)
{
	il2x_i64 old = *location;
	if (old == comparand) *location = value;
	return old;
}

void* il2x_atomic_compare_exchange_pointer(void** location, void* value, void* comparand)
{
	void* old = *location;
	if (old == comparand) *location = value;
	return old;
}

void il2x_atomic_memory_barrier(void)
{
}

#endif
