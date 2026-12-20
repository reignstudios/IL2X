/*
 * IL2X atomic operations (System.Threading.Interlocked, System.Threading.Volatile and the volatile fields of C#).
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

/* Variables of 1 and 2 bytes. One of 2 bytes lies at an even address. */
il2x_u8 il2x_atomic_exchange_u8(il2x_u8* location, il2x_u8 value);
il2x_u16 il2x_atomic_exchange_u16(il2x_u16* location, il2x_u16 value);
il2x_u8 il2x_atomic_compare_exchange_u8(il2x_u8* location, il2x_u8 value, il2x_u8 comparand);
il2x_u16 il2x_atomic_compare_exchange_u16(il2x_u16* location, il2x_u16 value, il2x_u16 comparand);

/* What was written before the call is visible to every thread after it, and the other way around. */
void il2x_atomic_memory_barrier(void);

/*
 * Keeps the processor busy for a moment without giving it up (System.Threading.Thread.SpinWait). Every
 * iteration is the instruction processors have for loops that wait for another thread (pause, yield) where
 * the compiler has a spelling for it; elsewhere it is a memory barrier, which takes about as long.
 */
void il2x_atomic_spin(il2x_i32 iterations);

/*
 * ---- volatile accesses ----
 *
 * What the volatile. prefix of IL asks for (the volatile fields of C#, System.Threading.Volatile):
 *
 *   - Every access happens where the program has it. The C compiler neither drops a read whose result it
 *     thinks it knows nor keeps a value in a register across a loop ('while (!stop) { }').
 *   - A read has acquire semantics: nothing the thread reads or writes afterwards is moved in front of it.
 *     A write has release semantics: nothing the thread read or wrote before is moved behind it. A thread
 *     that sees a flag set also sees everything the other thread wrote before it set the flag.
 *   - Values are read and written in one piece.
 *
 * A volatile qualified access in C only promises the first of these. The compiler lowers every access with
 * the volatile. prefix to a call of the matching System.Threading.Volatile method, which is one of the
 * macros below:
 *
 *   programs without threads   plain accesses: there is no other thread that could see or change anything
 *   GCC 4.7 and later, Clang   __atomic_load_n with __ATOMIC_ACQUIRE and __atomic_store_n with __ATOMIC_RELEASE
 *                              through a volatile qualified pointer. On x86 and x64 these are ordinary
 *                              moves, because the processors keep reads and writes in order themselves; on
 *                              ARM and other weakly ordered processors they are the instructions (ldar, stlr)
 *                              or barriers that give the order.
 *   Visual C++ for x86, x64    volatile qualified accesses, which this compiler never reorders
 *                              (/volatile:ms is its default for these processors)
 *   anything else              functions of il2x_atomic.c: a volatile qualified read followed by a full
 *                              memory barrier, and a barrier followed by the write
 *
 * The macros take the address as void*, the way the compiler passes addresses to native functions. Floating
 * point values and, on 32 bit processors, 64 bit integers do not fit the atomic builtins or a single move
 * everywhere; where they do not, they go through functions as well.
 */
#if !defined(IL2X_THREADS)

#define IL2X_VOLATILE_LOAD(type, address) (*(type*)(address))
#define IL2X_VOLATILE_STORE(type, address, value) (*(type*)(address) = (value))
#define IL2X_VOLATILE_FLOATS 1
#define IL2X_VOLATILE_INT64 1

#elif defined(IL2X_GNU_EXTENSIONS) && (defined(__clang__) || __GNUC__ > 4 || (__GNUC__ == 4 && __GNUC_MINOR__ >= 7))

#define IL2X_VOLATILE_LOAD(type, address) __atomic_load_n((type volatile*)(address), __ATOMIC_ACQUIRE)
#define IL2X_VOLATILE_STORE(type, address, value) __atomic_store_n((type volatile*)(address), (value), __ATOMIC_RELEASE)
#define IL2X_VOLATILE_INT64 1
/* the builtins only take integers and pointers; where the processor keeps the order, a move is all it takes */
#if defined(__i386__) || defined(__x86_64__)
#define IL2X_VOLATILE_READ_F32(address) (*(il2x_f32 volatile*)(address))
#define IL2X_VOLATILE_READ_F64(address) (*(il2x_f64 volatile*)(address))
#define IL2X_VOLATILE_WRITE_F32(address, value) (*(il2x_f32 volatile*)(address) = (value))
#define IL2X_VOLATILE_WRITE_F64(address, value) (*(il2x_f64 volatile*)(address) = (value))
#endif

#elif defined(IL2X_COMPILER_MSVC) && (defined(_M_IX86) || defined(_M_X64))

