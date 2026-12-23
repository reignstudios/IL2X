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
 * Variables of 1 and 2 bytes have a part of their own behind the blocks of the compilers: not every
 * processor has instructions for these sizes, and the compilers say whether theirs does.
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

/*
 * A value at an address that is not a multiple of its size: a field of a struct with Pack = 1, reached with
 * Interlocked (PackedFieldRefs). The atomic instructions of x86 take any address. Those of the other
 * processors do not: RISC-V ends the program (amoadd.w, lr/sc: SIGSEGV on Linux), and so does ARM without
 * LSE2. There such a value is changed under one lock for all of them, read and written byte by byte. Every
 * Interlocked call on the address takes the lock, so the calls are one step for each other; a plain read
 * or write of the field next to them is not held back, as it is not on x86 either.
 */
#if !defined(__i386__) && !defined(__x86_64__) && !defined(__EMSCRIPTEN__) && !defined(__wasm__)
#include <string.h>
#define IL2X_ATOMIC_UNALIGNED_BY_LOCK 1
#define IL2X_ATOMIC_IS_UNALIGNED(location, type) ((((size_t)(const void*)(location)) & (sizeof(type) - 1)) != 0)
static il2x_i32 il2x_atomic_unaligned_busy;

static void il2x_atomic_unaligned_enter(void)
{
	while (__atomic_exchange_n(&il2x_atomic_unaligned_busy, 1, __ATOMIC_ACQUIRE) != 0)
	{
		while (__atomic_load_n(&il2x_atomic_unaligned_busy, __ATOMIC_RELAXED) != 0) { }
	}
}

static void il2x_atomic_unaligned_leave(void)
{
	__atomic_store_n(&il2x_atomic_unaligned_busy, 0, __ATOMIC_RELEASE);
}

/* The value the location held; it holds value afterwards, if compare is 0 or it held comparand. size is 4 or 8. */
static il2x_u64 il2x_atomic_unaligned_exchange(void* location, size_t size, il2x_u64 value, int compare, il2x_u64 comparand)
{
	il2x_u64 old64 = 0;
	il2x_u32 old32 = 0;
	il2x_u32 value32 = (il2x_u32)value;
	il2x_u64 old;

	il2x_atomic_unaligned_enter();
	if (size == sizeof(il2x_u32))
	{
		memcpy(&old32, location, sizeof(old32));
		old = old32;
		if (!compare || old32 == (il2x_u32)comparand) memcpy(location, &value32, sizeof(value32));
	}
	else
	{
		memcpy(&old64, location, sizeof(old64));
		old = old64;
		if (!compare || old64 == comparand) memcpy(location, &value, sizeof(value));
	}
	il2x_atomic_unaligned_leave();
	return old;
}

/* The new value of the location. */
static il2x_u64 il2x_atomic_unaligned_add(void* location, size_t size, il2x_u64 value)
{
	il2x_u64 sum64 = 0;
	il2x_u32 sum32 = 0;

	il2x_atomic_unaligned_enter();
	if (size == sizeof(il2x_u32))
	{
		memcpy(&sum32, location, sizeof(sum32));
		sum32 = (il2x_u32)(sum32 + (il2x_u32)value);
		memcpy(location, &sum32, sizeof(sum32));
		sum64 = sum32;
	}
	else
	{
		memcpy(&sum64, location, sizeof(sum64));
		sum64 += value;
		memcpy(location, &sum64, sizeof(sum64));
	}
	il2x_atomic_unaligned_leave();
	return sum64;
}
#endif

il2x_i32 il2x_atomic_add_i32(il2x_i32* location, il2x_i32 value)
{
#if defined(IL2X_ATOMIC_UNALIGNED_BY_LOCK)
	if (IL2X_ATOMIC_IS_UNALIGNED(location, il2x_i32)) return (il2x_i32)(il2x_u32)il2x_atomic_unaligned_add(location, sizeof(il2x_i32), (il2x_u32)value);
#endif
	return __atomic_add_fetch(location, value, __ATOMIC_SEQ_CST);
}

