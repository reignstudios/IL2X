/*
 * IL2X atomic operations. C89 has none, so every compiler needs its own spelling:
 *
 *   GCC 4.7 and later, Clang   the __atomic builtins
 *   older GCC, PNaCl           the __sync builtins (pnacl-clang rejects __atomic_add_fetch:
 *                              "cannot compile this atomic library call yet")
 *   Visual C++                 the _Interlocked intrinsics
 *   anything else              plain operations, which is correct as long as the program has one thread.
 *                              Programs that start threads (IL2X_THREADS) do not compile until the
 *                              compiler gets a block of its own here.
 *
 * On 32 bit targets without 64 bit atomic instructions GCC and Clang call into libatomic for the 64 bit
 * functions; add it to the libraries of the build (-latomic) when the linker asks for it.
 *
 * The end of the file has what does not depend on the compiler as much: the functions behind the volatile
 * accesses of il2x_atomic.h, for the compilers and types that have no macro there, and il2x_atomic_spin.
 */
#include "il2x_atomic.h"
#include "il2x_gc.h"

/*
 * WASM (and wasm2js) traps on i64/f64 atomic ops to addresses that are not 8-byte aligned.
 * IL2X class/closure layouts on ILP32 often place Int64 at offset 4 (after the type pointer),
 * and stack slots need not be 8-aligned either. Serialize unaligned 64-bit atomics with a lock.
 */
#if (defined(__EMSCRIPTEN__) || defined(__wasm__)) && defined(IL2X_THREADS) && !defined(IL2X_THREAD_EMULATION)
#include <pthread.h>
#include <stdint.h>
static pthread_mutex_t il2x_atomic_i64_unaligned_lock = PTHREAD_MUTEX_INITIALIZER;
#define IL2X_ATOMIC_I64_UNALIGNED_LOCK() pthread_mutex_lock(&il2x_atomic_i64_unaligned_lock)
#define IL2X_ATOMIC_I64_UNALIGNED_UNLOCK() pthread_mutex_unlock(&il2x_atomic_i64_unaligned_lock)
#define IL2X_ATOMIC_I64_IS_ALIGNED(p) ((((uintptr_t)(const void*)(p)) & 7u) == 0u)
#elif defined(__EMSCRIPTEN__) || defined(__wasm__)
#include <stdint.h>
/* Single-OS-thread wasm/asm.js (including IL2X_THREAD_EMULATION): no lock needed. */
#define IL2X_ATOMIC_I64_UNALIGNED_LOCK() ((void)0)
#define IL2X_ATOMIC_I64_UNALIGNED_UNLOCK() ((void)0)
#define IL2X_ATOMIC_I64_IS_ALIGNED(p) ((((uintptr_t)(const void*)(p)) & 7u) == 0u)
#endif

#if defined(IL2X_GNU_EXTENSIONS) && !defined(__pnacl__) && (defined(__clang__) || __GNUC__ > 4 || (__GNUC__ == 4 && __GNUC_MINOR__ >= 7))

il2x_i32 il2x_atomic_add_i32(il2x_i32* location, il2x_i32 value)
{
	return __atomic_add_fetch(location, value, __ATOMIC_SEQ_CST);
}

il2x_i64 il2x_atomic_add_i64(il2x_i64* location, il2x_i64 value)
{
#if defined(IL2X_ATOMIC_I64_IS_ALIGNED)
	if (!IL2X_ATOMIC_I64_IS_ALIGNED(location))
	{
		il2x_i64 result;
		IL2X_ATOMIC_I64_UNALIGNED_LOCK();
		result = (*location += value);
		IL2X_ATOMIC_I64_UNALIGNED_UNLOCK();
		return result;
	}
#endif
	return __atomic_add_fetch(location, value, __ATOMIC_SEQ_CST);
}

il2x_i32 il2x_atomic_exchange_i32(il2x_i32* location, il2x_i32 value)
{
	return __atomic_exchange_n(location, value, __ATOMIC_SEQ_CST);
}

il2x_i64 il2x_atomic_exchange_i64(il2x_i64* location, il2x_i64 value)
{
#if defined(IL2X_ATOMIC_I64_IS_ALIGNED)
	if (!IL2X_ATOMIC_I64_IS_ALIGNED(location))
	{
		il2x_i64 old;
		IL2X_ATOMIC_I64_UNALIGNED_LOCK();
		old = *location;
		*location = value;
		IL2X_ATOMIC_I64_UNALIGNED_UNLOCK();
		return old;
	}
#endif
	return __atomic_exchange_n(location, value, __ATOMIC_SEQ_CST);
}