#define IL2X_VOLATILE_LOAD(type, address) (*(type volatile*)(address))
#define IL2X_VOLATILE_STORE(type, address, value) (*(type volatile*)(address) = (value))
#define IL2X_VOLATILE_FLOATS 1
#if defined(_M_X64)
#define IL2X_VOLATILE_INT64 1
#endif

#endif

#if defined(IL2X_VOLATILE_LOAD)

#define IL2X_VOLATILE_READ_I8(address) IL2X_VOLATILE_LOAD(il2x_i8, address)
#define IL2X_VOLATILE_READ_U8(address) IL2X_VOLATILE_LOAD(il2x_u8, address)
#define IL2X_VOLATILE_READ_I16(address) IL2X_VOLATILE_LOAD(il2x_i16, address)
#define IL2X_VOLATILE_READ_U16(address) IL2X_VOLATILE_LOAD(il2x_u16, address)
#define IL2X_VOLATILE_READ_I32(address) IL2X_VOLATILE_LOAD(il2x_i32, address)
#define IL2X_VOLATILE_READ_U32(address) IL2X_VOLATILE_LOAD(il2x_u32, address)
#define IL2X_VOLATILE_READ_NATIVE_INT(address) IL2X_VOLATILE_LOAD(il2x_native_int, address)
#define IL2X_VOLATILE_READ_NATIVE_UINT(address) IL2X_VOLATILE_LOAD(il2x_native_uint, address)
#define IL2X_VOLATILE_READ_POINTER(address) IL2X_VOLATILE_LOAD(void*, address)

#define IL2X_VOLATILE_WRITE_I8(address, value) IL2X_VOLATILE_STORE(il2x_i8, address, value)
#define IL2X_VOLATILE_WRITE_U8(address, value) IL2X_VOLATILE_STORE(il2x_u8, address, value)
#define IL2X_VOLATILE_WRITE_I16(address, value) IL2X_VOLATILE_STORE(il2x_i16, address, value)
#define IL2X_VOLATILE_WRITE_U16(address, value) IL2X_VOLATILE_STORE(il2x_u16, address, value)
#define IL2X_VOLATILE_WRITE_I32(address, value) IL2X_VOLATILE_STORE(il2x_i32, address, value)
#define IL2X_VOLATILE_WRITE_U32(address, value) IL2X_VOLATILE_STORE(il2x_u32, address, value)
#define IL2X_VOLATILE_WRITE_NATIVE_INT(address, value) IL2X_VOLATILE_STORE(il2x_native_int, address, value)
#define IL2X_VOLATILE_WRITE_NATIVE_UINT(address, value) IL2X_VOLATILE_STORE(il2x_native_uint, address, value)
#define IL2X_VOLATILE_WRITE_POINTER(address, value) IL2X_VOLATILE_STORE(void*, address, value)

#if defined(IL2X_VOLATILE_INT64)
#define IL2X_VOLATILE_READ_I64(address) IL2X_VOLATILE_LOAD(il2x_i64, address)
#define IL2X_VOLATILE_READ_U64(address) IL2X_VOLATILE_LOAD(il2x_u64, address)
#define IL2X_VOLATILE_WRITE_I64(address, value) IL2X_VOLATILE_STORE(il2x_i64, address, value)
#define IL2X_VOLATILE_WRITE_U64(address, value) IL2X_VOLATILE_STORE(il2x_u64, address, value)
#endif

#if defined(IL2X_VOLATILE_FLOATS)
#define IL2X_VOLATILE_READ_F32(address) IL2X_VOLATILE_LOAD(il2x_f32, address)
#define IL2X_VOLATILE_READ_F64(address) IL2X_VOLATILE_LOAD(il2x_f64, address)
#define IL2X_VOLATILE_WRITE_F32(address, value) IL2X_VOLATILE_STORE(il2x_f32, address, value)
#define IL2X_VOLATILE_WRITE_F64(address, value) IL2X_VOLATILE_STORE(il2x_f64, address, value)
#endif

#else

il2x_i8 il2x_volatile_read_i8(il2x_i8* location);
il2x_u8 il2x_volatile_read_u8(il2x_u8* location);
il2x_i16 il2x_volatile_read_i16(il2x_i16* location);
il2x_u16 il2x_volatile_read_u16(il2x_u16* location);
il2x_i32 il2x_volatile_read_i32(il2x_i32* location);
il2x_u32 il2x_volatile_read_u32(il2x_u32* location);
il2x_native_int il2x_volatile_read_native_int(il2x_native_int* location);
il2x_native_uint il2x_volatile_read_native_uint(il2x_native_uint* location);
void* il2x_volatile_read_pointer(void** location);