il2x_i64 il2x_atomic_add_i64(il2x_i64* location, il2x_i64 value)
{
#if defined(IL2X_ATOMIC_UNALIGNED_BY_LOCK)
	if (IL2X_ATOMIC_IS_UNALIGNED(location, il2x_i64)) return (il2x_i64)il2x_atomic_unaligned_add(location, sizeof(il2x_i64), (il2x_u64)value);
#endif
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
#if defined(IL2X_ATOMIC_UNALIGNED_BY_LOCK)
	if (IL2X_ATOMIC_IS_UNALIGNED(location, il2x_i32)) return (il2x_i32)(il2x_u32)il2x_atomic_unaligned_exchange(location, sizeof(il2x_i32), (il2x_u32)value, 0, 0);
#endif
	return __atomic_exchange_n(location, value, __ATOMIC_SEQ_CST);
}

il2x_i64 il2x_atomic_exchange_i64(il2x_i64* location, il2x_i64 value)
{
#if defined(IL2X_ATOMIC_UNALIGNED_BY_LOCK)
	if (IL2X_ATOMIC_IS_UNALIGNED(location, il2x_i64)) return (il2x_i64)il2x_atomic_unaligned_exchange(location, sizeof(il2x_i64), (il2x_u64)value, 0, 0);
#endif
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
#if defined(IL2X_ATOMIC_UNALIGNED_BY_LOCK)
	if (IL2X_ATOMIC_IS_UNALIGNED(location, void*)) return (void*)(size_t)il2x_atomic_unaligned_exchange(location, sizeof(void*), (il2x_u64)(size_t)value, 0, 0);
#endif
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
#if defined(IL2X_ATOMIC_UNALIGNED_BY_LOCK)
	if (IL2X_ATOMIC_IS_UNALIGNED(location, il2x_i32)) return (il2x_i32)(il2x_u32)il2x_atomic_unaligned_exchange(location, sizeof(il2x_i32), (il2x_u32)value, 1, (il2x_u32)comparand);
#endif
	/* on failure the builtin stores the value it found in comparand */
	__atomic_compare_exchange_n(location, &comparand, value, 0, __ATOMIC_SEQ_CST, __ATOMIC_SEQ_CST);
	return comparand;
}