void* il2x_atomic_exchange_pointer(void** location, void* value)
{
	return __atomic_exchange_n(location, value, __ATOMIC_SEQ_CST);
}

/*
 * Native Client for x86-64: the compare and exchange functions are never part of the function that calls
 * them. Where one is (a program in one file, where the compiler sees both), the Clang 3.7 of the SDK keeps
 * the flags of the processor after "lock cmpxchg" with LAHF when the code uses both the value that was found
 * and whether the exchange happened. The sel_ldr that runs the programs on Windows (pepper_37) does not
 * allow LAHF in 64 bit code and the program stops on it (a privileged instruction, 0xC0000096).
 * On their own the functions only return the value, so there are no flags to keep.
 */
#if defined(__native_client__)
#define IL2X_ATOMIC_COMPARE_EXCHANGE __attribute__((noinline))
#else
#define IL2X_ATOMIC_COMPARE_EXCHANGE
#endif

IL2X_ATOMIC_COMPARE_EXCHANGE il2x_i32 il2x_atomic_compare_exchange_i32(il2x_i32* location, il2x_i32 value, il2x_i32 comparand)
{
	/* on failure the builtin stores the value it found in comparand */
	__atomic_compare_exchange_n(location, &comparand, value, 0, __ATOMIC_SEQ_CST, __ATOMIC_SEQ_CST);
	return comparand;
}

IL2X_ATOMIC_COMPARE_EXCHANGE il2x_i64 il2x_atomic_compare_exchange_i64(il2x_i64* location, il2x_i64 value, il2x_i64 comparand)
{
#if defined(IL2X_ATOMIC_I64_IS_ALIGNED)
	if (!IL2X_ATOMIC_I64_IS_ALIGNED(location))
	{
		il2x_i64 old;
		IL2X_ATOMIC_I64_UNALIGNED_LOCK();
		old = *location;
		if (old == comparand) *location = value;
		IL2X_ATOMIC_I64_UNALIGNED_UNLOCK();
		return old;
	}
#endif
	__atomic_compare_exchange_n(location, &comparand, value, 0, __ATOMIC_SEQ_CST, __ATOMIC_SEQ_CST);
	return comparand;
}

IL2X_ATOMIC_COMPARE_EXCHANGE void* il2x_atomic_compare_exchange_pointer(void** location, void* value, void* comparand)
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

/* ---- volatile accesses that are functions (see il2x_atomic.h) ---- */

#if !defined(IL2X_VOLATILE_LOAD)

/* A full barrier is more than the access needs, and it is what every compiler above has. */
#define IL2X_VOLATILE_FUNCTIONS(name, type) \
	type il2x_volatile_read_##name(type* location) \
	{ \
		type value = *(type volatile*)location; \
		il2x_atomic_memory_barrier(); \
		return value; \
	} \
	void il2x_volatile_write_##name(type* location, type value) \
	{ \
		il2x_atomic_memory_barrier(); \
		*(type volatile*)location = value; \
	}

IL2X_VOLATILE_FUNCTIONS(i8, il2x_i8)
IL2X_VOLATILE_FUNCTIONS(u8, il2x_u8)
IL2X_VOLATILE_FUNCTIONS(i16, il2x_i16)
IL2X_VOLATILE_FUNCTIONS(u16, il2x_u16)
IL2X_VOLATILE_FUNCTIONS(i32, il2x_i32)
IL2X_VOLATILE_FUNCTIONS(u32, il2x_u32)
IL2X_VOLATILE_FUNCTIONS(native_int, il2x_native_int)
IL2X_VOLATILE_FUNCTIONS(native_uint, il2x_native_uint)

void* il2x_volatile_read_pointer(void** location)
{
	void* value = *(void* volatile*)location;
	il2x_atomic_memory_barrier();
	return value;
}

void il2x_volatile_write_pointer(void** location, void* value)
{
	il2x_atomic_memory_barrier();
	*(void* volatile*)location = value;
}

#endif

#if defined(IL2X_VOLATILE_FUNCTIONS_INT64)

/* in one piece on 32 bit processors as well, and with a full barrier */

il2x_i64 il2x_volatile_read_i64(il2x_i64* location)
{
	return il2x_atomic_compare_exchange_i64(location, 0, 0);
}