void il2x_volatile_write_i8(il2x_i8* location, il2x_i8 value);
void il2x_volatile_write_u8(il2x_u8* location, il2x_u8 value);
void il2x_volatile_write_i16(il2x_i16* location, il2x_i16 value);
void il2x_volatile_write_u16(il2x_u16* location, il2x_u16 value);
void il2x_volatile_write_i32(il2x_i32* location, il2x_i32 value);
void il2x_volatile_write_u32(il2x_u32* location, il2x_u32 value);
void il2x_volatile_write_native_int(il2x_native_int* location, il2x_native_int value);
void il2x_volatile_write_native_uint(il2x_native_uint* location, il2x_native_uint value);
void il2x_volatile_write_pointer(void** location, void* value);

#define IL2X_VOLATILE_READ_I8(address) il2x_volatile_read_i8((il2x_i8*)(address))
#define IL2X_VOLATILE_READ_U8(address) il2x_volatile_read_u8((il2x_u8*)(address))
#define IL2X_VOLATILE_READ_I16(address) il2x_volatile_read_i16((il2x_i16*)(address))
#define IL2X_VOLATILE_READ_U16(address) il2x_volatile_read_u16((il2x_u16*)(address))
#define IL2X_VOLATILE_READ_I32(address) il2x_volatile_read_i32((il2x_i32*)(address))
#define IL2X_VOLATILE_READ_U32(address) il2x_volatile_read_u32((il2x_u32*)(address))
#define IL2X_VOLATILE_READ_NATIVE_INT(address) il2x_volatile_read_native_int((il2x_native_int*)(address))
#define IL2X_VOLATILE_READ_NATIVE_UINT(address) il2x_volatile_read_native_uint((il2x_native_uint*)(address))
#define IL2X_VOLATILE_READ_POINTER(address) il2x_volatile_read_pointer((void**)(address))

#define IL2X_VOLATILE_WRITE_I8(address, value) il2x_volatile_write_i8((il2x_i8*)(address), value)
#define IL2X_VOLATILE_WRITE_U8(address, value) il2x_volatile_write_u8((il2x_u8*)(address), value)
#define IL2X_VOLATILE_WRITE_I16(address, value) il2x_volatile_write_i16((il2x_i16*)(address), value)
#define IL2X_VOLATILE_WRITE_U16(address, value) il2x_volatile_write_u16((il2x_u16*)(address), value)
#define IL2X_VOLATILE_WRITE_I32(address, value) il2x_volatile_write_i32((il2x_i32*)(address), value)
#define IL2X_VOLATILE_WRITE_U32(address, value) il2x_volatile_write_u32((il2x_u32*)(address), value)
#define IL2X_VOLATILE_WRITE_NATIVE_INT(address, value) il2x_volatile_write_native_int((il2x_native_int*)(address), value)
#define IL2X_VOLATILE_WRITE_NATIVE_UINT(address, value) il2x_volatile_write_native_uint((il2x_native_uint*)(address), value)
#define IL2X_VOLATILE_WRITE_POINTER(address, value) il2x_volatile_write_pointer((void**)(address), value)

#endif

#if !defined(IL2X_VOLATILE_READ_I64)
il2x_i64 il2x_volatile_read_i64(il2x_i64* location);
void il2x_volatile_write_i64(il2x_i64* location, il2x_i64 value);
#define IL2X_VOLATILE_FUNCTIONS_INT64 1
#define IL2X_VOLATILE_READ_I64(address) il2x_volatile_read_i64((il2x_i64*)(address))
#define IL2X_VOLATILE_READ_U64(address) ((il2x_u64)il2x_volatile_read_i64((il2x_i64*)(address)))
#define IL2X_VOLATILE_WRITE_I64(address, value) il2x_volatile_write_i64((il2x_i64*)(address), value)
#define IL2X_VOLATILE_WRITE_U64(address, value) il2x_volatile_write_i64((il2x_i64*)(address), (il2x_i64)(value))
#endif

#if !defined(IL2X_VOLATILE_READ_F32)
il2x_f32 il2x_volatile_read_f32(il2x_f32* location);
il2x_f64 il2x_volatile_read_f64(il2x_f64* location);
void il2x_volatile_write_f32(il2x_f32* location, il2x_f32 value);
void il2x_volatile_write_f64(il2x_f64* location, il2x_f64 value);
#define IL2X_VOLATILE_FUNCTIONS_FLOATS 1
#define IL2X_VOLATILE_READ_F32(address) il2x_volatile_read_f32((il2x_f32*)(address))
#define IL2X_VOLATILE_READ_F64(address) il2x_volatile_read_f64((il2x_f64*)(address))
#define IL2X_VOLATILE_WRITE_F32(address, value) il2x_volatile_write_f32((il2x_f32*)(address), value)
#define IL2X_VOLATILE_WRITE_F64(address, value) il2x_volatile_write_f64((il2x_f64*)(address), value)
#endif

#endif