IL2X_ATOMIC_COMPARE_EXCHANGE il2x_i64 il2x_atomic_compare_exchange_i64(il2x_i64* location, il2x_i64 value, il2x_i64 comparand)
{
#if defined(IL2X_ATOMIC_UNALIGNED_BY_LOCK)
	if (IL2X_ATOMIC_IS_UNALIGNED(location, il2x_i64)) return (il2x_i64)il2x_atomic_unaligned_exchange(location, sizeof(il2x_i64), (il2x_u64)value, 1, (il2x_u64)comparand);
#endif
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
#if defined(IL2X_ATOMIC_UNALIGNED_BY_LOCK)
	if (IL2X_ATOMIC_IS_UNALIGNED(location, void*)) return (void*)(size_t)il2x_atomic_unaligned_exchange(location, sizeof(void*), (il2x_u64)(size_t)value, 1, (il2x_u64)(size_t)comparand);
#endif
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

/* ---- variables of 1 and 2 bytes ---- */

/*
 * IL2X_ATOMIC_SMALL_AS_PARTS, defined for a build, takes the last of the blocks below with any compiler. It
 * is there to try that block with a compiler that has the operations.
 */
#if defined(IL2X_ATOMIC_SMALL_AS_PARTS)
#define IL2X_ATOMIC_SMALL_PARTS 1
#elif defined(IL2X_GNU_EXTENSIONS) && !defined(__pnacl__) && (defined(__clang__) || __GNUC__ > 4 || (__GNUC__ == 4 && __GNUC_MINOR__ >= 7))
/*
 * The builtins exist for every size, and call into libatomic where the processor has no instruction. The
 * x86 processors have them. For the others the compiler says so with 2 ("always lock free"); Clang has
 * the macros of GCC only when it does not imitate Visual C++, and its own always.
 */
#if defined(__i386__) || defined(__x86_64__)
#define IL2X_ATOMIC_SMALL_ATOMIC 1
#elif defined(__GCC_ATOMIC_CHAR_LOCK_FREE) && __GCC_ATOMIC_CHAR_LOCK_FREE == 2 && defined(__GCC_ATOMIC_SHORT_LOCK_FREE) && __GCC_ATOMIC_SHORT_LOCK_FREE == 2
#define IL2X_ATOMIC_SMALL_ATOMIC 1
#elif defined(__CLANG_ATOMIC_CHAR_LOCK_FREE) && __CLANG_ATOMIC_CHAR_LOCK_FREE == 2 && defined(__CLANG_ATOMIC_SHORT_LOCK_FREE) && __CLANG_ATOMIC_SHORT_LOCK_FREE == 2
#define IL2X_ATOMIC_SMALL_ATOMIC 1
#else
#define IL2X_ATOMIC_SMALL_PARTS 1
#endif
#elif defined(IL2X_GNU_EXTENSIONS)
/* PNaCl has the operations for every size in its portable code; its Clang does not define the macros */
#if defined(__pnacl__) || (defined(__GCC_HAVE_SYNC_COMPARE_AND_SWAP_1) && defined(__GCC_HAVE_SYNC_COMPARE_AND_SWAP_2))
#define IL2X_ATOMIC_SMALL_SYNC 1
#else
#define IL2X_ATOMIC_SMALL_PARTS 1
#endif
#elif defined(IL2X_COMPILER_MSVC)
#define IL2X_ATOMIC_SMALL_INTERLOCKED 1
#endif

#if defined(IL2X_ATOMIC_SMALL_ATOMIC)

il2x_u8 il2x_atomic_exchange_u8(il2x_u8* location, il2x_u8 value)
{
	return __atomic_exchange_n(location, value, __ATOMIC_SEQ_CST);
}

il2x_u16 il2x_atomic_exchange_u16(il2x_u16* location, il2x_u16 value)
{
	return __atomic_exchange_n(location, value, __ATOMIC_SEQ_CST);
}

IL2X_ATOMIC_COMPARE_EXCHANGE il2x_u8 il2x_atomic_compare_exchange_u8(il2x_u8* location, il2x_u8 value, il2x_u8 comparand)
{
	__atomic_compare_exchange_n(location, &comparand, value, 0, __ATOMIC_SEQ_CST, __ATOMIC_SEQ_CST);
	return comparand;
}

IL2X_ATOMIC_COMPARE_EXCHANGE il2x_u16 il2x_atomic_compare_exchange_u16(il2x_u16* location, il2x_u16 value, il2x_u16 comparand)
{
	__atomic_compare_exchange_n(location, &comparand, value, 0, __ATOMIC_SEQ_CST, __ATOMIC_SEQ_CST);
	return comparand;
}

#elif defined(IL2X_ATOMIC_SMALL_SYNC)

il2x_u8 il2x_atomic_exchange_u8(il2x_u8* location, il2x_u8 value)
{
	il2x_u8 old;
	do old = *location; while (__sync_val_compare_and_swap(location, old, value) != old);
	return old;
}

il2x_u16 il2x_atomic_exchange_u16(il2x_u16* location, il2x_u16 value)
{
	il2x_u16 old;
	do old = *location; while (__sync_val_compare_and_swap(location, old, value) != old);
	return old;
}

il2x_u8 il2x_atomic_compare_exchange_u8(il2x_u8* location, il2x_u8 value, il2x_u8 comparand)
{
	return __sync_val_compare_and_swap(location, comparand, value);
}

il2x_u16 il2x_atomic_compare_exchange_u16(il2x_u16* location, il2x_u16 value, il2x_u16 comparand)
{
	return __sync_val_compare_and_swap(location, comparand, value);
}

#elif defined(IL2X_ATOMIC_SMALL_INTERLOCKED)

il2x_u8 il2x_atomic_exchange_u8(il2x_u8* location, il2x_u8 value)
{
	return (il2x_u8)_InterlockedExchange8((char*)location, (char)value);
}

il2x_u16 il2x_atomic_exchange_u16(il2x_u16* location, il2x_u16 value)
{
	return (il2x_u16)_InterlockedExchange16((short*)location, (short)value);
}

il2x_u8 il2x_atomic_compare_exchange_u8(il2x_u8* location, il2x_u8 value, il2x_u8 comparand)
{
	return (il2x_u8)_InterlockedCompareExchange8((char*)location, (char)value, (char)comparand);
}

il2x_u16 il2x_atomic_compare_exchange_u16(il2x_u16* location, il2x_u16 value, il2x_u16 comparand)
{
	return (il2x_u16)_InterlockedCompareExchange16((short*)location, (short)value, (short)comparand);
}

#elif defined(IL2X_ATOMIC_SMALL_PARTS)

/*
 * No operation of these sizes: the variable is replaced as a part of the 4 bytes it lies in. Those are read,
 * the part is replaced, and they are stored when they still hold what was read; otherwise again. The bytes
 * beside the variable are stored as they were read and only when no thread changed them, so they never
 * change. The 4 bytes begin at an address that is a multiple of 4, where every memory the variable can lie
 * in has 4 bytes.
 *
 * The 4 bytes are more than the variable the caller named. A compiler that sees the caller together with
 * this function (a program in one file, link time optimization) knows how large that variable is, and what
 * it makes of an access beyond it is anything: Clang left a loop that never ended. The address therefore
 * goes through a volatile variable, behind which the compiler does not know what it points to.
 *
 * compare is 0 for an exchange. Returns what the variable held before.
 */
static il2x_u32 il2x_atomic_replace_part(void* location, il2x_u32 value, il2x_u32 comparand, int size, int compare)
{
	static const il2x_u32 one = 1;
	void* volatile unknown = location;
	il2x_u8* address = (il2x_u8*)unknown;
	int offset = (int)((il2x_native_uint)address & 3u);
	il2x_i32* word = (il2x_i32*)(address - offset);
	/* where the bits of the variable are in the number: the byte order of the processor decides */
	int shift = (*(const il2x_u8*)&one != 0 ? offset : 4 - size - offset) * 8;
	il2x_u32 mask = (size == 1 ? 0xFFu : 0xFFFFu) << shift;

	for (;;)
	{
		il2x_u32 seen = (il2x_u32)*(il2x_i32 volatile*)word;
		il2x_u32 held = (seen & mask) >> shift;
		il2x_u32 replaced = (seen & ~mask) | (value << shift);
		if (compare && held != comparand) return held;
		if (il2x_atomic_compare_exchange_i32(word, (il2x_i32)replaced, (il2x_i32)seen) == (il2x_i32)seen) return held;
	}
}

il2x_u8 il2x_atomic_exchange_u8(il2x_u8* location, il2x_u8 value)
{
	return (il2x_u8)il2x_atomic_replace_part(location, value, 0, 1, 0);
}

il2x_u16 il2x_atomic_exchange_u16(il2x_u16* location, il2x_u16 value)
{
	return (il2x_u16)il2x_atomic_replace_part(location, value, 0, 2, 0);
}

il2x_u8 il2x_atomic_compare_exchange_u8(il2x_u8* location, il2x_u8 value, il2x_u8 comparand)
{
	return (il2x_u8)il2x_atomic_replace_part(location, value, comparand, 1, 1);
}

il2x_u16 il2x_atomic_compare_exchange_u16(il2x_u16* location, il2x_u16 value, il2x_u16 comparand)
{
	return (il2x_u16)il2x_atomic_replace_part(location, value, comparand, 2, 1);
}

#else

/* a compiler without atomic operations: the program has one thread */

il2x_u8 il2x_atomic_exchange_u8(il2x_u8* location, il2x_u8 value)
{
	il2x_u8 old = *location;
	*location = value;
	return old;
}

il2x_u16 il2x_atomic_exchange_u16(il2x_u16* location, il2x_u16 value)
{
	il2x_u16 old = *location;
	*location = value;
	return old;
}

il2x_u8 il2x_atomic_compare_exchange_u8(il2x_u8* location, il2x_u8 value, il2x_u8 comparand)
{
	il2x_u8 old = *location;
	if (old == comparand) *location = value;
	return old;
}

il2x_u16 il2x_atomic_compare_exchange_u16(il2x_u16* location, il2x_u16 value, il2x_u16 comparand)
{
	il2x_u16 old = *location;
	if (old == comparand) *location = value;
	return old;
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