void il2x_volatile_write_i64(il2x_i64* location, il2x_i64 value)
{
	il2x_atomic_exchange_i64(location, value);
}

#endif

#if defined(IL2X_VOLATILE_FUNCTIONS_FLOATS)
#if defined(IL2X_GNU_EXTENSIONS) && (defined(__clang__) || __GNUC__ > 4 || (__GNUC__ == 4 && __GNUC_MINOR__ >= 7))

/* the builtins for values of any type */

il2x_f32 il2x_volatile_read_f32(il2x_f32* location)
{
	il2x_f32 value;
	__atomic_load(location, &value, __ATOMIC_ACQUIRE);
	return value;
}

il2x_f64 il2x_volatile_read_f64(il2x_f64* location)
{
	il2x_f64 value;
#if defined(IL2X_ATOMIC_I64_IS_ALIGNED)
	if (!IL2X_ATOMIC_I64_IS_ALIGNED(location))
	{
		IL2X_ATOMIC_I64_UNALIGNED_LOCK();
		value = *location;
		IL2X_ATOMIC_I64_UNALIGNED_UNLOCK();
		return value;
	}
#endif
	__atomic_load(location, &value, __ATOMIC_ACQUIRE);
	return value;
}

void il2x_volatile_write_f32(il2x_f32* location, il2x_f32 value)
{
	__atomic_store(location, &value, __ATOMIC_RELEASE);
}

void il2x_volatile_write_f64(il2x_f64* location, il2x_f64 value)
{
#if defined(IL2X_ATOMIC_I64_IS_ALIGNED)
	if (!IL2X_ATOMIC_I64_IS_ALIGNED(location))
	{
		IL2X_ATOMIC_I64_UNALIGNED_LOCK();
		*location = value;
		IL2X_ATOMIC_I64_UNALIGNED_UNLOCK();
		return;
	}
#endif
	__atomic_store(location, &value, __ATOMIC_RELEASE);
}

#else

il2x_f32 il2x_volatile_read_f32(il2x_f32* location)
{
	il2x_f32 value = *(il2x_f32 volatile*)location;
	il2x_atomic_memory_barrier();
	return value;
}

il2x_f64 il2x_volatile_read_f64(il2x_f64* location)
{
	il2x_f64 value = *(il2x_f64 volatile*)location;
	il2x_atomic_memory_barrier();
	return value;
}

void il2x_volatile_write_f32(il2x_f32* location, il2x_f32 value)
{
	il2x_atomic_memory_barrier();
	*(il2x_f32 volatile*)location = value;
}

void il2x_volatile_write_f64(il2x_f64* location, il2x_f64 value)
{
	il2x_atomic_memory_barrier();
	*(il2x_f64 volatile*)location = value;
}

#endif
#endif

/* ---- spinning ---- */

/*
 * NaCl's clang reports x86_64 but rejects __builtin_ia32_pause (and the pause insn is not in the NaCl
 * x86-64 ISA whitelist). Prefer a compiler barrier there.
 */
#if defined(__native_client__)
#define IL2X_ATOMIC_PAUSE() il2x_atomic_memory_barrier()
#elif defined(IL2X_GNU_EXTENSIONS) && (defined(__i386__) || defined(__x86_64__))
#define IL2X_ATOMIC_PAUSE() __builtin_ia32_pause()
#elif defined(IL2X_GNU_EXTENSIONS) && (defined(__aarch64__) || (defined(__arm__) && defined(__ARM_ARCH) && __ARM_ARCH >= 7))
#define IL2X_ATOMIC_PAUSE() __asm__ __volatile__("yield")
#elif defined(IL2X_COMPILER_MSVC) && (defined(_M_IX86) || defined(_M_X64))
#define IL2X_ATOMIC_PAUSE() _mm_pause()
#elif defined(IL2X_COMPILER_MSVC) && (defined(_M_ARM) || defined(_M_ARM64))
#define IL2X_ATOMIC_PAUSE() __yield()
#else
#define IL2X_ATOMIC_PAUSE() il2x_atomic_memory_barrier()
#endif

void il2x_atomic_spin(il2x_i32 iterations)
{
	il2x_i32 i;
	for (i = 0; i < iterations; ++i)
	{
		IL2X_ATOMIC_PAUSE();
		/* SpinWait busy steps must still observe STW (no managed back-edge inside this native loop). */
		if ((i & 15) == 0) il2x_gc_safepoint();
	}
}
