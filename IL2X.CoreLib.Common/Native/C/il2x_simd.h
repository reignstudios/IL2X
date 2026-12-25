/*
 * IL2X SIMD support: the vector types and intrinsics of the C compiler.
 *
 * This header is only part of programs published for a SIMD level with hardware intrinsics. Such code
 * is specific to a CPU family by design; programs published with '--simd-level none' never include it and stay
 * portable C89.
 *
 * The methods of the hardware intrinsic classes of IL2X.CoreLib.C (System.Runtime.Intrinsics.X86.Sse2, ...) are
 * mapped directly to the intrinsic functions declared by the compiler headers included here. Managed vectors
 * (Vector128<T>, Vector256<T>) are ordinary structs in generated code. Where one is passed to an intrinsic, the
 * functions defined by the IL2X_SIMD_VECTOR_* macros below load it into a register of the type the intrinsic
 * takes, and store the result back. The loads and stores are unaligned, so vectors may live anywhere; the
 * compilers remove them where a value stays in a register.
 */
#ifndef IL2X_SIMD_H
#define IL2X_SIMD_H

#include "il2x_platform.h"

#if defined(__x86_64__) || defined(_M_X64) || defined(__i386__) || defined(_M_IX86)
#define IL2X_SIMD_X86 1
#if defined(IL2X_COMPILER_MSVC)
#include <intrin.h>
#else
#include <immintrin.h>
#endif
#elif defined(__aarch64__) || defined(_M_ARM64) || defined(__arm__) || defined(_M_ARM)
#define IL2X_SIMD_ARM 1
#if defined(__aarch64__) || defined(_M_ARM64)
#define IL2X_SIMD_ARM64 1
#endif
#if defined(IL2X_COMPILER_MSVC)
#include <intrin.h>
#else
#include <arm_acle.h>
#endif
#include <arm_neon.h>
#elif defined(__riscv) && defined(__riscv_vector) && defined(IL2X_GNU_EXTENSIONS)
/* the vector extension of RISC-V: no header, the vectors are the vector types of Clang and GCC (see below) */
#define IL2X_SIMD_RISCV 1
#else
#error "IL2X: this program was generated with hardware intrinsics, which are not known for this compiler or CPU. Publish it with '--simd-level none' for portable code."
#endif

/* the conversions must disappear into their callers, also in builds without optimization of calls */
#if defined(IL2X_GNU_EXTENSIONS)
#define IL2X_SIMD_INLINE static __inline__ __attribute__((__always_inline__, __unused__))
#elif defined(IL2X_COMPILER_MSVC)
#define IL2X_SIMD_INLINE static __forceinline
#else
#define IL2X_SIMD_INLINE static
#endif

/*
 * Defines the conversions between the struct TYPE of a managed vector and its native vector type.
 * LOAD is an expression reading the struct at the address 'at'; STORE a statement writing 'native' to the
 * struct at 'at'. The array type only checks that both types have the same size.
 */
#define IL2X_SIMD_VECTOR(TYPE, NATIVE, LOAD, STORE) \
	typedef char TYPE##__simd_size[sizeof(TYPE) == sizeof(NATIVE) ? 1 : -1]; \
	IL2X_SIMD_INLINE NATIVE TYPE##__simd_load(const TYPE* at) { return LOAD; } \
	IL2X_SIMD_INLINE void TYPE##__simd_store(TYPE* at, NATIVE native) { STORE; } \
	IL2X_SIMD_INLINE NATIVE TYPE##__to_simd(TYPE value) { return TYPE##__simd_load(&value); } \
	IL2X_SIMD_INLINE TYPE TYPE##__from_simd(NATIVE native) { TYPE value; TYPE##__simd_store(&value, native); return value; }

/*
 * A vector struct as the native vector type of TYPE, and back: what generated code writes around the call of
 * an intrinsic. On ARM with the GNU extensions the struct never passes through a function by value: a struct
 * of 16 bytes is an argument in two general registers there, and Clang then keeps a vector that lives across
 * the rounds of a loop in those two registers and moves it to a vector register and back in every round (min
 * and max of floats with NEON, Clang 22: 1060 ps for each element in place of 215; GCC 12 is the same either
 * way). Everything else gets the functions. That includes Clang and GCC on x86, where the same struct is an
 * argument in two general registers too outside Windows: measured there, the functions are as fast or faster
 * (Clang 23 at x86-64-v3 turns the selects of that loop into blends only with them: 306 ps against 424).
 * RISC-V is as ARM: the struct is an argument in two general registers there too (min and max of floats
 * with Clang 23 on a SpacemiT X60: 13392 ps for each element with the functions, 2205 with the expressions).
 */
#if defined(IL2X_GNU_EXTENSIONS) && (defined(IL2X_SIMD_ARM) || defined(IL2X_SIMD_RISCV))
#define IL2X_TO_SIMD(TYPE, value) (__extension__ ({ TYPE il2x_simd_value = (value); TYPE##__simd_load(&il2x_simd_value); }))
#define IL2X_FROM_SIMD(TYPE, native) (__extension__ ({ TYPE il2x_simd_value; TYPE##__simd_store(&il2x_simd_value, (native)); il2x_simd_value; }))
#else
#define IL2X_TO_SIMD(TYPE, value) TYPE##__to_simd(value)
#define IL2X_FROM_SIMD(TYPE, native) TYPE##__from_simd(native)
#endif

#if defined(IL2X_SIMD_X86)

/* 128 bits: float, double and all integer element types */
#define IL2X_SIMD_VECTOR_M128(TYPE) IL2X_SIMD_VECTOR(TYPE, __m128, _mm_loadu_ps((const float*)at), _mm_storeu_ps((float*)at, native))
#define IL2X_SIMD_VECTOR_M128D(TYPE) IL2X_SIMD_VECTOR(TYPE, __m128d, _mm_loadu_pd((const double*)at), _mm_storeu_pd((double*)at, native))
#define IL2X_SIMD_VECTOR_M128I(TYPE) IL2X_SIMD_VECTOR(TYPE, __m128i, _mm_loadu_si128((const __m128i*)at), _mm_storeu_si128((__m128i*)at, native))

/* 256 bits: only used by levels with AVX */
#define IL2X_SIMD_VECTOR_M256(TYPE) IL2X_SIMD_VECTOR(TYPE, __m256, _mm256_loadu_ps((const float*)at), _mm256_storeu_ps((float*)at, native))
#define IL2X_SIMD_VECTOR_M256D(TYPE) IL2X_SIMD_VECTOR(TYPE, __m256d, _mm256_loadu_pd((const double*)at), _mm256_storeu_pd((double*)at, native))
#define IL2X_SIMD_VECTOR_M256I(TYPE) IL2X_SIMD_VECTOR(TYPE, __m256i, _mm256_loadu_si256((const __m256i*)at), _mm256_storeu_si256((__m256i*)at, native))

/* 512 bits: only used by levels with AVX-512 */
#define IL2X_SIMD_VECTOR_M512(TYPE) IL2X_SIMD_VECTOR(TYPE, __m512, _mm512_loadu_ps((const float*)at), _mm512_storeu_ps((float*)at, native))
#define IL2X_SIMD_VECTOR_M512D(TYPE) IL2X_SIMD_VECTOR(TYPE, __m512d, _mm512_loadu_pd((const double*)at), _mm512_storeu_pd((double*)at, native))
#define IL2X_SIMD_VECTOR_M512I(TYPE) IL2X_SIMD_VECTOR(TYPE, __m512i, _mm512_loadu_si512((const void*)at), _mm512_storeu_si512((void*)at, native))

/*
 * Clang defines these two intrinsics as macros that spell 'long long', which it then reports in the C89 code
 * using them. The other intrinsics are named directly by the classes of IL2X.CoreLib.C.
 */
#if defined(IL2X_GNU_EXTENSIONS)
#define il2x_mm_extract_epi64(value, index) (__extension__ _mm_extract_epi64(value, index))
#define il2x_mm_insert_epi64(value, data, index) (__extension__ _mm_insert_epi64(value, data, index))
#else
#define il2x_mm_extract_epi64(value, index) _mm_extract_epi64(value, index)
#define il2x_mm_insert_epi64(value, data, index) _mm_insert_epi64(value, data, index)
#endif

/*
 * AVX-512 where the managed methods differ from the intrinsics: comparisons and blends work with mask registers
 * (the methods of .NET return and take vectors with all bits of an element set or clear), the levels take
 * their indices first, and some instructions on halves only exist for other element types.
 */
/* ---- generated: AVX-512 intrinsics in the form of the managed signatures ---- */
#define il2x_mm512_cmp_ps(a, b, mode) _mm512_castsi512_ps(_mm512_movm_epi32(_mm512_cmp_ps_mask(a, b, mode)))
#define il2x_mm512_blendv_ps(a, b, mask) _mm512_mask_blend_ps(_mm512_movepi32_mask(_mm512_castps_si512(mask)), a, b)
#define il2x_mm512_cmp_pd(a, b, mode) _mm512_castsi512_pd(_mm512_movm_epi64(_mm512_cmp_pd_mask(a, b, mode)))
#define il2x_mm512_blendv_pd(a, b, mask) _mm512_mask_blend_pd(_mm512_movepi64_mask(_mm512_castpd_si512(mask)), a, b)
#define il2x_mm512_permutexvar_epi32(a, control) _mm512_permutexvar_epi32(control, a)
#define il2x_mm512_permutexvar_ps(a, control) _mm512_permutexvar_ps(control, a)
#define il2x_mm512_permutexvar_epi64(a, control) _mm512_permutexvar_epi64(control, a)
#define il2x_mm512_permutexvar_pd(a, control) _mm512_permutexvar_pd(control, a)
#define il2x_mm512_cmpeq_epi32(a, b) _mm512_movm_epi32(_mm512_cmpeq_epi32_mask(a, b))
#define il2x_mm512_cmpeq_epu32(a, b) _mm512_movm_epi32(_mm512_cmpeq_epu32_mask(a, b))
#define il2x_mm512_cmpeq_epi64(a, b) _mm512_movm_epi64(_mm512_cmpeq_epi64_mask(a, b))
#define il2x_mm512_cmpeq_epu64(a, b) _mm512_movm_epi64(_mm512_cmpeq_epu64_mask(a, b))
#define il2x_mm512_cmpgt_epi32(a, b) _mm512_movm_epi32(_mm512_cmpgt_epi32_mask(a, b))
#define il2x_mm512_cmpgt_epu32(a, b) _mm512_movm_epi32(_mm512_cmpgt_epu32_mask(a, b))
#define il2x_mm512_cmpgt_epi64(a, b) _mm512_movm_epi64(_mm512_cmpgt_epi64_mask(a, b))
#define il2x_mm512_cmpgt_epu64(a, b) _mm512_movm_epi64(_mm512_cmpgt_epu64_mask(a, b))
#define il2x_mm512_cmpge_epi32(a, b) _mm512_movm_epi32(_mm512_cmpge_epi32_mask(a, b))
#define il2x_mm512_cmpge_epu32(a, b) _mm512_movm_epi32(_mm512_cmpge_epu32_mask(a, b))
#define il2x_mm512_cmpge_epi64(a, b) _mm512_movm_epi64(_mm512_cmpge_epi64_mask(a, b))
#define il2x_mm512_cmpge_epu64(a, b) _mm512_movm_epi64(_mm512_cmpge_epu64_mask(a, b))
#define il2x_mm512_cmplt_epi32(a, b) _mm512_movm_epi32(_mm512_cmplt_epi32_mask(a, b))
#define il2x_mm512_cmplt_epu32(a, b) _mm512_movm_epi32(_mm512_cmplt_epu32_mask(a, b))
#define il2x_mm512_cmplt_epi64(a, b) _mm512_movm_epi64(_mm512_cmplt_epi64_mask(a, b))
#define il2x_mm512_cmplt_epu64(a, b) _mm512_movm_epi64(_mm512_cmplt_epu64_mask(a, b))
#define il2x_mm512_cmple_epi32(a, b) _mm512_movm_epi32(_mm512_cmple_epi32_mask(a, b))
#define il2x_mm512_cmple_epu32(a, b) _mm512_movm_epi32(_mm512_cmple_epu32_mask(a, b))
#define il2x_mm512_cmple_epi64(a, b) _mm512_movm_epi64(_mm512_cmple_epi64_mask(a, b))
#define il2x_mm512_cmple_epu64(a, b) _mm512_movm_epi64(_mm512_cmple_epu64_mask(a, b))
#define il2x_mm512_cmpneq_epi32(a, b) _mm512_movm_epi32(_mm512_cmpneq_epi32_mask(a, b))
#define il2x_mm512_cmpneq_epu32(a, b) _mm512_movm_epi32(_mm512_cmpneq_epu32_mask(a, b))
#define il2x_mm512_cmpneq_epi64(a, b) _mm512_movm_epi64(_mm512_cmpneq_epi64_mask(a, b))
#define il2x_mm512_cmpneq_epu64(a, b) _mm512_movm_epi64(_mm512_cmpneq_epu64_mask(a, b))
#define il2x_mm512_blendv_epi32(a, b, mask) _mm512_mask_blend_epi32(_mm512_movepi32_mask(mask), a, b)
#define il2x_mm512_blendv_epi64(a, b, mask) _mm512_mask_blend_epi64(_mm512_movepi64_mask(mask), a, b)
#define il2x_mm512_shuffle_epi32(a, control) _mm512_shuffle_epi32(a, (_MM_PERM_ENUM)(control))
#define il2x_mm512_extractf256_ps(a, index) _mm256_castpd_ps(_mm512_extractf64x4_pd(_mm512_castps_pd(a), index))
#define il2x_mm512_insertf256_ps(a, data, index) _mm512_castpd_ps(_mm512_insertf64x4(_mm512_castps_pd(a), _mm256_castps_pd(data), index))
#define il2x_mm512_extractf128_pd(a, index) _mm_castps_pd(_mm512_extractf32x4_ps(_mm512_castpd_ps(a), index))
#define il2x_mm512_insertf128_pd(a, data, index) _mm512_castps_pd(_mm512_insertf32x4(_mm512_castpd_ps(a), _mm_castpd_ps(data), index))
#define il2x_mm512_setr_m256i(lower, upper) _mm512_inserti64x4(_mm512_castsi256_si512(lower), upper, 1)
#define il2x_mm512_setr_m256d(lower, upper) _mm512_insertf64x4(_mm512_castpd256_pd512(lower), upper, 1)
#define il2x_mm512_setr_m256(lower, upper) _mm512_castpd_ps(_mm512_insertf64x4(_mm512_castps_pd(_mm512_castps256_ps512(lower)), _mm256_castps_pd(upper), 1))
#define il2x_mm512_broadcast_i32x4_load(address) _mm512_broadcast_i32x4(_mm_loadu_si128((const __m128i*)(address)))
#define il2x_mm512_broadcast_f32x4_load(address) _mm512_broadcast_f32x4(_mm_loadu_ps(address))
#define il2x_mm512_broadcast_i64x4_load(address) _mm512_broadcast_i64x4(_mm256_loadu_si256((const __m256i*)(address)))
#define il2x_mm512_broadcast_f64x4_load(address) _mm512_broadcast_f64x4(_mm256_loadu_pd(address))
#define il2x_mm256_cmpeq_epi32(a, b) _mm256_movm_epi32(_mm256_cmpeq_epi32_mask(a, b))
#define il2x_mm256_cmpeq_epu32(a, b) _mm256_movm_epi32(_mm256_cmpeq_epu32_mask(a, b))
#define il2x_mm256_cmpeq_epi64(a, b) _mm256_movm_epi64(_mm256_cmpeq_epi64_mask(a, b))
#define il2x_mm256_cmpeq_epu64(a, b) _mm256_movm_epi64(_mm256_cmpeq_epu64_mask(a, b))
#define il2x_mm256_cmpgt_epi32(a, b) _mm256_movm_epi32(_mm256_cmpgt_epi32_mask(a, b))
#define il2x_mm256_cmpgt_epu32(a, b) _mm256_movm_epi32(_mm256_cmpgt_epu32_mask(a, b))
#define il2x_mm256_cmpgt_epi64(a, b) _mm256_movm_epi64(_mm256_cmpgt_epi64_mask(a, b))
#define il2x_mm256_cmpgt_epu64(a, b) _mm256_movm_epi64(_mm256_cmpgt_epu64_mask(a, b))
#define il2x_mm256_cmpge_epi32(a, b) _mm256_movm_epi32(_mm256_cmpge_epi32_mask(a, b))
#define il2x_mm256_cmpge_epu32(a, b) _mm256_movm_epi32(_mm256_cmpge_epu32_mask(a, b))
#define il2x_mm256_cmpge_epi64(a, b) _mm256_movm_epi64(_mm256_cmpge_epi64_mask(a, b))
#define il2x_mm256_cmpge_epu64(a, b) _mm256_movm_epi64(_mm256_cmpge_epu64_mask(a, b))
#define il2x_mm256_cmplt_epi32(a, b) _mm256_movm_epi32(_mm256_cmplt_epi32_mask(a, b))
#define il2x_mm256_cmplt_epu32(a, b) _mm256_movm_epi32(_mm256_cmplt_epu32_mask(a, b))
#define il2x_mm256_cmplt_epi64(a, b) _mm256_movm_epi64(_mm256_cmplt_epi64_mask(a, b))
#define il2x_mm256_cmplt_epu64(a, b) _mm256_movm_epi64(_mm256_cmplt_epu64_mask(a, b))
#define il2x_mm256_cmple_epi32(a, b) _mm256_movm_epi32(_mm256_cmple_epi32_mask(a, b))
#define il2x_mm256_cmple_epu32(a, b) _mm256_movm_epi32(_mm256_cmple_epu32_mask(a, b))
#define il2x_mm256_cmple_epi64(a, b) _mm256_movm_epi64(_mm256_cmple_epi64_mask(a, b))
#define il2x_mm256_cmple_epu64(a, b) _mm256_movm_epi64(_mm256_cmple_epu64_mask(a, b))
#define il2x_mm256_cmpneq_epi32(a, b) _mm256_movm_epi32(_mm256_cmpneq_epi32_mask(a, b))
#define il2x_mm256_cmpneq_epu32(a, b) _mm256_movm_epi32(_mm256_cmpneq_epu32_mask(a, b))
#define il2x_mm256_cmpneq_epi64(a, b) _mm256_movm_epi64(_mm256_cmpneq_epi64_mask(a, b))
#define il2x_mm256_cmpneq_epu64(a, b) _mm256_movm_epi64(_mm256_cmpneq_epu64_mask(a, b))
#define il2x_mm_cmpeq_epi32(a, b) _mm_movm_epi32(_mm_cmpeq_epi32_mask(a, b))
#define il2x_mm_cmpeq_epu32(a, b) _mm_movm_epi32(_mm_cmpeq_epu32_mask(a, b))
#define il2x_mm_cmpeq_epi64(a, b) _mm_movm_epi64(_mm_cmpeq_epi64_mask(a, b))
#define il2x_mm_cmpeq_epu64(a, b) _mm_movm_epi64(_mm_cmpeq_epu64_mask(a, b))
#define il2x_mm_cmpgt_epi32(a, b) _mm_movm_epi32(_mm_cmpgt_epi32_mask(a, b))
#define il2x_mm_cmpgt_epu32(a, b) _mm_movm_epi32(_mm_cmpgt_epu32_mask(a, b))
#define il2x_mm_cmpgt_epi64(a, b) _mm_movm_epi64(_mm_cmpgt_epi64_mask(a, b))
#define il2x_mm_cmpgt_epu64(a, b) _mm_movm_epi64(_mm_cmpgt_epu64_mask(a, b))
#define il2x_mm_cmpge_epi32(a, b) _mm_movm_epi32(_mm_cmpge_epi32_mask(a, b))
#define il2x_mm_cmpge_epu32(a, b) _mm_movm_epi32(_mm_cmpge_epu32_mask(a, b))
#define il2x_mm_cmpge_epi64(a, b) _mm_movm_epi64(_mm_cmpge_epi64_mask(a, b))
#define il2x_mm_cmpge_epu64(a, b) _mm_movm_epi64(_mm_cmpge_epu64_mask(a, b))
#define il2x_mm_cmplt_epi32(a, b) _mm_movm_epi32(_mm_cmplt_epi32_mask(a, b))
#define il2x_mm_cmplt_epu32(a, b) _mm_movm_epi32(_mm_cmplt_epu32_mask(a, b))
#define il2x_mm_cmplt_epi64(a, b) _mm_movm_epi64(_mm_cmplt_epi64_mask(a, b))
#define il2x_mm_cmplt_epu64(a, b) _mm_movm_epi64(_mm_cmplt_epu64_mask(a, b))
#define il2x_mm_cmple_epi32(a, b) _mm_movm_epi32(_mm_cmple_epi32_mask(a, b))
#define il2x_mm_cmple_epu32(a, b) _mm_movm_epi32(_mm_cmple_epu32_mask(a, b))
#define il2x_mm_cmple_epi64(a, b) _mm_movm_epi64(_mm_cmple_epi64_mask(a, b))
#define il2x_mm_cmple_epu64(a, b) _mm_movm_epi64(_mm_cmple_epu64_mask(a, b))
#define il2x_mm_cmpneq_epi32(a, b) _mm_movm_epi32(_mm_cmpneq_epi32_mask(a, b))
#define il2x_mm_cmpneq_epu32(a, b) _mm_movm_epi32(_mm_cmpneq_epu32_mask(a, b))
#define il2x_mm_cmpneq_epi64(a, b) _mm_movm_epi64(_mm_cmpneq_epi64_mask(a, b))
#define il2x_mm_cmpneq_epu64(a, b) _mm_movm_epi64(_mm_cmpneq_epu64_mask(a, b))
#define il2x_mm256_permutexvar_epi64(a, control) _mm256_permutexvar_epi64(control, a)
#define il2x_mm256_permutexvar_pd(a, control) _mm256_permutexvar_pd(control, a)
#define il2x_mm512_cmpeq_epi8(a, b) _mm512_movm_epi8(_mm512_cmpeq_epi8_mask(a, b))
#define il2x_mm512_cmpeq_epu8(a, b) _mm512_movm_epi8(_mm512_cmpeq_epu8_mask(a, b))
#define il2x_mm512_cmpeq_epi16(a, b) _mm512_movm_epi16(_mm512_cmpeq_epi16_mask(a, b))
#define il2x_mm512_cmpeq_epu16(a, b) _mm512_movm_epi16(_mm512_cmpeq_epu16_mask(a, b))
#define il2x_mm512_cmpgt_epi8(a, b) _mm512_movm_epi8(_mm512_cmpgt_epi8_mask(a, b))
#define il2x_mm512_cmpgt_epu8(a, b) _mm512_movm_epi8(_mm512_cmpgt_epu8_mask(a, b))
#define il2x_mm512_cmpgt_epi16(a, b) _mm512_movm_epi16(_mm512_cmpgt_epi16_mask(a, b))
#define il2x_mm512_cmpgt_epu16(a, b) _mm512_movm_epi16(_mm512_cmpgt_epu16_mask(a, b))
#define il2x_mm512_cmpge_epi8(a, b) _mm512_movm_epi8(_mm512_cmpge_epi8_mask(a, b))
#define il2x_mm512_cmpge_epu8(a, b) _mm512_movm_epi8(_mm512_cmpge_epu8_mask(a, b))
#define il2x_mm512_cmpge_epi16(a, b) _mm512_movm_epi16(_mm512_cmpge_epi16_mask(a, b))
#define il2x_mm512_cmpge_epu16(a, b) _mm512_movm_epi16(_mm512_cmpge_epu16_mask(a, b))
#define il2x_mm512_cmplt_epi8(a, b) _mm512_movm_epi8(_mm512_cmplt_epi8_mask(a, b))
#define il2x_mm512_cmplt_epu8(a, b) _mm512_movm_epi8(_mm512_cmplt_epu8_mask(a, b))
#define il2x_mm512_cmplt_epi16(a, b) _mm512_movm_epi16(_mm512_cmplt_epi16_mask(a, b))
#define il2x_mm512_cmplt_epu16(a, b) _mm512_movm_epi16(_mm512_cmplt_epu16_mask(a, b))
#define il2x_mm512_cmple_epi8(a, b) _mm512_movm_epi8(_mm512_cmple_epi8_mask(a, b))
#define il2x_mm512_cmple_epu8(a, b) _mm512_movm_epi8(_mm512_cmple_epu8_mask(a, b))
#define il2x_mm512_cmple_epi16(a, b) _mm512_movm_epi16(_mm512_cmple_epi16_mask(a, b))
#define il2x_mm512_cmple_epu16(a, b) _mm512_movm_epi16(_mm512_cmple_epu16_mask(a, b))
#define il2x_mm512_cmpneq_epi8(a, b) _mm512_movm_epi8(_mm512_cmpneq_epi8_mask(a, b))
#define il2x_mm512_cmpneq_epu8(a, b) _mm512_movm_epi8(_mm512_cmpneq_epu8_mask(a, b))
#define il2x_mm512_cmpneq_epi16(a, b) _mm512_movm_epi16(_mm512_cmpneq_epi16_mask(a, b))
#define il2x_mm512_cmpneq_epu16(a, b) _mm512_movm_epi16(_mm512_cmpneq_epu16_mask(a, b))
#define il2x_mm512_blendv_epi8(a, b, mask) _mm512_mask_blend_epi8(_mm512_movepi8_mask(mask), a, b)
#define il2x_mm512_blendv_epi16(a, b, mask) _mm512_mask_blend_epi16(_mm512_movepi16_mask(mask), a, b)
#define il2x_mm512_permutexvar_epi16(a, control) _mm512_permutexvar_epi16(control, a)
#define il2x_mm256_cmpeq_epi8(a, b) _mm256_movm_epi8(_mm256_cmpeq_epi8_mask(a, b))
#define il2x_mm256_cmpeq_epu8(a, b) _mm256_movm_epi8(_mm256_cmpeq_epu8_mask(a, b))
#define il2x_mm256_cmpeq_epi16(a, b) _mm256_movm_epi16(_mm256_cmpeq_epi16_mask(a, b))
#define il2x_mm256_cmpeq_epu16(a, b) _mm256_movm_epi16(_mm256_cmpeq_epu16_mask(a, b))
#define il2x_mm256_cmpgt_epi8(a, b) _mm256_movm_epi8(_mm256_cmpgt_epi8_mask(a, b))
#define il2x_mm256_cmpgt_epu8(a, b) _mm256_movm_epi8(_mm256_cmpgt_epu8_mask(a, b))
#define il2x_mm256_cmpgt_epi16(a, b) _mm256_movm_epi16(_mm256_cmpgt_epi16_mask(a, b))
#define il2x_mm256_cmpgt_epu16(a, b) _mm256_movm_epi16(_mm256_cmpgt_epu16_mask(a, b))
#define il2x_mm256_cmpge_epi8(a, b) _mm256_movm_epi8(_mm256_cmpge_epi8_mask(a, b))
#define il2x_mm256_cmpge_epu8(a, b) _mm256_movm_epi8(_mm256_cmpge_epu8_mask(a, b))
#define il2x_mm256_cmpge_epi16(a, b) _mm256_movm_epi16(_mm256_cmpge_epi16_mask(a, b))
#define il2x_mm256_cmpge_epu16(a, b) _mm256_movm_epi16(_mm256_cmpge_epu16_mask(a, b))
#define il2x_mm256_cmplt_epi8(a, b) _mm256_movm_epi8(_mm256_cmplt_epi8_mask(a, b))
#define il2x_mm256_cmplt_epu8(a, b) _mm256_movm_epi8(_mm256_cmplt_epu8_mask(a, b))
#define il2x_mm256_cmplt_epi16(a, b) _mm256_movm_epi16(_mm256_cmplt_epi16_mask(a, b))
#define il2x_mm256_cmplt_epu16(a, b) _mm256_movm_epi16(_mm256_cmplt_epu16_mask(a, b))
#define il2x_mm256_cmple_epi8(a, b) _mm256_movm_epi8(_mm256_cmple_epi8_mask(a, b))
#define il2x_mm256_cmple_epu8(a, b) _mm256_movm_epi8(_mm256_cmple_epu8_mask(a, b))
#define il2x_mm256_cmple_epi16(a, b) _mm256_movm_epi16(_mm256_cmple_epi16_mask(a, b))
#define il2x_mm256_cmple_epu16(a, b) _mm256_movm_epi16(_mm256_cmple_epu16_mask(a, b))
#define il2x_mm256_cmpneq_epi8(a, b) _mm256_movm_epi8(_mm256_cmpneq_epi8_mask(a, b))
#define il2x_mm256_cmpneq_epu8(a, b) _mm256_movm_epi8(_mm256_cmpneq_epu8_mask(a, b))
#define il2x_mm256_cmpneq_epi16(a, b) _mm256_movm_epi16(_mm256_cmpneq_epi16_mask(a, b))
#define il2x_mm256_cmpneq_epu16(a, b) _mm256_movm_epi16(_mm256_cmpneq_epu16_mask(a, b))
#define il2x_mm256_permutexvar_epi16(a, control) _mm256_permutexvar_epi16(control, a)
#define il2x_mm_cmpeq_epi8(a, b) _mm_movm_epi8(_mm_cmpeq_epi8_mask(a, b))
#define il2x_mm_cmpeq_epu8(a, b) _mm_movm_epi8(_mm_cmpeq_epu8_mask(a, b))
#define il2x_mm_cmpeq_epi16(a, b) _mm_movm_epi16(_mm_cmpeq_epi16_mask(a, b))
#define il2x_mm_cmpeq_epu16(a, b) _mm_movm_epi16(_mm_cmpeq_epu16_mask(a, b))
#define il2x_mm_cmpgt_epi8(a, b) _mm_movm_epi8(_mm_cmpgt_epi8_mask(a, b))
#define il2x_mm_cmpgt_epu8(a, b) _mm_movm_epi8(_mm_cmpgt_epu8_mask(a, b))
#define il2x_mm_cmpgt_epi16(a, b) _mm_movm_epi16(_mm_cmpgt_epi16_mask(a, b))
#define il2x_mm_cmpgt_epu16(a, b) _mm_movm_epi16(_mm_cmpgt_epu16_mask(a, b))
#define il2x_mm_cmpge_epi8(a, b) _mm_movm_epi8(_mm_cmpge_epi8_mask(a, b))
#define il2x_mm_cmpge_epu8(a, b) _mm_movm_epi8(_mm_cmpge_epu8_mask(a, b))
#define il2x_mm_cmpge_epi16(a, b) _mm_movm_epi16(_mm_cmpge_epi16_mask(a, b))
#define il2x_mm_cmpge_epu16(a, b) _mm_movm_epi16(_mm_cmpge_epu16_mask(a, b))
#define il2x_mm_cmplt_epi8(a, b) _mm_movm_epi8(_mm_cmplt_epi8_mask(a, b))
#define il2x_mm_cmplt_epu8(a, b) _mm_movm_epi8(_mm_cmplt_epu8_mask(a, b))
#define il2x_mm_cmplt_epi16(a, b) _mm_movm_epi16(_mm_cmplt_epi16_mask(a, b))
#define il2x_mm_cmplt_epu16(a, b) _mm_movm_epi16(_mm_cmplt_epu16_mask(a, b))
#define il2x_mm_cmple_epi8(a, b) _mm_movm_epi8(_mm_cmple_epi8_mask(a, b))
#define il2x_mm_cmple_epu8(a, b) _mm_movm_epi8(_mm_cmple_epu8_mask(a, b))
#define il2x_mm_cmple_epi16(a, b) _mm_movm_epi16(_mm_cmple_epi16_mask(a, b))
#define il2x_mm_cmple_epu16(a, b) _mm_movm_epi16(_mm_cmple_epu16_mask(a, b))
#define il2x_mm_cmpneq_epi8(a, b) _mm_movm_epi8(_mm_cmpneq_epi8_mask(a, b))
#define il2x_mm_cmpneq_epu8(a, b) _mm_movm_epi8(_mm_cmpneq_epu8_mask(a, b))
#define il2x_mm_cmpneq_epi16(a, b) _mm_movm_epi16(_mm_cmpneq_epi16_mask(a, b))
#define il2x_mm_cmpneq_epu16(a, b) _mm_movm_epi16(_mm_cmpneq_epu16_mask(a, b))
#define il2x_mm_permutexvar_epi16(a, control) _mm_permutexvar_epi16(control, a)
#define il2x_mm512_broadcast_i64x2_load(address) _mm512_broadcast_i64x2(_mm_loadu_si128((const __m128i*)(address)))
#define il2x_mm512_broadcast_f64x2_load(address) _mm512_broadcast_f64x2(_mm_loadu_pd(address))
#define il2x_mm512_broadcast_i32x8_load(address) _mm512_broadcast_i32x8(_mm256_loadu_si256((const __m256i*)(address)))
#define il2x_mm512_broadcast_f32x8_load(address) _mm512_broadcast_f32x8(_mm256_loadu_ps(address))
#define il2x_mm512_permutexvar_epi8(a, control) _mm512_permutexvar_epi8(control, a)
#define il2x_mm256_permutexvar_epi8(a, control) _mm256_permutexvar_epi8(control, a)
#define il2x_mm_permutexvar_epi8(a, control) _mm_permutexvar_epi8(control, a)
/* ---- end of generated AVX-512 ---- */

/*
 * AVX-512 VBMI2: the mask of a managed method is a vector whose elements count by their top bit, and the
 * intrinsics take it in a mask register, which is made of those bits (vpmovb2m, vpmovw2m). The managed
 * methods also name the address first where the intrinsics of a load name it last.
 */
#define il2x_mm512_mask_compress_epi8(merge, mask, value) _mm512_mask_compress_epi8(merge, _mm512_movepi8_mask(mask), value)
#define il2x_mm512_mask_compressstoreu_epi8(address, mask, source) _mm512_mask_compressstoreu_epi8(address, _mm512_movepi8_mask(mask), source)
#define il2x_mm512_mask_expand_epi8(merge, mask, value) _mm512_mask_expand_epi8(merge, _mm512_movepi8_mask(mask), value)
#define il2x_mm512_mask_expandloadu_epi8(address, mask, merge) _mm512_mask_expandloadu_epi8(merge, _mm512_movepi8_mask(mask), address)
#define il2x_mm512_mask_compress_epi16(merge, mask, value) _mm512_mask_compress_epi16(merge, _mm512_movepi16_mask(mask), value)
#define il2x_mm512_mask_compressstoreu_epi16(address, mask, source) _mm512_mask_compressstoreu_epi16(address, _mm512_movepi16_mask(mask), source)
#define il2x_mm512_mask_expand_epi16(merge, mask, value) _mm512_mask_expand_epi16(merge, _mm512_movepi16_mask(mask), value)
#define il2x_mm512_mask_expandloadu_epi16(address, mask, merge) _mm512_mask_expandloadu_epi16(merge, _mm512_movepi16_mask(mask), address)
#define il2x_mm256_mask_compress_epi8(merge, mask, value) _mm256_mask_compress_epi8(merge, _mm256_movepi8_mask(mask), value)
#define il2x_mm256_mask_compressstoreu_epi8(address, mask, source) _mm256_mask_compressstoreu_epi8(address, _mm256_movepi8_mask(mask), source)
#define il2x_mm256_mask_expand_epi8(merge, mask, value) _mm256_mask_expand_epi8(merge, _mm256_movepi8_mask(mask), value)
#define il2x_mm256_mask_expandloadu_epi8(address, mask, merge) _mm256_mask_expandloadu_epi8(merge, _mm256_movepi8_mask(mask), address)
#define il2x_mm256_mask_compress_epi16(merge, mask, value) _mm256_mask_compress_epi16(merge, _mm256_movepi16_mask(mask), value)
#define il2x_mm256_mask_compressstoreu_epi16(address, mask, source) _mm256_mask_compressstoreu_epi16(address, _mm256_movepi16_mask(mask), source)
#define il2x_mm256_mask_expand_epi16(merge, mask, value) _mm256_mask_expand_epi16(merge, _mm256_movepi16_mask(mask), value)
#define il2x_mm256_mask_expandloadu_epi16(address, mask, merge) _mm256_mask_expandloadu_epi16(merge, _mm256_movepi16_mask(mask), address)
#define il2x_mm_mask_compress_epi8(merge, mask, value) _mm_mask_compress_epi8(merge, _mm_movepi8_mask(mask), value)
#define il2x_mm_mask_compressstoreu_epi8(address, mask, source) _mm_mask_compressstoreu_epi8(address, _mm_movepi8_mask(mask), source)
#define il2x_mm_mask_expand_epi8(merge, mask, value) _mm_mask_expand_epi8(merge, _mm_movepi8_mask(mask), value)
#define il2x_mm_mask_expandloadu_epi8(address, mask, merge) _mm_mask_expandloadu_epi8(merge, _mm_movepi8_mask(mask), address)
#define il2x_mm_mask_compress_epi16(merge, mask, value) _mm_mask_compress_epi16(merge, _mm_movepi16_mask(mask), value)
#define il2x_mm_mask_compressstoreu_epi16(address, mask, source) _mm_mask_compressstoreu_epi16(address, _mm_movepi16_mask(mask), source)
#define il2x_mm_mask_expand_epi16(merge, mask, value) _mm_mask_expand_epi16(merge, _mm_movepi16_mask(mask), value)
#define il2x_mm_mask_expandloadu_epi16(address, mask, merge) _mm_mask_expandloadu_epi16(merge, _mm_movepi16_mask(mask), address)

/*
 * The methods of the AVX-512 classes that take a mask or give one as a number (compress and expand, masked
 * loads and stores, blends on 128 and 256 bit vectors, MoveMask). A mask of a managed method is a vector whose
 * elements count by their top bit, as .NET has it; il2x_k<bits>_<elements> makes the mask register of one.
 * The managed methods name the address first where the intrinsics of a load name it last.
 */
#define il2x_k512_epi8(mask) _mm512_movepi8_mask(mask)
#define il2x_k512_epi16(mask) _mm512_movepi16_mask(mask)
#define il2x_k512_epi32(mask) _mm512_movepi32_mask(mask)
#define il2x_k512_epi64(mask) _mm512_movepi64_mask(mask)
#define il2x_k512_ps(mask) _mm512_movepi32_mask(_mm512_castps_si512(mask))
#define il2x_k512_pd(mask) _mm512_movepi64_mask(_mm512_castpd_si512(mask))
#define il2x_k256_epi8(mask) _mm256_movepi8_mask(mask)
#define il2x_k256_epi16(mask) _mm256_movepi16_mask(mask)
#define il2x_k256_epi32(mask) _mm256_movepi32_mask(mask)
#define il2x_k256_epi64(mask) _mm256_movepi64_mask(mask)
#define il2x_k256_ps(mask) _mm256_movepi32_mask(_mm256_castps_si256(mask))
#define il2x_k256_pd(mask) _mm256_movepi64_mask(_mm256_castpd_si256(mask))
#define il2x_k128_epi8(mask) _mm_movepi8_mask(mask)
#define il2x_k128_epi16(mask) _mm_movepi16_mask(mask)
#define il2x_k128_epi32(mask) _mm_movepi32_mask(mask)
#define il2x_k128_epi64(mask) _mm_movepi64_mask(mask)
#define il2x_k128_ps(mask) _mm_movepi32_mask(_mm_castps_si128(mask))
#define il2x_k128_pd(mask) _mm_movepi64_mask(_mm_castpd_si128(mask))
#define il2x_mm512_mask_compress_pd(merge, mask, value) _mm512_mask_compress_pd(merge, il2x_k512_pd(mask), value)
#define il2x_mm512_mask_compress_epi32(merge, mask, value) _mm512_mask_compress_epi32(merge, il2x_k512_epi32(mask), value)
#define il2x_mm512_mask_compress_epi64(merge, mask, value) _mm512_mask_compress_epi64(merge, il2x_k512_epi64(mask), value)
#define il2x_mm512_mask_compress_ps(merge, mask, value) _mm512_mask_compress_ps(merge, il2x_k512_ps(mask), value)
#define il2x_mm512_mask_compressstoreu_pd(address, mask, source) _mm512_mask_compressstoreu_pd(address, il2x_k512_pd(mask), source)
#define il2x_mm512_mask_compressstoreu_epi32(address, mask, source) _mm512_mask_compressstoreu_epi32(address, il2x_k512_epi32(mask), source)
#define il2x_mm512_mask_compressstoreu_epi64(address, mask, source) _mm512_mask_compressstoreu_epi64(address, il2x_k512_epi64(mask), source)
#define il2x_mm512_mask_compressstoreu_ps(address, mask, source) _mm512_mask_compressstoreu_ps(address, il2x_k512_ps(mask), source)
#define il2x_mm512_mask_expand_pd(merge, mask, value) _mm512_mask_expand_pd(merge, il2x_k512_pd(mask), value)
#define il2x_mm512_mask_expand_epi32(merge, mask, value) _mm512_mask_expand_epi32(merge, il2x_k512_epi32(mask), value)
#define il2x_mm512_mask_expand_epi64(merge, mask, value) _mm512_mask_expand_epi64(merge, il2x_k512_epi64(mask), value)
#define il2x_mm512_mask_expand_ps(merge, mask, value) _mm512_mask_expand_ps(merge, il2x_k512_ps(mask), value)
#define il2x_mm512_mask_expandloadu_pd(address, mask, merge) _mm512_mask_expandloadu_pd(merge, il2x_k512_pd(mask), address)
#define il2x_mm512_mask_expandloadu_epi32(address, mask, merge) _mm512_mask_expandloadu_epi32(merge, il2x_k512_epi32(mask), address)
#define il2x_mm512_mask_expandloadu_epi64(address, mask, merge) _mm512_mask_expandloadu_epi64(merge, il2x_k512_epi64(mask), address)
#define il2x_mm512_mask_expandloadu_ps(address, mask, merge) _mm512_mask_expandloadu_ps(merge, il2x_k512_ps(mask), address)
#define il2x_mm512_mask_loadu_pd(address, mask, merge) _mm512_mask_loadu_pd(merge, il2x_k512_pd(mask), address)
#define il2x_mm512_mask_loadu_epi32(address, mask, merge) _mm512_mask_loadu_epi32(merge, il2x_k512_epi32(mask), address)
#define il2x_mm512_mask_loadu_epi64(address, mask, merge) _mm512_mask_loadu_epi64(merge, il2x_k512_epi64(mask), address)
#define il2x_mm512_mask_loadu_ps(address, mask, merge) _mm512_mask_loadu_ps(merge, il2x_k512_ps(mask), address)
#define il2x_mm512_mask_load_pd(address, mask, merge) _mm512_mask_load_pd(merge, il2x_k512_pd(mask), address)
#define il2x_mm512_mask_load_epi32(address, mask, merge) _mm512_mask_load_epi32(merge, il2x_k512_epi32(mask), address)
#define il2x_mm512_mask_load_epi64(address, mask, merge) _mm512_mask_load_epi64(merge, il2x_k512_epi64(mask), address)
#define il2x_mm512_mask_load_ps(address, mask, merge) _mm512_mask_load_ps(merge, il2x_k512_ps(mask), address)
#define il2x_mm512_mask_storeu_pd(address, mask, source) _mm512_mask_storeu_pd(address, il2x_k512_pd(mask), source)
#define il2x_mm512_mask_storeu_epi32(address, mask, source) _mm512_mask_storeu_epi32(address, il2x_k512_epi32(mask), source)
#define il2x_mm512_mask_storeu_epi64(address, mask, source) _mm512_mask_storeu_epi64(address, il2x_k512_epi64(mask), source)
#define il2x_mm512_mask_storeu_ps(address, mask, source) _mm512_mask_storeu_ps(address, il2x_k512_ps(mask), source)
#define il2x_mm512_mask_store_pd(address, mask, source) _mm512_mask_store_pd(address, il2x_k512_pd(mask), source)
#define il2x_mm512_mask_store_epi32(address, mask, source) _mm512_mask_store_epi32(address, il2x_k512_epi32(mask), source)
#define il2x_mm512_mask_store_epi64(address, mask, source) _mm512_mask_store_epi64(address, il2x_k512_epi64(mask), source)
#define il2x_mm512_mask_store_ps(address, mask, source) _mm512_mask_store_ps(address, il2x_k512_ps(mask), source)
#define il2x_mm_movemask_epi8_k(value) ((int)il2x_k128_epi8(value))
#define il2x_mm256_movemask_epi16_k(value) ((int)il2x_k256_epi16(value))
#define il2x_mm512_movemask_epi32_k(value) ((int)il2x_k512_epi32(value))
#define il2x_mm512_movemask_ps_k(value) ((int)il2x_k512_ps(value))
#define il2x_mm_mask_blend_pd(left, right, mask) _mm_mask_blend_pd(il2x_k128_pd(mask), left, right)
#define il2x_mm_mask_blend_epi32(left, right, mask) _mm_mask_blend_epi32(il2x_k128_epi32(mask), left, right)
#define il2x_mm_mask_blend_epi64(left, right, mask) _mm_mask_blend_epi64(il2x_k128_epi64(mask), left, right)
#define il2x_mm_mask_blend_ps(left, right, mask) _mm_mask_blend_ps(il2x_k128_ps(mask), left, right)
#define il2x_mm256_mask_blend_pd(left, right, mask) _mm256_mask_blend_pd(il2x_k256_pd(mask), left, right)
#define il2x_mm256_mask_blend_epi32(left, right, mask) _mm256_mask_blend_epi32(il2x_k256_epi32(mask), left, right)
#define il2x_mm256_mask_blend_epi64(left, right, mask) _mm256_mask_blend_epi64(il2x_k256_epi64(mask), left, right)
#define il2x_mm256_mask_blend_ps(left, right, mask) _mm256_mask_blend_ps(il2x_k256_ps(mask), left, right)
#define il2x_mm_mask_compress_pd(merge, mask, value) _mm_mask_compress_pd(merge, il2x_k128_pd(mask), value)
#define il2x_mm_mask_compress_epi32(merge, mask, value) _mm_mask_compress_epi32(merge, il2x_k128_epi32(mask), value)
#define il2x_mm_mask_compress_epi64(merge, mask, value) _mm_mask_compress_epi64(merge, il2x_k128_epi64(mask), value)
#define il2x_mm_mask_compress_ps(merge, mask, value) _mm_mask_compress_ps(merge, il2x_k128_ps(mask), value)
#define il2x_mm256_mask_compress_pd(merge, mask, value) _mm256_mask_compress_pd(merge, il2x_k256_pd(mask), value)
#define il2x_mm256_mask_compress_epi32(merge, mask, value) _mm256_mask_compress_epi32(merge, il2x_k256_epi32(mask), value)
#define il2x_mm256_mask_compress_epi64(merge, mask, value) _mm256_mask_compress_epi64(merge, il2x_k256_epi64(mask), value)
#define il2x_mm256_mask_compress_ps(merge, mask, value) _mm256_mask_compress_ps(merge, il2x_k256_ps(mask), value)
#define il2x_mm_mask_compressstoreu_pd(address, mask, source) _mm_mask_compressstoreu_pd(address, il2x_k128_pd(mask), source)
#define il2x_mm256_mask_compressstoreu_pd(address, mask, source) _mm256_mask_compressstoreu_pd(address, il2x_k256_pd(mask), source)
#define il2x_mm_mask_compressstoreu_epi32(address, mask, source) _mm_mask_compressstoreu_epi32(address, il2x_k128_epi32(mask), source)
#define il2x_mm256_mask_compressstoreu_epi32(address, mask, source) _mm256_mask_compressstoreu_epi32(address, il2x_k256_epi32(mask), source)
#define il2x_mm_mask_compressstoreu_epi64(address, mask, source) _mm_mask_compressstoreu_epi64(address, il2x_k128_epi64(mask), source)
#define il2x_mm256_mask_compressstoreu_epi64(address, mask, source) _mm256_mask_compressstoreu_epi64(address, il2x_k256_epi64(mask), source)
#define il2x_mm_mask_compressstoreu_ps(address, mask, source) _mm_mask_compressstoreu_ps(address, il2x_k128_ps(mask), source)
#define il2x_mm256_mask_compressstoreu_ps(address, mask, source) _mm256_mask_compressstoreu_ps(address, il2x_k256_ps(mask), source)
#define il2x_mm_mask_expand_pd(merge, mask, value) _mm_mask_expand_pd(merge, il2x_k128_pd(mask), value)
#define il2x_mm_mask_expand_epi32(merge, mask, value) _mm_mask_expand_epi32(merge, il2x_k128_epi32(mask), value)
#define il2x_mm_mask_expand_epi64(merge, mask, value) _mm_mask_expand_epi64(merge, il2x_k128_epi64(mask), value)
#define il2x_mm_mask_expand_ps(merge, mask, value) _mm_mask_expand_ps(merge, il2x_k128_ps(mask), value)
#define il2x_mm256_mask_expand_pd(merge, mask, value) _mm256_mask_expand_pd(merge, il2x_k256_pd(mask), value)
#define il2x_mm256_mask_expand_epi32(merge, mask, value) _mm256_mask_expand_epi32(merge, il2x_k256_epi32(mask), value)
#define il2x_mm256_mask_expand_epi64(merge, mask, value) _mm256_mask_expand_epi64(merge, il2x_k256_epi64(mask), value)
#define il2x_mm256_mask_expand_ps(merge, mask, value) _mm256_mask_expand_ps(merge, il2x_k256_ps(mask), value)
#define il2x_mm_mask_expandloadu_pd(address, mask, merge) _mm_mask_expandloadu_pd(merge, il2x_k128_pd(mask), address)
#define il2x_mm256_mask_expandloadu_pd(address, mask, merge) _mm256_mask_expandloadu_pd(merge, il2x_k256_pd(mask), address)
#define il2x_mm_mask_expandloadu_epi32(address, mask, merge) _mm_mask_expandloadu_epi32(merge, il2x_k128_epi32(mask), address)
#define il2x_mm256_mask_expandloadu_epi32(address, mask, merge) _mm256_mask_expandloadu_epi32(merge, il2x_k256_epi32(mask), address)
#define il2x_mm_mask_expandloadu_epi64(address, mask, merge) _mm_mask_expandloadu_epi64(merge, il2x_k128_epi64(mask), address)
#define il2x_mm256_mask_expandloadu_epi64(address, mask, merge) _mm256_mask_expandloadu_epi64(merge, il2x_k256_epi64(mask), address)
#define il2x_mm_mask_expandloadu_ps(address, mask, merge) _mm_mask_expandloadu_ps(merge, il2x_k128_ps(mask), address)
#define il2x_mm256_mask_expandloadu_ps(address, mask, merge) _mm256_mask_expandloadu_ps(merge, il2x_k256_ps(mask), address)
#define il2x_mm_mask_loadu_pd(address, mask, merge) _mm_mask_loadu_pd(merge, il2x_k128_pd(mask), address)
#define il2x_mm256_mask_loadu_pd(address, mask, merge) _mm256_mask_loadu_pd(merge, il2x_k256_pd(mask), address)
#define il2x_mm_mask_loadu_epi32(address, mask, merge) _mm_mask_loadu_epi32(merge, il2x_k128_epi32(mask), address)
#define il2x_mm256_mask_loadu_epi32(address, mask, merge) _mm256_mask_loadu_epi32(merge, il2x_k256_epi32(mask), address)
#define il2x_mm_mask_loadu_epi64(address, mask, merge) _mm_mask_loadu_epi64(merge, il2x_k128_epi64(mask), address)
#define il2x_mm256_mask_loadu_epi64(address, mask, merge) _mm256_mask_loadu_epi64(merge, il2x_k256_epi64(mask), address)
#define il2x_mm_mask_loadu_ps(address, mask, merge) _mm_mask_loadu_ps(merge, il2x_k128_ps(mask), address)
#define il2x_mm256_mask_loadu_ps(address, mask, merge) _mm256_mask_loadu_ps(merge, il2x_k256_ps(mask), address)
#define il2x_mm_mask_load_pd(address, mask, merge) _mm_mask_load_pd(merge, il2x_k128_pd(mask), address)
#define il2x_mm256_mask_load_pd(address, mask, merge) _mm256_mask_load_pd(merge, il2x_k256_pd(mask), address)
#define il2x_mm_mask_load_epi32(address, mask, merge) _mm_mask_load_epi32(merge, il2x_k128_epi32(mask), address)
#define il2x_mm256_mask_load_epi32(address, mask, merge) _mm256_mask_load_epi32(merge, il2x_k256_epi32(mask), address)
#define il2x_mm_mask_load_epi64(address, mask, merge) _mm_mask_load_epi64(merge, il2x_k128_epi64(mask), address)
#define il2x_mm256_mask_load_epi64(address, mask, merge) _mm256_mask_load_epi64(merge, il2x_k256_epi64(mask), address)
#define il2x_mm_mask_load_ps(address, mask, merge) _mm_mask_load_ps(merge, il2x_k128_ps(mask), address)
#define il2x_mm256_mask_load_ps(address, mask, merge) _mm256_mask_load_ps(merge, il2x_k256_ps(mask), address)
#define il2x_mm_mask_storeu_pd(address, mask, source) _mm_mask_storeu_pd(address, il2x_k128_pd(mask), source)
#define il2x_mm256_mask_storeu_pd(address, mask, source) _mm256_mask_storeu_pd(address, il2x_k256_pd(mask), source)
#define il2x_mm_mask_storeu_epi32(address, mask, source) _mm_mask_storeu_epi32(address, il2x_k128_epi32(mask), source)
#define il2x_mm256_mask_storeu_epi32(address, mask, source) _mm256_mask_storeu_epi32(address, il2x_k256_epi32(mask), source)
#define il2x_mm_mask_storeu_epi64(address, mask, source) _mm_mask_storeu_epi64(address, il2x_k128_epi64(mask), source)
#define il2x_mm256_mask_storeu_epi64(address, mask, source) _mm256_mask_storeu_epi64(address, il2x_k256_epi64(mask), source)
#define il2x_mm_mask_storeu_ps(address, mask, source) _mm_mask_storeu_ps(address, il2x_k128_ps(mask), source)
#define il2x_mm256_mask_storeu_ps(address, mask, source) _mm256_mask_storeu_ps(address, il2x_k256_ps(mask), source)
#define il2x_mm_mask_store_pd(address, mask, source) _mm_mask_store_pd(address, il2x_k128_pd(mask), source)
#define il2x_mm256_mask_store_pd(address, mask, source) _mm256_mask_store_pd(address, il2x_k256_pd(mask), source)
#define il2x_mm_mask_store_epi32(address, mask, source) _mm_mask_store_epi32(address, il2x_k128_epi32(mask), source)
#define il2x_mm256_mask_store_epi32(address, mask, source) _mm256_mask_store_epi32(address, il2x_k256_epi32(mask), source)
#define il2x_mm_mask_store_epi64(address, mask, source) _mm_mask_store_epi64(address, il2x_k128_epi64(mask), source)
#define il2x_mm256_mask_store_epi64(address, mask, source) _mm256_mask_store_epi64(address, il2x_k256_epi64(mask), source)
#define il2x_mm_mask_store_ps(address, mask, source) _mm_mask_store_ps(address, il2x_k128_ps(mask), source)
#define il2x_mm256_mask_store_ps(address, mask, source) _mm256_mask_store_ps(address, il2x_k256_ps(mask), source)
#define il2x_mm512_mask_loadu_epi8(address, mask, merge) _mm512_mask_loadu_epi8(merge, il2x_k512_epi8(mask), address)
#define il2x_mm512_mask_loadu_epi16(address, mask, merge) _mm512_mask_loadu_epi16(merge, il2x_k512_epi16(mask), address)
#define il2x_mm512_mask_storeu_epi8(address, mask, source) _mm512_mask_storeu_epi8(address, il2x_k512_epi8(mask), source)
#define il2x_mm512_mask_storeu_epi16(address, mask, source) _mm512_mask_storeu_epi16(address, il2x_k512_epi16(mask), source)
#define il2x_mm256_movemask_epi8_k(value) ((int)il2x_k256_epi8(value))
#define il2x_mm512_movemask_epi8_k(value) ((long long)il2x_k512_epi8(value))
#define il2x_mm512_movemask_epi16_k(value) ((int)il2x_k512_epi16(value))
#define il2x_mm_mask_blend_epi8(left, right, mask) _mm_mask_blend_epi8(il2x_k128_epi8(mask), left, right)
#define il2x_mm_mask_blend_epi16(left, right, mask) _mm_mask_blend_epi16(il2x_k128_epi16(mask), left, right)
#define il2x_mm256_mask_blend_epi8(left, right, mask) _mm256_mask_blend_epi8(il2x_k256_epi8(mask), left, right)
#define il2x_mm256_mask_blend_epi16(left, right, mask) _mm256_mask_blend_epi16(il2x_k256_epi16(mask), left, right)
#define il2x_mm_mask_loadu_epi8(address, mask, merge) _mm_mask_loadu_epi8(merge, il2x_k128_epi8(mask), address)
#define il2x_mm256_mask_loadu_epi8(address, mask, merge) _mm256_mask_loadu_epi8(merge, il2x_k256_epi8(mask), address)
#define il2x_mm_mask_loadu_epi16(address, mask, merge) _mm_mask_loadu_epi16(merge, il2x_k128_epi16(mask), address)
#define il2x_mm256_mask_loadu_epi16(address, mask, merge) _mm256_mask_loadu_epi16(merge, il2x_k256_epi16(mask), address)
#define il2x_mm_mask_storeu_epi8(address, mask, source) _mm_mask_storeu_epi8(address, il2x_k128_epi8(mask), source)
#define il2x_mm256_mask_storeu_epi8(address, mask, source) _mm256_mask_storeu_epi8(address, il2x_k256_epi8(mask), source)
#define il2x_mm_mask_storeu_epi16(address, mask, source) _mm_mask_storeu_epi16(address, il2x_k128_epi16(mask), source)
#define il2x_mm256_mask_storeu_epi16(address, mask, source) _mm256_mask_storeu_epi16(address, il2x_k256_epi16(mask), source)
#define il2x_mm_movemask_pd_k(value) ((int)il2x_k128_pd(value))
#define il2x_mm_movemask_epi16_k(value) ((int)il2x_k128_epi16(value))
#define il2x_mm_movemask_epi32_k(value) ((int)il2x_k128_epi32(value))
#define il2x_mm_movemask_epi64_k(value) ((int)il2x_k128_epi64(value))
#define il2x_mm_movemask_ps_k(value) ((int)il2x_k128_ps(value))
#define il2x_mm256_movemask_pd_k(value) ((int)il2x_k256_pd(value))
#define il2x_mm256_movemask_epi32_k(value) ((int)il2x_k256_epi32(value))
#define il2x_mm256_movemask_epi64_k(value) ((int)il2x_k256_epi64(value))
#define il2x_mm256_movemask_ps_k(value) ((int)il2x_k256_ps(value))
#define il2x_mm512_movemask_pd_k(value) ((int)il2x_k512_pd(value))
#define il2x_mm512_movemask_epi64_k(value) ((int)il2x_k512_epi64(value))

/*
 * AVX-512 on floating point vectors: the bit operations (the instruction is one of integers), GetMantissa,
 * whose two parts are two operands of the intrinsic, and what gives a mask register where the managed method
 * gives a vector with all bits of an element set or clear (Classify, the comparisons on 128 and 256 bits).
 */
#define il2x_mm512_getmant_pd(value, control) _mm512_getmant_pd(value, (_MM_MANTISSA_NORM_ENUM)((control) & 3), (_MM_MANTISSA_SIGN_ENUM)(((control) >> 2) & 3))
#define il2x_mm512_getmant_ps(value, control) _mm512_getmant_ps(value, (_MM_MANTISSA_NORM_ENUM)((control) & 3), (_MM_MANTISSA_SIGN_ENUM)(((control) >> 2) & 3))
#define il2x_mm512_ternarylogic_pd(a, b, c, control) _mm512_castsi512_pd(_mm512_ternarylogic_epi64(_mm512_castpd_si512(a), _mm512_castpd_si512(b), _mm512_castpd_si512(c), control))
#define il2x_mm512_ternarylogic_ps(a, b, c, control) _mm512_castsi512_ps(_mm512_ternarylogic_epi32(_mm512_castps_si512(a), _mm512_castps_si512(b), _mm512_castps_si512(c), control))
#define il2x_mm_cmp_pd_k(left, right, mode) _mm_castsi128_pd(_mm_movm_epi64(_mm_cmp_pd_mask(left, right, mode)))
#define il2x_mm_cmp_ps_k(left, right, mode) _mm_castsi128_ps(_mm_movm_epi32(_mm_cmp_ps_mask(left, right, mode)))
#define il2x_mm256_cmp_pd_k(left, right, mode) _mm256_castsi256_pd(_mm256_movm_epi64(_mm256_cmp_pd_mask(left, right, mode)))
#define il2x_mm256_cmp_ps_k(left, right, mode) _mm256_castsi256_ps(_mm256_movm_epi32(_mm256_cmp_ps_mask(left, right, mode)))
#define il2x_mm_getmant_pd(value, control) _mm_getmant_pd(value, (_MM_MANTISSA_NORM_ENUM)((control) & 3), (_MM_MANTISSA_SIGN_ENUM)(((control) >> 2) & 3))
#define il2x_mm_getmant_ps(value, control) _mm_getmant_ps(value, (_MM_MANTISSA_NORM_ENUM)((control) & 3), (_MM_MANTISSA_SIGN_ENUM)(((control) >> 2) & 3))
#define il2x_mm256_getmant_pd(value, control) _mm256_getmant_pd(value, (_MM_MANTISSA_NORM_ENUM)((control) & 3), (_MM_MANTISSA_SIGN_ENUM)(((control) >> 2) & 3))
#define il2x_mm256_getmant_ps(value, control) _mm256_getmant_ps(value, (_MM_MANTISSA_NORM_ENUM)((control) & 3), (_MM_MANTISSA_SIGN_ENUM)(((control) >> 2) & 3))
#define il2x_mm_ternarylogic_pd(a, b, c, control) _mm_castsi128_pd(_mm_ternarylogic_epi64(_mm_castpd_si128(a), _mm_castpd_si128(b), _mm_castpd_si128(c), control))
#define il2x_mm_ternarylogic_ps(a, b, c, control) _mm_castsi128_ps(_mm_ternarylogic_epi32(_mm_castps_si128(a), _mm_castps_si128(b), _mm_castps_si128(c), control))
#define il2x_mm256_ternarylogic_pd(a, b, c, control) _mm256_castsi256_pd(_mm256_ternarylogic_epi64(_mm256_castpd_si256(a), _mm256_castpd_si256(b), _mm256_castpd_si256(c), control))
#define il2x_mm256_ternarylogic_ps(a, b, c, control) _mm256_castsi256_ps(_mm256_ternarylogic_epi32(_mm256_castps_si256(a), _mm256_castps_si256(b), _mm256_castps_si256(c), control))
#define il2x_mm512_fpclass_pd(value, control) _mm512_castsi512_pd(_mm512_movm_epi64(_mm512_fpclass_pd_mask(value, control)))
#define il2x_mm512_fpclass_ps(value, control) _mm512_castsi512_ps(_mm512_movm_epi32(_mm512_fpclass_ps_mask(value, control)))
#define il2x_mm_fpclass_pd(value, control) _mm_castsi128_pd(_mm_movm_epi64(_mm_fpclass_pd_mask(value, control)))
#define il2x_mm_fpclass_ps(value, control) _mm_castsi128_ps(_mm_movm_epi32(_mm_fpclass_ps_mask(value, control)))
#define il2x_mm256_fpclass_pd(value, control) _mm256_castsi256_pd(_mm256_movm_epi64(_mm256_fpclass_pd_mask(value, control)))
#define il2x_mm256_fpclass_ps(value, control) _mm256_castsi256_ps(_mm256_movm_epi32(_mm256_fpclass_ps_mask(value, control)))

/*
 * AVX-512 on the lowest element of a vector: a managed method with one operand takes the upper elements of
 * the result from it too, where the intrinsic has an operand of its own for them.
 */
#define il2x_mm_getexp_sd_1(value) _mm_getexp_sd(value, value)
#define il2x_mm_getexp_ss_1(value) _mm_getexp_ss(value, value)
#define il2x_mm_getmant_sd_1(value, control) _mm_getmant_sd(value, value, (_MM_MANTISSA_NORM_ENUM)((control) & 3), (_MM_MANTISSA_SIGN_ENUM)(((control) >> 2) & 3))
#define il2x_mm_getmant_sd(upper, value, control) _mm_getmant_sd(upper, value, (_MM_MANTISSA_NORM_ENUM)((control) & 3), (_MM_MANTISSA_SIGN_ENUM)(((control) >> 2) & 3))
#define il2x_mm_getmant_ss_1(value, control) _mm_getmant_ss(value, value, (_MM_MANTISSA_NORM_ENUM)((control) & 3), (_MM_MANTISSA_SIGN_ENUM)(((control) >> 2) & 3))
#define il2x_mm_getmant_ss(upper, value, control) _mm_getmant_ss(upper, value, (_MM_MANTISSA_NORM_ENUM)((control) & 3), (_MM_MANTISSA_SIGN_ENUM)(((control) >> 2) & 3))
#define il2x_mm_rcp14_sd_1(value) _mm_rcp14_sd(value, value)
#define il2x_mm_rcp14_ss_1(value) _mm_rcp14_ss(value, value)
#define il2x_mm_rsqrt14_sd_1(value) _mm_rsqrt14_sd(value, value)
#define il2x_mm_rsqrt14_ss_1(value) _mm_rsqrt14_ss(value, value)
#define il2x_mm_roundscale_sd_1(value, control) _mm_roundscale_sd(value, value, control)
#define il2x_mm_roundscale_ss_1(value, control) _mm_roundscale_ss(value, value, control)
#define il2x_mm_fpclass_sd(value, control) _mm_castsi128_pd(_mm_movm_epi64(_mm_fpclass_sd_mask(value, control)))
#define il2x_mm_fpclass_ss(value, control) _mm_castsi128_ps(_mm_movm_epi32(_mm_fpclass_ss_mask(value, control)))
#define il2x_mm_reduce_sd_1(value, control) _mm_reduce_sd(value, value, control)
#define il2x_mm_reduce_ss_1(value, control) _mm_reduce_ss(value, value, control)

/*
 * The methods that take an address in place of a vector, and the ones that pick elements by a mask (SSE to AVX2).
 * A number of 2 or 4 bytes is read and written byte by byte, since the address may be any, and what is read
 * is as many bytes as the instruction of .NET reads there. The mask of the floating point forms of AVX is
 * a vector of floats in .NET and one of whole numbers in C.
 */
#if defined(IL2X_GNU_EXTENSIONS)
IL2X_SIMD_INLINE __m128i il2x_mm_loadu_si16(const void* address) { unsigned short value; __builtin_memcpy(&value, address, 2); return _mm_cvtsi32_si128(value); }
IL2X_SIMD_INLINE __m128i il2x_mm_loadu_si32(const void* address) { int value; __builtin_memcpy(&value, address, 4); return _mm_cvtsi32_si128(value); }
IL2X_SIMD_INLINE void il2x_mm_storeu_si32(void* address, __m128i source) { int value = _mm_cvtsi128_si32(source); __builtin_memcpy(address, &value, 4); }
#else
#define il2x_mm_loadu_si16(address) _mm_loadu_si16(address)
#define il2x_mm_loadu_si32(address) _mm_loadu_si32(address)
#define il2x_mm_storeu_si32(address, source) _mm_storeu_si32(address, source)
#endif
#define il2x_mm_maskload_pd(address, mask) _mm_maskload_pd(address, _mm_castpd_si128(mask))
#define il2x_mm_maskload_ps(address, mask) _mm_maskload_ps(address, _mm_castps_si128(mask))
#define il2x_mm256_maskload_pd(address, mask) _mm256_maskload_pd(address, _mm256_castpd_si256(mask))
#define il2x_mm256_maskload_ps(address, mask) _mm256_maskload_ps(address, _mm256_castps_si256(mask))
#define il2x_mm_maskstore_pd(address, mask, source) _mm_maskstore_pd(address, _mm_castpd_si128(mask), source)
#define il2x_mm256_maskstore_pd(address, mask, source) _mm256_maskstore_pd(address, _mm256_castpd_si256(mask), source)
#define il2x_mm_maskstore_ps(address, mask, source) _mm_maskstore_ps(address, _mm_castps_si128(mask), source)
#define il2x_mm256_maskstore_ps(address, mask, source) _mm256_maskstore_ps(address, _mm256_castps_si256(mask), source)
#define il2x_mm_broadcastb_at(address) _mm_broadcastb_epi8(_mm_cvtsi32_si128(*(const unsigned char*)(address)))
#define il2x_mm_broadcastw_at(address) _mm_broadcastw_epi16(il2x_mm_loadu_si16(address))
#define il2x_mm_broadcastd_at(address) _mm_broadcastd_epi32(il2x_mm_loadu_si32(address))
#define il2x_mm_broadcastq_at(address) _mm_broadcastq_epi64(_mm_loadl_epi64((const __m128i*)(address)))
#define il2x_mm256_broadcastb_at(address) _mm256_broadcastb_epi8(_mm_cvtsi32_si128(*(const unsigned char*)(address)))
#define il2x_mm256_broadcastsi128_at(address) _mm256_broadcastsi128_si256(_mm_loadu_si128((const __m128i*)(address)))
#define il2x_mm256_broadcastw_at(address) _mm256_broadcastw_epi16(il2x_mm_loadu_si16(address))
#define il2x_mm256_cvtepu8_epi16_at(address) _mm256_cvtepu8_epi16(_mm_loadu_si128((const __m128i*)(address)))
#define il2x_mm256_cvtepi8_epi16_at(address) _mm256_cvtepi8_epi16(_mm_loadu_si128((const __m128i*)(address)))
#define il2x_mm256_broadcastd_at(address) _mm256_broadcastd_epi32(il2x_mm_loadu_si32(address))
#define il2x_mm256_cvtepu8_epi32_at(address) _mm256_cvtepu8_epi32(_mm_loadl_epi64((const __m128i*)(address)))
#define il2x_mm256_cvtepi16_epi32_at(address) _mm256_cvtepi16_epi32(_mm_loadu_si128((const __m128i*)(address)))
#define il2x_mm256_cvtepi8_epi32_at(address) _mm256_cvtepi8_epi32(_mm_loadl_epi64((const __m128i*)(address)))
#define il2x_mm256_cvtepu16_epi32_at(address) _mm256_cvtepu16_epi32(_mm_loadu_si128((const __m128i*)(address)))
#define il2x_mm256_broadcastq_at(address) _mm256_broadcastq_epi64(_mm_loadl_epi64((const __m128i*)(address)))
#define il2x_mm256_cvtepu8_epi64_at(address) _mm256_cvtepu8_epi64(il2x_mm_loadu_si32(address))
#define il2x_mm256_cvtepi16_epi64_at(address) _mm256_cvtepi16_epi64(_mm_loadl_epi64((const __m128i*)(address)))
#define il2x_mm256_cvtepi32_epi64_at(address) _mm256_cvtepi32_epi64(_mm_loadu_si128((const __m128i*)(address)))
#define il2x_mm256_cvtepi8_epi64_at(address) _mm256_cvtepi8_epi64(il2x_mm_loadu_si32(address))
#define il2x_mm256_cvtepu16_epi64_at(address) _mm256_cvtepu16_epi64(_mm_loadl_epi64((const __m128i*)(address)))
#define il2x_mm256_cvtepu32_epi64_at(address) _mm256_cvtepu32_epi64(_mm_loadu_si128((const __m128i*)(address)))
#define il2x_mm_rcp_ss_2(upper, value) _mm_move_ss(upper, _mm_rcp_ss(value))
#define il2x_mm_rsqrt_ss_2(upper, value) _mm_move_ss(upper, _mm_rsqrt_ss(value))
#define il2x_mm_sqrt_ss_2(upper, value) _mm_move_ss(upper, _mm_sqrt_ss(value))
#define il2x_mm_prefetch_t0(address) _mm_prefetch((const char*)(address), _MM_HINT_T0)
#define il2x_mm_prefetch_t1(address) _mm_prefetch((const char*)(address), _MM_HINT_T1)
#define il2x_mm_prefetch_t2(address) _mm_prefetch((const char*)(address), _MM_HINT_T2)
#define il2x_mm_prefetch_nta(address) _mm_prefetch((const char*)(address), _MM_HINT_NTA)
#define il2x_mm_maskmoveu_si128(source, mask, address) _mm_maskmoveu_si128(source, mask, (char*)(address))
#define il2x_mm_extract_ps_f32(value, index) _mm_cvtss_f32(_mm_castsi128_ps(_mm_cvtsi32_si128(_mm_extract_ps(value, index))))
#define il2x_mm_cvtepu8_epi16_at(address) _mm_cvtepu8_epi16(_mm_loadl_epi64((const __m128i*)(address)))
#define il2x_mm_cvtepi8_epi16_at(address) _mm_cvtepi8_epi16(_mm_loadl_epi64((const __m128i*)(address)))
#define il2x_mm_cvtepu8_epi32_at(address) _mm_cvtepu8_epi32(il2x_mm_loadu_si32(address))
#define il2x_mm_cvtepi16_epi32_at(address) _mm_cvtepi16_epi32(_mm_loadl_epi64((const __m128i*)(address)))
#define il2x_mm_cvtepi8_epi32_at(address) _mm_cvtepi8_epi32(il2x_mm_loadu_si32(address))
#define il2x_mm_cvtepu16_epi32_at(address) _mm_cvtepu16_epi32(_mm_loadl_epi64((const __m128i*)(address)))
#define il2x_mm_cvtepu8_epi64_at(address) _mm_cvtepu8_epi64(il2x_mm_loadu_si16(address))
#define il2x_mm_cvtepi16_epi64_at(address) _mm_cvtepi16_epi64(il2x_mm_loadu_si32(address))
#define il2x_mm_cvtepi32_epi64_at(address) _mm_cvtepi32_epi64(_mm_loadl_epi64((const __m128i*)(address)))
#define il2x_mm_cvtepi8_epi64_at(address) _mm_cvtepi8_epi64(il2x_mm_loadu_si16(address))
#define il2x_mm_cvtepu16_epi64_at(address) _mm_cvtepu16_epi64(il2x_mm_loadu_si32(address))
#define il2x_mm_cvtepu32_epi64_at(address) _mm_cvtepu32_epi64(_mm_loadl_epi64((const __m128i*)(address)))

/*
 * BMI2 and CPUID. The product of two 32 bit numbers is plain C: GCC has no _mulx_u32 for 64 bit programs, and the
 * compilers pick the instruction themselves.
 */
IL2X_SIMD_INLINE il2x_u32 il2x_mulx_u32(il2x_u32 left, il2x_u32 right, void* high)
{
	il2x_u64 product = (il2x_u64)left * right;
	*(il2x_u32*)high = (il2x_u32)(product >> 32);
	return (il2x_u32)product;
}
#define il2x_mulx_u64(left, right, high) ((il2x_u64)_mulx_u64(left, right, (void*)(high)))

#if !defined(IL2X_COMPILER_MSVC)
#include <cpuid.h>
#endif
IL2X_SIMD_INLINE void il2x_x86_cpuid(void* registers, il2x_i32 function, il2x_i32 subFunction)
{
#if defined(IL2X_COMPILER_MSVC)
	__cpuidex((int*)registers, function, subFunction);
#else
	unsigned int a = 0, b = 0, c = 0, d = 0;
	il2x_i32* values = (il2x_i32*)registers;
	__cpuid_count(function, subFunction, a, b, c, d);
	values[0] = (il2x_i32)a;
	values[1] = (il2x_i32)b;
	values[2] = (il2x_i32)c;
	values[3] = (il2x_i32)d;
#endif
}

/*
 * The instruction sets .NET has no class for (System.Runtime.Intrinsics.Extensions.X86; each but F16C is an
 * extension of --simd-extension, and a macro here is only used in a build that has it). Most methods there
 * name their intrinsic directly. What is here is what has other types in a method:
 *
 *  - The bit shuffle of AVX-512 BITALG gives a mask register, and a method a vector with all bits of the true
 *    bytes.
 *  - VP2INTERSECT gives two mask registers, and a method has each written to an address as such a vector.
 *    These are functions, which Clang and GCC only take in a build with the instructions; the C compiler of
 *    Microsoft takes every intrinsic in every build.
 *  - A BFloat16 number is 16 bits in a vector of ushort to a method. To Clang and GCC a vector of such numbers
 *    is a type of its own (a cast between vector types of one size changes no bit); to the C compiler of
 *    Microsoft it is the vector of whole numbers.
 *  - The conversions of AVX-NE-CONVERT read their numbers from an address, which the intrinsics take as the
 *    address of a vector, and the two parts of VCVTNE2PS2BF16 are named the other way round.
 */
#define il2x_mm512_bitshuffle_epi64(value, indices) _mm512_movm_epi8(_mm512_bitshuffle_epi64_mask(value, indices))
#define il2x_mm256_bitshuffle_epi64(value, indices) _mm256_movm_epi8(_mm256_bitshuffle_epi64_mask(value, indices))
#define il2x_mm_bitshuffle_epi64(value, indices) _mm_movm_epi8(_mm_bitshuffle_epi64_mask(value, indices))

#if defined(__AVX512VP2INTERSECT__) || defined(IL2X_COMPILER_MSVC)
#define IL2X_X86_INTERSECT(PREFIX, VECTOR, BITS, MASK, STORE) \
IL2X_SIMD_INLINE void il2x##PREFIX##_2intersect_epi##BITS(VECTOR left, VECTOR right, void* left_found, void* right_found) \
{ \
	MASK left_mask, right_mask; \
	PREFIX##_2intersect_epi##BITS(left, right, &left_mask, &right_mask); \
	STORE(left_found, PREFIX##_movm_epi##BITS(left_mask)); \
	STORE(right_found, PREFIX##_movm_epi##BITS(right_mask)); \
}
#define IL2X_X86_STORE512(at, value) _mm512_storeu_si512((void*)(at), value)
#define IL2X_X86_STORE256(at, value) _mm256_storeu_si256((__m256i*)(at), value)
#define IL2X_X86_STORE128(at, value) _mm_storeu_si128((__m128i*)(at), value)
IL2X_X86_INTERSECT(_mm512, __m512i, 32, __mmask16, IL2X_X86_STORE512)
IL2X_X86_INTERSECT(_mm512, __m512i, 64, __mmask8, IL2X_X86_STORE512)
IL2X_X86_INTERSECT(_mm256, __m256i, 32, __mmask8, IL2X_X86_STORE256)
IL2X_X86_INTERSECT(_mm256, __m256i, 64, __mmask8, IL2X_X86_STORE256)
IL2X_X86_INTERSECT(_mm, __m128i, 32, __mmask8, IL2X_X86_STORE128)
IL2X_X86_INTERSECT(_mm, __m128i, 64, __mmask8, IL2X_X86_STORE128)
#endif

#if defined(IL2X_COMPILER_MSVC)
#define IL2X_X86_AS(TYPE, value) (value)
#else
#define IL2X_X86_AS(TYPE, value) ((TYPE)(value))
#endif
#define il2x_mm512_cvtneps_pbh(value) IL2X_X86_AS(__m256i, _mm512_cvtneps_pbh(value))
#define il2x_mm256_cvtneps_pbh(value) IL2X_X86_AS(__m128i, _mm256_cvtneps_pbh(value))
#define il2x_mm_cvtneps_pbh(value) IL2X_X86_AS(__m128i, _mm_cvtneps_pbh(value))
#define il2x_mm512_cvtne2ps_pbh(lower, upper) IL2X_X86_AS(__m512i, _mm512_cvtne2ps_pbh(upper, lower))
#define il2x_mm256_cvtne2ps_pbh(lower, upper) IL2X_X86_AS(__m256i, _mm256_cvtne2ps_pbh(upper, lower))
#define il2x_mm_cvtne2ps_pbh(lower, upper) IL2X_X86_AS(__m128i, _mm_cvtne2ps_pbh(upper, lower))
#define il2x_mm512_dpbf16_ps(addend, left, right) _mm512_dpbf16_ps(addend, IL2X_X86_AS(__m512bh, left), IL2X_X86_AS(__m512bh, right))
#define il2x_mm256_dpbf16_ps(addend, left, right) _mm256_dpbf16_ps(addend, IL2X_X86_AS(__m256bh, left), IL2X_X86_AS(__m256bh, right))
#define il2x_mm_dpbf16_ps(addend, left, right) _mm_dpbf16_ps(addend, IL2X_X86_AS(__m128bh, left), IL2X_X86_AS(__m128bh, right))

#define il2x_mm_cvtneebf16_ps(address) _mm_cvtneebf16_ps((const __m128bh*)(address))
#define il2x_mm256_cvtneebf16_ps(address) _mm256_cvtneebf16_ps((const __m256bh*)(address))
#define il2x_mm_cvtneobf16_ps(address) _mm_cvtneobf16_ps((const __m128bh*)(address))
#define il2x_mm256_cvtneobf16_ps(address) _mm256_cvtneobf16_ps((const __m256bh*)(address))
#define il2x_mm_cvtneeph_ps(address) _mm_cvtneeph_ps((const __m128h*)(address))
#define il2x_mm256_cvtneeph_ps(address) _mm256_cvtneeph_ps((const __m256h*)(address))
#define il2x_mm_cvtneoph_ps(address) _mm_cvtneoph_ps((const __m128h*)(address))
#define il2x_mm256_cvtneoph_ps(address) _mm256_cvtneoph_ps((const __m256h*)(address))
#define il2x_mm_cvtneps_avx_pbh(value) IL2X_X86_AS(__m128i, _mm_cvtneps_avx_pbh(value))
#define il2x_mm256_cvtneps_avx_pbh(value) IL2X_X86_AS(__m128i, _mm256_cvtneps_avx_pbh(value))

/*
 * The two instructions of SM3 that make the words of the message. The C compiler of Microsoft (14.52) writes
 * VSM3MSG1 and VSM3MSG2 with the first two operands of the intrinsic alone: the register that is the first
 * operand of the instruction, and its result, is never loaded, and the third vector is not used (seen in the
 * assembly it writes, and in results that differ between a debug and a release build). So with that compiler
 * the two are the instructions of SSE2 that compute the same; VSM3RNDS2 is right there.
 */
#if defined(IL2X_COMPILER_MSVC)
#define IL2X_X86_ROL32(value, count) _mm_or_si128(_mm_slli_epi32(value, count), _mm_srli_epi32(value, 32 - (count)))
IL2X_SIMD_INLINE __m128i il2x_mm_sm3msg1_epi32(__m128i first, __m128i second, __m128i third)
{
	/* the three low numbers of the second vector are turned, the highest is not used */
	__m128i low = _mm_srli_si128(_mm_slli_si128(second, 4), 4);
	__m128i mixed = _mm_xor_si128(_mm_xor_si128(first, third), IL2X_X86_ROL32(low, 15));
	return _mm_xor_si128(mixed, _mm_xor_si128(IL2X_X86_ROL32(mixed, 15), IL2X_X86_ROL32(mixed, 23)));
}
IL2X_SIMD_INLINE __m128i il2x_mm_sm3msg2_epi32(__m128i first, __m128i second, __m128i third)
{
	__m128i words = _mm_xor_si128(_mm_xor_si128(IL2X_X86_ROL32(second, 7), third), first);
	/* the lowest word, in the place of the highest one, which it is mixed into */
	__m128i lowest = _mm_slli_si128(words, 12);
	return _mm_xor_si128(words, _mm_xor_si128(IL2X_X86_ROL32(lowest, 6), _mm_xor_si128(IL2X_X86_ROL32(lowest, 15), IL2X_X86_ROL32(lowest, 30))));
}
#else
#define il2x_mm_sm3msg1_epi32(first, second, third) _mm_sm3msg1_epi32(first, second, third)
#define il2x_mm_sm3msg2_epi32(first, second, third) _mm_sm3msg2_epi32(first, second, third)
#endif

#elif defined(IL2X_SIMD_ARM)

/* NEON has one vector type per element type */
#define IL2X_SIMD_VECTOR_S8X16(TYPE) IL2X_SIMD_VECTOR(TYPE, int8x16_t, vld1q_s8((const void*)at), vst1q_s8((void*)at, native))
#define IL2X_SIMD_VECTOR_U8X16(TYPE) IL2X_SIMD_VECTOR(TYPE, uint8x16_t, vld1q_u8((const void*)at), vst1q_u8((void*)at, native))
#define IL2X_SIMD_VECTOR_S16X8(TYPE) IL2X_SIMD_VECTOR(TYPE, int16x8_t, vld1q_s16((const void*)at), vst1q_s16((void*)at, native))
#define IL2X_SIMD_VECTOR_U16X8(TYPE) IL2X_SIMD_VECTOR(TYPE, uint16x8_t, vld1q_u16((const void*)at), vst1q_u16((void*)at, native))
#define IL2X_SIMD_VECTOR_S32X4(TYPE) IL2X_SIMD_VECTOR(TYPE, int32x4_t, vld1q_s32((const void*)at), vst1q_s32((void*)at, native))
#define IL2X_SIMD_VECTOR_U32X4(TYPE) IL2X_SIMD_VECTOR(TYPE, uint32x4_t, vld1q_u32((const void*)at), vst1q_u32((void*)at, native))
#define IL2X_SIMD_VECTOR_S64X2(TYPE) IL2X_SIMD_VECTOR(TYPE, int64x2_t, vld1q_s64((const void*)at), vst1q_s64((void*)at, native))
#define IL2X_SIMD_VECTOR_U64X2(TYPE) IL2X_SIMD_VECTOR(TYPE, uint64x2_t, vld1q_u64((const void*)at), vst1q_u64((void*)at, native))
#define IL2X_SIMD_VECTOR_F32X4(TYPE) IL2X_SIMD_VECTOR(TYPE, float32x4_t, vld1q_f32((const void*)at), vst1q_f32((void*)at, native))
#define IL2X_SIMD_VECTOR_F64X2(TYPE) IL2X_SIMD_VECTOR(TYPE, float64x2_t, vld1q_f64((const void*)at), vst1q_f64((void*)at, native))

/* and one of half the width, which is Vector64<T> */
#define IL2X_SIMD_VECTOR_S8X8(TYPE) IL2X_SIMD_VECTOR(TYPE, int8x8_t, vld1_s8((const void*)at), vst1_s8((void*)at, native))
#define IL2X_SIMD_VECTOR_U8X8(TYPE) IL2X_SIMD_VECTOR(TYPE, uint8x8_t, vld1_u8((const void*)at), vst1_u8((void*)at, native))
#define IL2X_SIMD_VECTOR_S16X4(TYPE) IL2X_SIMD_VECTOR(TYPE, int16x4_t, vld1_s16((const void*)at), vst1_s16((void*)at, native))
#define IL2X_SIMD_VECTOR_U16X4(TYPE) IL2X_SIMD_VECTOR(TYPE, uint16x4_t, vld1_u16((const void*)at), vst1_u16((void*)at, native))
#define IL2X_SIMD_VECTOR_S32X2(TYPE) IL2X_SIMD_VECTOR(TYPE, int32x2_t, vld1_s32((const void*)at), vst1_s32((void*)at, native))
#define IL2X_SIMD_VECTOR_U32X2(TYPE) IL2X_SIMD_VECTOR(TYPE, uint32x2_t, vld1_u32((const void*)at), vst1_u32((void*)at, native))
#define IL2X_SIMD_VECTOR_S64X1(TYPE) IL2X_SIMD_VECTOR(TYPE, int64x1_t, vld1_s64((const void*)at), vst1_s64((void*)at, native))
#define IL2X_SIMD_VECTOR_U64X1(TYPE) IL2X_SIMD_VECTOR(TYPE, uint64x1_t, vld1_u64((const void*)at), vst1_u64((void*)at, native))
#define IL2X_SIMD_VECTOR_F32X2(TYPE) IL2X_SIMD_VECTOR(TYPE, float32x2_t, vld1_f32((const void*)at), vst1_f32((void*)at, native))
#define IL2X_SIMD_VECTOR_F64X1(TYPE) IL2X_SIMD_VECTOR(TYPE, float64x1_t, vld1_f64((const void*)at), vst1_f64((void*)at, native))

/*
 * System.Runtime.Intrinsics.Arm.Aes: the product of two polynomials of 64 bits. The instruction takes its
 * numbers as a type of their own, which is a number for Clang and GCC and a vector register for cl.
 */
#if defined(IL2X_SIMD_ARM64)
#if defined(IL2X_COMPILER_MSVC)
#define il2x_arm_pmull_u64(left, right) vmull_p64(vcreate_p64(left), vcreate_p64(right))
#define il2x_arm_pmull_s64(left, right) vmull_p64(vcreate_p64((unsigned __int64)(left)), vcreate_p64((unsigned __int64)(right)))
#define il2x_arm_pmull_high_u64(left, right) vmull_high_p64(left, right)
#define il2x_arm_pmull_high_s64(left, right) vmull_high_p64(left, right)
#else
#define il2x_arm_pmull_u64(left, right) vreinterpretq_u64_p128(vmull_p64((poly64_t)(left), (poly64_t)(right)))
#define il2x_arm_pmull_s64(left, right) vreinterpretq_s64_p128(vmull_p64((poly64_t)(left), (poly64_t)(right)))
#define il2x_arm_pmull_high_u64(left, right) vreinterpretq_u64_p128(vmull_high_p64(vreinterpretq_p64_u64(left), vreinterpretq_p64_u64(right)))
#define il2x_arm_pmull_high_s64(left, right) vreinterpretq_s64_p128(vmull_high_p64(vreinterpretq_p64_s64(left), vreinterpretq_p64_s64(right)))
#endif
#endif

/* the instructions of System.Runtime.Intrinsics.Arm.ArmBase */
#if defined(IL2X_COMPILER_MSVC)
#define il2x_arm_clz32(value) ((int)_CountLeadingZeros((unsigned long)(value)))
#define il2x_arm_yield() __yield()
#if defined(IL2X_SIMD_ARM64)
#define il2x_arm_clz64(value) ((int)_CountLeadingZeros64((unsigned __int64)(value)))
#define il2x_arm_cls32(value) ((int)_CountLeadingSigns((long)(value)))
#define il2x_arm_cls64(value) ((int)_CountLeadingSigns64((__int64)(value)))
#define il2x_arm_mulh(left, right) __mulh(left, right)
#define il2x_arm_umulh(left, right) __umulh(left, right)
#define il2x_arm_rbit32(value) ((il2x_u32)__rbit((unsigned __int32)(value)))
#define il2x_arm_rbit64(value) ((il2x_u64)__rbitll((unsigned __int64)(value)))
#else
/* no RBIT of the compiler is known for 32 bit ARM here: the bits are swapped in halves */
IL2X_SIMD_INLINE il2x_u32 il2x_arm_rbit32(il2x_u32 value)
{
	value = ((value >> 1) & 0x55555555u) | ((value & 0x55555555u) << 1);
	value = ((value >> 2) & 0x33333333u) | ((value & 0x33333333u) << 2);
	value = ((value >> 4) & 0x0F0F0F0Fu) | ((value & 0x0F0F0F0Fu) << 4);
	value = ((value >> 8) & 0x00FF00FFu) | ((value & 0x00FF00FFu) << 8);
	return (value >> 16) | (value << 16);
}
#endif
#else
/* __builtin_clz is undefined for 0, the instruction is not */
IL2X_SIMD_INLINE int il2x_arm_clz32(il2x_u32 value) { return value == 0 ? 32 : __builtin_clz(value); }
#define il2x_arm_yield() __asm__ __volatile__("yield")
#if defined(IL2X_SIMD_ARM64)
__extension__ typedef unsigned long long il2x_arm_ull;
__extension__ typedef long long il2x_arm_ll;
__extension__ typedef __int128 il2x_arm_i128;
__extension__ typedef unsigned __int128 il2x_arm_u128;
IL2X_SIMD_INLINE int il2x_arm_clz64(il2x_u64 value) { return value == 0 ? 64 : __builtin_clzll((il2x_arm_ull)value); }
IL2X_SIMD_INLINE int il2x_arm_cls32(il2x_i32 value) { return __builtin_clrsb(value); }
IL2X_SIMD_INLINE int il2x_arm_cls64(il2x_i64 value) { return __builtin_clrsbll((il2x_arm_ll)value); }
IL2X_SIMD_INLINE il2x_i64 il2x_arm_mulh(il2x_i64 left, il2x_i64 right) { return (il2x_i64)(((il2x_arm_i128)left * right) >> 64); }
IL2X_SIMD_INLINE il2x_u64 il2x_arm_umulh(il2x_u64 left, il2x_u64 right) { return (il2x_u64)(((il2x_arm_u128)left * right) >> 64); }
#define il2x_arm_rbit64(value) ((il2x_u64)__rbitll((il2x_arm_ull)(value)))
#endif
#define il2x_arm_rbit32(value) ((il2x_u32)__rbit((il2x_u32)(value)))
#endif

/* The forms on a number of the size of a pointer (nint, nuint): the instruction on 64 bits in a 64 bit process,
 * the one on 32 bits otherwise. */
#if defined(IL2X_SIMD_ARM64)
#define il2x_arm_clz_pointer(value) il2x_arm_clz64((il2x_u64)(value))
#define il2x_arm_rbit_pointer(value) il2x_arm_rbit64((il2x_u64)(value))
#define il2x_arm_crc32_pointer(crc, data) __crc32d(crc, (il2x_u64)(data))
#define il2x_arm_crc32c_pointer(crc, data) __crc32cd(crc, (il2x_u64)(data))
#else
#define il2x_arm_clz_pointer(value) il2x_arm_clz32((il2x_u32)(value))
#define il2x_arm_rbit_pointer(value) il2x_arm_rbit32((il2x_u32)(value))
#define il2x_arm_crc32_pointer(crc, data) __crc32w(crc, (il2x_u32)(data))
#define il2x_arm_crc32c_pointer(crc, data) __crc32cw(crc, (il2x_u32)(data))
#endif

/*
 * The methods of System.Runtime.Intrinsics.Arm.AdvSimd whose managed signature has other vector types than the
 * NEON intrinsic: comparisons return a vector of the type they compare, bitwise operations exist for floating
 * point vectors, ... Reinterpreting a vector generates no code.
 */
/* ---- generated: NEON intrinsics with the types of the managed signatures ---- */
#define il2x_vandq_u32__f32_f32(a, b) vreinterpretq_f32_u32(vandq_u32(vreinterpretq_u32_f32(a), vreinterpretq_u32_f32(b)))
#define il2x_vandq_u64__f64_f64(a, b) vreinterpretq_f64_u64(vandq_u64(vreinterpretq_u64_f64(a), vreinterpretq_u64_f64(b)))
#define il2x_vorrq_u32__f32_f32(a, b) vreinterpretq_f32_u32(vorrq_u32(vreinterpretq_u32_f32(a), vreinterpretq_u32_f32(b)))
#define il2x_vorrq_u64__f64_f64(a, b) vreinterpretq_f64_u64(vorrq_u64(vreinterpretq_u64_f64(a), vreinterpretq_u64_f64(b)))
#define il2x_veorq_u32__f32_f32(a, b) vreinterpretq_f32_u32(veorq_u32(vreinterpretq_u32_f32(a), vreinterpretq_u32_f32(b)))
#define il2x_veorq_u64__f64_f64(a, b) vreinterpretq_f64_u64(veorq_u64(vreinterpretq_u64_f64(a), vreinterpretq_u64_f64(b)))
#define il2x_vbicq_u32__f32_f32(a, b) vreinterpretq_f32_u32(vbicq_u32(vreinterpretq_u32_f32(a), vreinterpretq_u32_f32(b)))
#define il2x_vbicq_u64__f64_f64(a, b) vreinterpretq_f64_u64(vbicq_u64(vreinterpretq_u64_f64(a), vreinterpretq_u64_f64(b)))
#define il2x_vornq_u32__f32_f32(a, b) vreinterpretq_f32_u32(vornq_u32(vreinterpretq_u32_f32(a), vreinterpretq_u32_f32(b)))
#define il2x_vornq_u64__f64_f64(a, b) vreinterpretq_f64_u64(vornq_u64(vreinterpretq_u64_f64(a), vreinterpretq_u64_f64(b)))
#define il2x_vmvnq_u8__s64(a) vreinterpretq_s64_u8(vmvnq_u8(vreinterpretq_u8_s64(a)))
#define il2x_vmvnq_u8__u64(a) vreinterpretq_u64_u8(vmvnq_u8(vreinterpretq_u8_u64(a)))
#define il2x_vmvnq_u32__f32(a) vreinterpretq_f32_u32(vmvnq_u32(vreinterpretq_u32_f32(a)))
#define il2x_vmvnq_u8__f64(a) vreinterpretq_f64_u8(vmvnq_u8(vreinterpretq_u8_f64(a)))
#define il2x_vbslq_s8__s8_s8_s8(a, b, c) vbslq_s8(vreinterpretq_u8_s8(a), b, c)
#define il2x_vbslq_s16__s16_s16_s16(a, b, c) vbslq_s16(vreinterpretq_u16_s16(a), b, c)
#define il2x_vbslq_s32__s32_s32_s32(a, b, c) vbslq_s32(vreinterpretq_u32_s32(a), b, c)
#define il2x_vbslq_s64__s64_s64_s64(a, b, c) vbslq_s64(vreinterpretq_u64_s64(a), b, c)
#define il2x_vbslq_f32__f32_f32_f32(a, b, c) vbslq_f32(vreinterpretq_u32_f32(a), b, c)
#define il2x_vbslq_f64__f64_f64_f64(a, b, c) vbslq_f64(vreinterpretq_u64_f64(a), b, c)
#define il2x_vabsq_s8__s8(a) vreinterpretq_u8_s8(vabsq_s8(a))
#define il2x_vabsq_s16__s16(a) vreinterpretq_u16_s16(vabsq_s16(a))
#define il2x_vabsq_s32__s32(a) vreinterpretq_u32_s32(vabsq_s32(a))
#define il2x_vceqq_s8__s8_s8(a, b) vreinterpretq_s8_u8(vceqq_s8(a, b))
#define il2x_vceqq_s16__s16_s16(a, b) vreinterpretq_s16_u16(vceqq_s16(a, b))
#define il2x_vceqq_s32__s32_s32(a, b) vreinterpretq_s32_u32(vceqq_s32(a, b))
#define il2x_vceqq_f32__f32_f32(a, b) vreinterpretq_f32_u32(vceqq_f32(a, b))
#define il2x_vcgtq_s8__s8_s8(a, b) vreinterpretq_s8_u8(vcgtq_s8(a, b))
#define il2x_vcgtq_s16__s16_s16(a, b) vreinterpretq_s16_u16(vcgtq_s16(a, b))
#define il2x_vcgtq_s32__s32_s32(a, b) vreinterpretq_s32_u32(vcgtq_s32(a, b))
#define il2x_vcgtq_f32__f32_f32(a, b) vreinterpretq_f32_u32(vcgtq_f32(a, b))
#define il2x_vcgeq_s8__s8_s8(a, b) vreinterpretq_s8_u8(vcgeq_s8(a, b))
#define il2x_vcgeq_s16__s16_s16(a, b) vreinterpretq_s16_u16(vcgeq_s16(a, b))
#define il2x_vcgeq_s32__s32_s32(a, b) vreinterpretq_s32_u32(vcgeq_s32(a, b))
#define il2x_vcgeq_f32__f32_f32(a, b) vreinterpretq_f32_u32(vcgeq_f32(a, b))
#define il2x_vcltq_s8__s8_s8(a, b) vreinterpretq_s8_u8(vcltq_s8(a, b))
#define il2x_vcltq_s16__s16_s16(a, b) vreinterpretq_s16_u16(vcltq_s16(a, b))
#define il2x_vcltq_s32__s32_s32(a, b) vreinterpretq_s32_u32(vcltq_s32(a, b))
#define il2x_vcltq_f32__f32_f32(a, b) vreinterpretq_f32_u32(vcltq_f32(a, b))
#define il2x_vcleq_s8__s8_s8(a, b) vreinterpretq_s8_u8(vcleq_s8(a, b))
#define il2x_vcleq_s16__s16_s16(a, b) vreinterpretq_s16_u16(vcleq_s16(a, b))
#define il2x_vcleq_s32__s32_s32(a, b) vreinterpretq_s32_u32(vcleq_s32(a, b))
#define il2x_vcleq_f32__f32_f32(a, b) vreinterpretq_f32_u32(vcleq_f32(a, b))
#define il2x_vtstq_s8__s8_s8(a, b) vreinterpretq_s8_u8(vtstq_s8(a, b))
#define il2x_vtstq_s16__s16_s16(a, b) vreinterpretq_s16_u16(vtstq_s16(a, b))
#define il2x_vtstq_s32__s32_s32(a, b) vreinterpretq_s32_u32(vtstq_s32(a, b))
#define il2x_vabdq_s8__s8_s8(a, b) vreinterpretq_u8_s8(vabdq_s8(a, b))
#define il2x_vabdq_s16__s16_s16(a, b) vreinterpretq_u16_s16(vabdq_s16(a, b))
#define il2x_vabdq_s32__s32_s32(a, b) vreinterpretq_u32_s32(vabdq_s32(a, b))
#define il2x_vshrq_n_u8__s8(a, b) vreinterpretq_s8_u8(vshrq_n_u8(vreinterpretq_u8_s8(a), (b)))
#define il2x_vshrq_n_u16__s16(a, b) vreinterpretq_s16_u16(vshrq_n_u16(vreinterpretq_u16_s16(a), (b)))
#define il2x_vshrq_n_u32__s32(a, b) vreinterpretq_s32_u32(vshrq_n_u32(vreinterpretq_u32_s32(a), (b)))
#define il2x_vshrq_n_u64__s64(a, b) vreinterpretq_s64_u64(vshrq_n_u64(vreinterpretq_u64_s64(a), (b)))
#define il2x_vshlq_u8__s8_s8(a, b) vreinterpretq_s8_u8(vshlq_u8(vreinterpretq_u8_s8(a), b))
#define il2x_vshlq_u16__s16_s16(a, b) vreinterpretq_s16_u16(vshlq_u16(vreinterpretq_u16_s16(a), b))
#define il2x_vshlq_u32__s32_s32(a, b) vreinterpretq_s32_u32(vshlq_u32(vreinterpretq_u32_s32(a), b))
#define il2x_vshlq_u64__s64_s64(a, b) vreinterpretq_s64_u64(vshlq_u64(vreinterpretq_u64_s64(a), b))
#define il2x_vrev16q_s8__s16(a) vreinterpretq_s16_s8(vrev16q_s8(vreinterpretq_s8_s16(a)))
#define il2x_vrev16q_u8__u16(a) vreinterpretq_u16_u8(vrev16q_u8(vreinterpretq_u8_u16(a)))
#define il2x_vrev32q_s8__s32(a) vreinterpretq_s32_s8(vrev32q_s8(vreinterpretq_s8_s32(a)))
#define il2x_vrev32q_u8__u32(a) vreinterpretq_u32_u8(vrev32q_u8(vreinterpretq_u8_u32(a)))
#define il2x_vrev64q_s8__s64(a) vreinterpretq_s64_s8(vrev64q_s8(vreinterpretq_s8_s64(a)))
#define il2x_vrev64q_u8__u64(a) vreinterpretq_u64_u8(vrev64q_u8(vreinterpretq_u8_u64(a)))
#define il2x_vrev32q_s16__s32(a) vreinterpretq_s32_s16(vrev32q_s16(vreinterpretq_s16_s32(a)))
#define il2x_vrev32q_u16__u32(a) vreinterpretq_u32_u16(vrev32q_u16(vreinterpretq_u16_u32(a)))
#define il2x_vrev64q_s16__s64(a) vreinterpretq_s64_s16(vrev64q_s16(vreinterpretq_s16_s64(a)))
#define il2x_vrev64q_u16__u64(a) vreinterpretq_u64_u16(vrev64q_u16(vreinterpretq_u16_u64(a)))
#define il2x_vrev64q_s32__s64(a) vreinterpretq_s64_s32(vrev64q_s32(vreinterpretq_s32_s64(a)))
#define il2x_vrev64q_u32__u64(a) vreinterpretq_u64_u32(vrev64q_u32(vreinterpretq_u32_u64(a)))
#define il2x_vsetq_lane_s8__s8(a, b, c) vsetq_lane_s8((c), a, (b))
#define il2x_vsetq_lane_u8__u8(a, b, c) vsetq_lane_u8((c), a, (b))
#define il2x_vsetq_lane_s16__s16(a, b, c) vsetq_lane_s16((c), a, (b))
#define il2x_vsetq_lane_u16__u16(a, b, c) vsetq_lane_u16((c), a, (b))
#define il2x_vsetq_lane_s32__s32(a, b, c) vsetq_lane_s32((c), a, (b))
#define il2x_vsetq_lane_u32__u32(a, b, c) vsetq_lane_u32((c), a, (b))
#define il2x_vsetq_lane_s64__s64(a, b, c) vsetq_lane_s64((c), a, (b))
#define il2x_vsetq_lane_u64__u64(a, b, c) vsetq_lane_u64((c), a, (b))
#define il2x_vsetq_lane_f32__f32(a, b, c) vsetq_lane_f32((c), a, (b))
#define il2x_vsetq_lane_f64__f64(a, b, c) vsetq_lane_f64((c), a, (b))

#if defined(IL2X_SIMD_ARM64)
#define il2x_vabsq_s64__s64(a) vreinterpretq_u64_s64(vabsq_s64(a))
#define il2x_vceqq_s64__s64_s64(a, b) vreinterpretq_s64_u64(vceqq_s64(a, b))
#define il2x_vceqq_f64__f64_f64(a, b) vreinterpretq_f64_u64(vceqq_f64(a, b))
#define il2x_vcgtq_s64__s64_s64(a, b) vreinterpretq_s64_u64(vcgtq_s64(a, b))
#define il2x_vcgtq_f64__f64_f64(a, b) vreinterpretq_f64_u64(vcgtq_f64(a, b))
#define il2x_vcgeq_s64__s64_s64(a, b) vreinterpretq_s64_u64(vcgeq_s64(a, b))
#define il2x_vcgeq_f64__f64_f64(a, b) vreinterpretq_f64_u64(vcgeq_f64(a, b))
#define il2x_vcltq_s64__s64_s64(a, b) vreinterpretq_s64_u64(vcltq_s64(a, b))
#define il2x_vcltq_f64__f64_f64(a, b) vreinterpretq_f64_u64(vcltq_f64(a, b))
#define il2x_vcleq_s64__s64_s64(a, b) vreinterpretq_s64_u64(vcleq_s64(a, b))
#define il2x_vcleq_f64__f64_f64(a, b) vreinterpretq_f64_u64(vcleq_f64(a, b))
#define il2x_vqtbl1q_s8__s8_s8(a, b) vqtbl1q_s8(a, vreinterpretq_u8_s8(b))
#endif
/* ---- end of generated ---- */

/*
 * The rest of System.Runtime.Intrinsics.Arm.AdvSimd (AdvSimd.Extended.cs). FNMADD and FNMSUB have no NEON function,
 * and the compilers make the instruction of the negated fused product.
 */
#if defined(IL2X_SIMD_ARM64)
#if defined(IL2X_COMPILER_MSVC)
#include <math.h>
#define il2x_arm_fmaf(a, b, c) fmaf(a, b, c)
#define il2x_arm_fma(a, b, c) fma(a, b, c)
#else
#define il2x_arm_fmaf(a, b, c) __builtin_fmaf(a, b, c)
#define il2x_arm_fma(a, b, c) __builtin_fma(a, b, c)
#endif
IL2X_SIMD_INLINE float il2x_vfnmas_f32(float a, float b, float c) { return -il2x_arm_fmaf(b, c, a); }
IL2X_SIMD_INLINE float il2x_vfnmss_f32(float a, float b, float c) { return il2x_arm_fmaf(b, c, -a); }
IL2X_SIMD_INLINE double il2x_vfnmad_f64(double a, double b, double c) { return -il2x_arm_fma(b, c, a); }
IL2X_SIMD_INLINE double il2x_vfnmsd_f64(double a, double b, double c) { return il2x_arm_fma(b, c, -a); }
#define il2x_vfnma_f64(a, b, c) vdup_n_f64(il2x_vfnmad_f64(vget_lane_f64(a, 0), vget_lane_f64(b, 0), vget_lane_f64(c, 0)))
#define il2x_vfnms_f64(a, b, c) vdup_n_f64(il2x_vfnmsd_f64(vget_lane_f64(a, 0), vget_lane_f64(b, 0), vget_lane_f64(c, 0)))
#endif

/*
 * Loads and stores of two to four vectors whose elements alternate in memory (LD2 to LD4, ST2 to ST4), and lookups in
 * tables of two to four vectors. NEON takes and returns the vectors as one struct; a method has each as a parameter
 * of its own, and a load writes each to the address it is given.
 */
#if defined(IL2X_SIMD_ARM64)
#define IL2X_NEON_SEVERAL(S, E, D, Q) \
IL2X_SIMD_INLINE void il2x_vld2_##S(const void* at, void* r0, void* r1) { D##x2_t v = vld2_##S((const E*)at); vst1_##S((E*)r0, v.val[0]); vst1_##S((E*)r1, v.val[1]); } \
IL2X_SIMD_INLINE void il2x_vst2_##S(void* at, D##_t v0, D##_t v1) { D##x2_t v; v.val[0] = v0; v.val[1] = v1; vst2_##S((E*)at, v); } \
IL2X_SIMD_INLINE void il2x_vld3_##S(const void* at, void* r0, void* r1, void* r2) { D##x3_t v = vld3_##S((const E*)at); vst1_##S((E*)r0, v.val[0]); vst1_##S((E*)r1, v.val[1]); vst1_##S((E*)r2, v.val[2]); } \
IL2X_SIMD_INLINE void il2x_vst3_##S(void* at, D##_t v0, D##_t v1, D##_t v2) { D##x3_t v; v.val[0] = v0; v.val[1] = v1; v.val[2] = v2; vst3_##S((E*)at, v); } \
IL2X_SIMD_INLINE void il2x_vld4_##S(const void* at, void* r0, void* r1, void* r2, void* r3) { D##x4_t v = vld4_##S((const E*)at); vst1_##S((E*)r0, v.val[0]); vst1_##S((E*)r1, v.val[1]); vst1_##S((E*)r2, v.val[2]); vst1_##S((E*)r3, v.val[3]); } \
IL2X_SIMD_INLINE void il2x_vst4_##S(void* at, D##_t v0, D##_t v1, D##_t v2, D##_t v3) { D##x4_t v; v.val[0] = v0; v.val[1] = v1; v.val[2] = v2; v.val[3] = v3; vst4_##S((E*)at, v); } \
IL2X_SIMD_INLINE void il2x_vld2q_##S(const void* at, void* r0, void* r1) { Q##x2_t v = vld2q_##S((const E*)at); vst1q_##S((E*)r0, v.val[0]); vst1q_##S((E*)r1, v.val[1]); } \
IL2X_SIMD_INLINE void il2x_vst2q_##S(void* at, Q##_t v0, Q##_t v1) { Q##x2_t v; v.val[0] = v0; v.val[1] = v1; vst2q_##S((E*)at, v); } \
IL2X_SIMD_INLINE void il2x_vld3q_##S(const void* at, void* r0, void* r1, void* r2) { Q##x3_t v = vld3q_##S((const E*)at); vst1q_##S((E*)r0, v.val[0]); vst1q_##S((E*)r1, v.val[1]); vst1q_##S((E*)r2, v.val[2]); } \
IL2X_SIMD_INLINE void il2x_vst3q_##S(void* at, Q##_t v0, Q##_t v1, Q##_t v2) { Q##x3_t v; v.val[0] = v0; v.val[1] = v1; v.val[2] = v2; vst3q_##S((E*)at, v); } \
IL2X_SIMD_INLINE void il2x_vld4q_##S(const void* at, void* r0, void* r1, void* r2, void* r3) { Q##x4_t v = vld4q_##S((const E*)at); vst1q_##S((E*)r0, v.val[0]); vst1q_##S((E*)r1, v.val[1]); vst1q_##S((E*)r2, v.val[2]); vst1q_##S((E*)r3, v.val[3]); } \
IL2X_SIMD_INLINE void il2x_vst4q_##S(void* at, Q##_t v0, Q##_t v1, Q##_t v2, Q##_t v3) { Q##x4_t v; v.val[0] = v0; v.val[1] = v1; v.val[2] = v2; v.val[3] = v3; vst4q_##S((E*)at, v); }
IL2X_NEON_SEVERAL(s8, int8_t, int8x8, int8x16)
IL2X_NEON_SEVERAL(u8, uint8_t, uint8x8, uint8x16)
IL2X_NEON_SEVERAL(s16, int16_t, int16x4, int16x8)
IL2X_NEON_SEVERAL(u16, uint16_t, uint16x4, uint16x8)
IL2X_NEON_SEVERAL(s32, int32_t, int32x2, int32x4)
IL2X_NEON_SEVERAL(u32, uint32_t, uint32x2, uint32x4)
IL2X_NEON_SEVERAL(s64, int64_t, int64x1, int64x2)
IL2X_NEON_SEVERAL(u64, uint64_t, uint64x1, uint64x2)
IL2X_NEON_SEVERAL(f32, float32_t, float32x2, float32x4)
IL2X_NEON_SEVERAL(f64, float64_t, float64x1, float64x2)

/* the indexes of a lookup are unsigned bytes for NEON and have the type of the table in a method */
#define IL2X_NEON_TABLES(S, D, Q, INDEX, INDEXQ) \
IL2X_SIMD_INLINE D##_t il2x_vqtbl2_##S(Q##_t t0, Q##_t t1, D##_t at) { Q##x2_t t; t.val[0] = t0; t.val[1] = t1; return vqtbl2_##S(t, INDEX(at)); } \
IL2X_SIMD_INLINE D##_t il2x_vqtbl3_##S(Q##_t t0, Q##_t t1, Q##_t t2, D##_t at) { Q##x3_t t; t.val[0] = t0; t.val[1] = t1; t.val[2] = t2; return vqtbl3_##S(t, INDEX(at)); } \
IL2X_SIMD_INLINE D##_t il2x_vqtbl4_##S(Q##_t t0, Q##_t t1, Q##_t t2, Q##_t t3, D##_t at) { Q##x4_t t; t.val[0] = t0; t.val[1] = t1; t.val[2] = t2; t.val[3] = t3; return vqtbl4_##S(t, INDEX(at)); } \
IL2X_SIMD_INLINE Q##_t il2x_vqtbl2q_##S(Q##_t t0, Q##_t t1, Q##_t at) { Q##x2_t t; t.val[0] = t0; t.val[1] = t1; return vqtbl2q_##S(t, INDEXQ(at)); } \
IL2X_SIMD_INLINE Q##_t il2x_vqtbl3q_##S(Q##_t t0, Q##_t t1, Q##_t t2, Q##_t at) { Q##x3_t t; t.val[0] = t0; t.val[1] = t1; t.val[2] = t2; return vqtbl3q_##S(t, INDEXQ(at)); } \
IL2X_SIMD_INLINE Q##_t il2x_vqtbl4q_##S(Q##_t t0, Q##_t t1, Q##_t t2, Q##_t t3, Q##_t at) { Q##x4_t t; t.val[0] = t0; t.val[1] = t1; t.val[2] = t2; t.val[3] = t3; return vqtbl4q_##S(t, INDEXQ(at)); } \
IL2X_SIMD_INLINE D##_t il2x_vqtbx2_##S(D##_t r, Q##_t t0, Q##_t t1, D##_t at) { Q##x2_t t; t.val[0] = t0; t.val[1] = t1; return vqtbx2_##S(r, t, INDEX(at)); } \
IL2X_SIMD_INLINE D##_t il2x_vqtbx3_##S(D##_t r, Q##_t t0, Q##_t t1, Q##_t t2, D##_t at) { Q##x3_t t; t.val[0] = t0; t.val[1] = t1; t.val[2] = t2; return vqtbx3_##S(r, t, INDEX(at)); } \
IL2X_SIMD_INLINE D##_t il2x_vqtbx4_##S(D##_t r, Q##_t t0, Q##_t t1, Q##_t t2, Q##_t t3, D##_t at) { Q##x4_t t; t.val[0] = t0; t.val[1] = t1; t.val[2] = t2; t.val[3] = t3; return vqtbx4_##S(r, t, INDEX(at)); } \
IL2X_SIMD_INLINE Q##_t il2x_vqtbx2q_##S(Q##_t r, Q##_t t0, Q##_t t1, Q##_t at) { Q##x2_t t; t.val[0] = t0; t.val[1] = t1; return vqtbx2q_##S(r, t, INDEXQ(at)); } \
IL2X_SIMD_INLINE Q##_t il2x_vqtbx3q_##S(Q##_t r, Q##_t t0, Q##_t t1, Q##_t t2, Q##_t at) { Q##x3_t t; t.val[0] = t0; t.val[1] = t1; t.val[2] = t2; return vqtbx3q_##S(r, t, INDEXQ(at)); } \
IL2X_SIMD_INLINE Q##_t il2x_vqtbx4q_##S(Q##_t r, Q##_t t0, Q##_t t1, Q##_t t2, Q##_t t3, Q##_t at) { Q##x4_t t; t.val[0] = t0; t.val[1] = t1; t.val[2] = t2; t.val[3] = t3; return vqtbx4q_##S(r, t, INDEXQ(at)); }
#define il2x_neon_index_u8(at) (at)
IL2X_NEON_TABLES(u8, uint8x8, uint8x16, il2x_neon_index_u8, il2x_neon_index_u8)
IL2X_NEON_TABLES(s8, int8x8, int8x16, vreinterpret_u8_s8, vreinterpretq_u8_s8)
#endif

/*
 * A method whose managed signature is not that of its NEON function: other vector types, the lowest element of a
 * vector where the function takes or returns a number (the other elements of such a result are 0, as the instruction
 * leaves them), a form on one float that arm_neon.h lacks (the form on two, upper element set to 0), or another
 * order of the parameters.
 */
/* ---- generated: more of NEON with the types of the managed signatures ---- */
#define il2x_vabs_s16__s16(a) vreinterpret_u16_s16(vabs_s16(a))
#define il2x_vabs_s32__s32(a) vreinterpret_u32_s32(vabs_s32(a))
#define il2x_vabs_s8__s8(a) vreinterpret_u8_s8(vabs_s8(a))
#define il2x_vcagtq_f32__f32_f32(a, b) vreinterpretq_f32_u32(vcagtq_f32(a, b))
#define il2x_vcagt_f32__f32_f32(a, b) vreinterpret_f32_u32(vcagt_f32(a, b))
#define il2x_vcageq_f32__f32_f32(a, b) vreinterpretq_f32_u32(vcageq_f32(a, b))
#define il2x_vcage_f32__f32_f32(a, b) vreinterpret_f32_u32(vcage_f32(a, b))
#define il2x_vcaltq_f32__f32_f32(a, b) vreinterpretq_f32_u32(vcaltq_f32(a, b))
#define il2x_vcalt_f32__f32_f32(a, b) vreinterpret_f32_u32(vcalt_f32(a, b))
#define il2x_vcaleq_f32__f32_f32(a, b) vreinterpretq_f32_u32(vcaleq_f32(a, b))
#define il2x_vcale_f32__f32_f32(a, b) vreinterpret_f32_u32(vcale_f32(a, b))
#define il2x_vabd_s16__s16_s16(a, b) vreinterpret_u16_s16(vabd_s16(a, b))
#define il2x_vabd_s32__s32_s32(a, b) vreinterpret_u32_s32(vabd_s32(a, b))
#define il2x_vabd_s8__s8_s8(a, b) vreinterpret_u8_s8(vabd_s8(a, b))
#define il2x_vabdl_s16__s16_s16(a, b) vreinterpretq_u32_s32(vabdl_s16(a, b))
#define il2x_vabdl_s32__s32_s32(a, b) vreinterpretq_u64_s64(vabdl_s32(a, b))
#define il2x_vabdl_s8__s8_s8(a, b) vreinterpretq_u16_s16(vabdl_s8(a, b))
#define il2x_vabdl_high_s16__s16_s16(a, b) vreinterpretq_u32_s32(vabdl_high_s16(a, b))
#define il2x_vabdl_high_s32__s32_s32(a, b) vreinterpretq_u64_s64(vabdl_high_s32(a, b))
#define il2x_vabdl_high_s8__s8_s8(a, b) vreinterpretq_u16_s16(vabdl_high_s8(a, b))
#define il2x_vabs_f32__f32(a) vset_lane_f32(0.0f, vabs_f32(a), 1)
#define il2x_vadd_f32__f32_f32(a, b) vset_lane_f32(0.0f, vadd_f32(a, b), 1)
#define il2x_vand_u64__f64_f64(a, b) vreinterpret_f64_u64(vand_u64(vreinterpret_u64_f64(a), vreinterpret_u64_f64(b)))
#define il2x_vand_u32__f32_f32(a, b) vreinterpret_f32_u32(vand_u32(vreinterpret_u32_f32(a), vreinterpret_u32_f32(b)))
#define il2x_vbic_u64__f64_f64(a, b) vreinterpret_f64_u64(vbic_u64(vreinterpret_u64_f64(a), vreinterpret_u64_f64(b)))
#define il2x_vbic_u32__f32_f32(a, b) vreinterpret_f32_u32(vbic_u32(vreinterpret_u32_f32(a), vreinterpret_u32_f32(b)))
#define il2x_vbsl_f64__f64_f64_f64(a, b, c) vbsl_f64(vreinterpret_u64_f64(a), b, c)
#define il2x_vbsl_s16__s16_s16_s16(a, b, c) vbsl_s16(vreinterpret_u16_s16(a), b, c)
#define il2x_vbsl_s32__s32_s32_s32(a, b, c) vbsl_s32(vreinterpret_u32_s32(a), b, c)
#define il2x_vbsl_s64__s64_s64_s64(a, b, c) vbsl_s64(vreinterpret_u64_s64(a), b, c)
#define il2x_vbsl_s8__s8_s8_s8(a, b, c) vbsl_s8(vreinterpret_u8_s8(a), b, c)
#define il2x_vbsl_f32__f32_f32_f32(a, b, c) vbsl_f32(vreinterpret_u32_f32(a), b, c)
#define il2x_vrndp_f32__f32(a) vset_lane_f32(0.0f, vrndp_f32(a), 1)
#define il2x_vceq_s16__s16_s16(a, b) vreinterpret_s16_u16(vceq_s16(a, b))
#define il2x_vceq_s32__s32_s32(a, b) vreinterpret_s32_u32(vceq_s32(a, b))
#define il2x_vceq_s8__s8_s8(a, b) vreinterpret_s8_u8(vceq_s8(a, b))
#define il2x_vceq_f32__f32_f32(a, b) vreinterpret_f32_u32(vceq_f32(a, b))
#define il2x_vcgt_s16__s16_s16(a, b) vreinterpret_s16_u16(vcgt_s16(a, b))
#define il2x_vcgt_s32__s32_s32(a, b) vreinterpret_s32_u32(vcgt_s32(a, b))
#define il2x_vcgt_s8__s8_s8(a, b) vreinterpret_s8_u8(vcgt_s8(a, b))
#define il2x_vcgt_f32__f32_f32(a, b) vreinterpret_f32_u32(vcgt_f32(a, b))
#define il2x_vcge_s16__s16_s16(a, b) vreinterpret_s16_u16(vcge_s16(a, b))
#define il2x_vcge_s32__s32_s32(a, b) vreinterpret_s32_u32(vcge_s32(a, b))
#define il2x_vcge_s8__s8_s8(a, b) vreinterpret_s8_u8(vcge_s8(a, b))
#define il2x_vcge_f32__f32_f32(a, b) vreinterpret_f32_u32(vcge_f32(a, b))
#define il2x_vclt_s16__s16_s16(a, b) vreinterpret_s16_u16(vclt_s16(a, b))
#define il2x_vclt_s32__s32_s32(a, b) vreinterpret_s32_u32(vclt_s32(a, b))
#define il2x_vclt_s8__s8_s8(a, b) vreinterpret_s8_u8(vclt_s8(a, b))
#define il2x_vclt_f32__f32_f32(a, b) vreinterpret_f32_u32(vclt_f32(a, b))
#define il2x_vcle_s16__s16_s16(a, b) vreinterpret_s16_u16(vcle_s16(a, b))
#define il2x_vcle_s32__s32_s32(a, b) vreinterpret_s32_u32(vcle_s32(a, b))
#define il2x_vcle_s8__s8_s8(a, b) vreinterpret_s8_u8(vcle_s8(a, b))
#define il2x_vcle_f32__f32_f32(a, b) vreinterpret_f32_u32(vcle_f32(a, b))
#define il2x_vtstq_u32__f32_f32(a, b) vreinterpretq_f32_u32(vtstq_u32(vreinterpretq_u32_f32(a), vreinterpretq_u32_f32(b)))
#define il2x_vtst_s16__s16_s16(a, b) vreinterpret_s16_u16(vtst_s16(a, b))
#define il2x_vtst_s32__s32_s32(a, b) vreinterpret_s32_u32(vtst_s32(a, b))
#define il2x_vtst_s8__s8_s8(a, b) vreinterpret_s8_u8(vtst_s8(a, b))
#define il2x_vtst_u32__f32_f32(a, b) vreinterpret_f32_u32(vtst_u32(vreinterpret_u32_f32(a), vreinterpret_u32_f32(b)))
#define il2x_vcvtas_s32_f32__f32(a) vset_lane_s32(vcvtas_s32_f32(vget_lane_f32(a, 0)), vdup_n_s32(0), 0)
#define il2x_vcvtns_s32_f32__f32(a) vset_lane_s32(vcvtns_s32_f32(vget_lane_f32(a, 0)), vdup_n_s32(0), 0)
#define il2x_vcvtms_s32_f32__f32(a) vset_lane_s32(vcvtms_s32_f32(vget_lane_f32(a, 0)), vdup_n_s32(0), 0)
#define il2x_vcvtps_s32_f32__f32(a) vset_lane_s32(vcvtps_s32_f32(vget_lane_f32(a, 0)), vdup_n_s32(0), 0)
#define il2x_vcvts_s32_f32__f32(a) vset_lane_s32(vcvts_s32_f32(vget_lane_f32(a, 0)), vdup_n_s32(0), 0)
#define il2x_vcvts_f32_s32__s32(a) vset_lane_f32(vcvts_f32_s32(vget_lane_s32(a, 0)), vdup_n_f32(0), 0)
#define il2x_vcvts_f32_u32__u32(a) vset_lane_f32(vcvts_f32_u32(vget_lane_u32(a, 0)), vdup_n_f32(0), 0)
#define il2x_vcvtas_u32_f32__f32(a) vset_lane_u32(vcvtas_u32_f32(vget_lane_f32(a, 0)), vdup_n_u32(0), 0)
#define il2x_vcvtns_u32_f32__f32(a) vset_lane_u32(vcvtns_u32_f32(vget_lane_f32(a, 0)), vdup_n_u32(0), 0)
#define il2x_vcvtms_u32_f32__f32(a) vset_lane_u32(vcvtms_u32_f32(vget_lane_f32(a, 0)), vdup_n_u32(0), 0)
#define il2x_vcvtps_u32_f32__f32(a) vset_lane_u32(vcvtps_u32_f32(vget_lane_f32(a, 0)), vdup_n_u32(0), 0)
#define il2x_vcvts_u32_f32__f32(a) vset_lane_u32(vcvts_u32_f32(vget_lane_f32(a, 0)), vdup_n_u32(0), 0)
#define il2x_vdiv_f32__f32_f32(a, b) vset_lane_f32(0.0f, vdiv_f32(a, b), 1)
#define il2x_vrndm_f32__f32(a) vset_lane_f32(0.0f, vrndm_f32(a), 1)
#define il2x_vfnma_f64__f64_f64_f64(a, b, c) il2x_vfnma_f64(a, b, c)
#define il2x_vfnmas_f32__f32_f32_f32(a, b, c) vset_lane_f32(il2x_vfnmas_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0), vget_lane_f32(c, 0)), vdup_n_f32(0), 0)
#define il2x_vfma_f32__f32_f32_f32(a, b, c) vset_lane_f32(0.0f, vfma_f32(a, b, c), 1)
#define il2x_vfnms_f64__f64_f64_f64(a, b, c) il2x_vfnms_f64(a, b, c)
#define il2x_vfnmss_f32__f32_f32_f32(a, b, c) vset_lane_f32(il2x_vfnmss_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0), vget_lane_f32(c, 0)), vdup_n_f32(0), 0)
#define il2x_vfms_f32__f32_f32_f32(a, b, c) vset_lane_f32(0.0f, vfms_f32(a, b, c), 1)
#define il2x_vset_lane_u8__u8_n(a, b, c) vset_lane_u8(c, a, b)
#define il2x_vset_lane_s16__s16_n(a, b, c) vset_lane_s16(c, a, b)
#define il2x_vset_lane_s32__s32_n(a, b, c) vset_lane_s32(c, a, b)
#define il2x_vset_lane_s8__s8_n(a, b, c) vset_lane_s8(c, a, b)
#define il2x_vset_lane_f32__f32_n(a, b, c) vset_lane_f32(c, a, b)
#define il2x_vset_lane_u16__u16_n(a, b, c) vset_lane_u16(c, a, b)
#define il2x_vset_lane_u32__u32_n(a, b, c) vset_lane_u32(c, a, b)
#define il2x_vcopyq_lane_f64__f64_f64(a, b, c) vcopyq_lane_f64(a, b, c, 0)
#define il2x_vcopyq_lane_s64__s64_s64(a, b, c) vcopyq_lane_s64(a, b, c, 0)
#define il2x_vcopyq_lane_u64__u64_u64(a, b, c) vcopyq_lane_u64(a, b, c, 0)
#define il2x_vld1q_lane_u8__u8(a, b, c) vld1q_lane_u8(c, a, b)
#define il2x_vld1q_lane_f64__f64(a, b, c) vld1q_lane_f64(c, a, b)
#define il2x_vld1q_lane_s16__s16(a, b, c) vld1q_lane_s16(c, a, b)
#define il2x_vld1q_lane_s32__s32(a, b, c) vld1q_lane_s32(c, a, b)
#define il2x_vld1q_lane_s64__s64(a, b, c) vld1q_lane_s64(c, a, b)
#define il2x_vld1q_lane_s8__s8(a, b, c) vld1q_lane_s8(c, a, b)
#define il2x_vld1q_lane_f32__f32(a, b, c) vld1q_lane_f32(c, a, b)
#define il2x_vld1q_lane_u16__u16(a, b, c) vld1q_lane_u16(c, a, b)
#define il2x_vld1q_lane_u32__u32(a, b, c) vld1q_lane_u32(c, a, b)
#define il2x_vld1q_lane_u64__u64(a, b, c) vld1q_lane_u64(c, a, b)
#define il2x_vld1_lane_u8__u8(a, b, c) vld1_lane_u8(c, a, b)
#define il2x_vld1_lane_s16__s16(a, b, c) vld1_lane_s16(c, a, b)
#define il2x_vld1_lane_s32__s32(a, b, c) vld1_lane_s32(c, a, b)
#define il2x_vld1_lane_s8__s8(a, b, c) vld1_lane_s8(c, a, b)
#define il2x_vld1_lane_f32__f32(a, b, c) vld1_lane_f32(c, a, b)
#define il2x_vld1_lane_u16__u16(a, b, c) vld1_lane_u16(c, a, b)
#define il2x_vld1_lane_u32__u32(a, b, c) vld1_lane_u32(c, a, b)
#define il2x_vmaxnm_f32__f32_f32(a, b) vset_lane_f32(0.0f, vmaxnm_f32(a, b), 1)
#define il2x_vminnm_f32__f32_f32(a, b) vset_lane_f32(0.0f, vminnm_f32(a, b), 1)
#define il2x_vmlaq_n_s16__s16_s16_s16(a, b, c) vmlaq_n_s16(a, b, vget_lane_s16(c, 0))
#define il2x_vmlaq_n_s32__s32_s32_s32(a, b, c) vmlaq_n_s32(a, b, vget_lane_s32(c, 0))
#define il2x_vmlaq_n_u16__u16_u16_u16(a, b, c) vmlaq_n_u16(a, b, vget_lane_u16(c, 0))
#define il2x_vmlaq_n_u32__u32_u32_u32(a, b, c) vmlaq_n_u32(a, b, vget_lane_u32(c, 0))
#define il2x_vmla_n_s16__s16_s16_s16(a, b, c) vmla_n_s16(a, b, vget_lane_s16(c, 0))
#define il2x_vmla_n_s32__s32_s32_s32(a, b, c) vmla_n_s32(a, b, vget_lane_s32(c, 0))
#define il2x_vmla_n_u16__u16_u16_u16(a, b, c) vmla_n_u16(a, b, vget_lane_u16(c, 0))
#define il2x_vmla_n_u32__u32_u32_u32(a, b, c) vmla_n_u32(a, b, vget_lane_u32(c, 0))
#define il2x_vmulq_n_s16__s16_s16(a, b) vmulq_n_s16(a, vget_lane_s16(b, 0))
#define il2x_vmulq_n_s32__s32_s32(a, b) vmulq_n_s32(a, vget_lane_s32(b, 0))
#define il2x_vmulq_n_f32__f32_f32(a, b) vmulq_n_f32(a, vget_lane_f32(b, 0))
#define il2x_vmulq_n_u16__u16_u16(a, b) vmulq_n_u16(a, vget_lane_u16(b, 0))
#define il2x_vmulq_n_u32__u32_u32(a, b) vmulq_n_u32(a, vget_lane_u32(b, 0))
#define il2x_vmul_n_s16__s16_s16(a, b) vmul_n_s16(a, vget_lane_s16(b, 0))
#define il2x_vmul_n_s32__s32_s32(a, b) vmul_n_s32(a, vget_lane_s32(b, 0))
#define il2x_vmul_n_f32__f32_f32(a, b) vmul_n_f32(a, vget_lane_f32(b, 0))
#define il2x_vmul_n_u16__u16_u16(a, b) vmul_n_u16(a, vget_lane_u16(b, 0))
#define il2x_vmul_n_u32__u32_u32(a, b) vmul_n_u32(a, vget_lane_u32(b, 0))
#define il2x_vqdmulhq_n_s16__s16_s16(a, b) vqdmulhq_n_s16(a, vget_lane_s16(b, 0))
#define il2x_vqdmulhq_n_s32__s32_s32(a, b) vqdmulhq_n_s32(a, vget_lane_s32(b, 0))
#define il2x_vqdmulh_n_s16__s16_s16(a, b) vqdmulh_n_s16(a, vget_lane_s16(b, 0))
#define il2x_vqdmulh_n_s32__s32_s32(a, b) vqdmulh_n_s32(a, vget_lane_s32(b, 0))
#define il2x_vqdmlal_n_s16__s32_s16_s16(a, b, c) vqdmlal_n_s16(a, b, vget_lane_s16(c, 0))
#define il2x_vqdmlal_n_s32__s64_s32_s32(a, b, c) vqdmlal_n_s32(a, b, vget_lane_s32(c, 0))
#define il2x_vqdmlsl_n_s16__s32_s16_s16(a, b, c) vqdmlsl_n_s16(a, b, vget_lane_s16(c, 0))
#define il2x_vqdmlsl_n_s32__s64_s32_s32(a, b, c) vqdmlsl_n_s32(a, b, vget_lane_s32(c, 0))
#define il2x_vqdmull_n_s16__s16_s16(a, b) vqdmull_n_s16(a, vget_lane_s16(b, 0))
#define il2x_vqdmull_n_s32__s32_s32(a, b) vqdmull_n_s32(a, vget_lane_s32(b, 0))
#define il2x_vqdmull_high_n_s16__s16_s16(a, b) vqdmull_high_n_s16(a, vget_lane_s16(b, 0))
#define il2x_vqdmull_high_n_s32__s32_s32(a, b) vqdmull_high_n_s32(a, vget_lane_s32(b, 0))
#define il2x_vqdmlal_high_n_s16__s32_s16_s16(a, b, c) vqdmlal_high_n_s16(a, b, vget_lane_s16(c, 0))
#define il2x_vqdmlal_high_n_s32__s64_s32_s32(a, b, c) vqdmlal_high_n_s32(a, b, vget_lane_s32(c, 0))
#define il2x_vqdmlsl_high_n_s16__s32_s16_s16(a, b, c) vqdmlsl_high_n_s16(a, b, vget_lane_s16(c, 0))
#define il2x_vqdmlsl_high_n_s32__s64_s32_s32(a, b, c) vqdmlsl_high_n_s32(a, b, vget_lane_s32(c, 0))
#define il2x_vqrdmulhq_n_s16__s16_s16(a, b) vqrdmulhq_n_s16(a, vget_lane_s16(b, 0))
#define il2x_vqrdmulhq_n_s32__s32_s32(a, b) vqrdmulhq_n_s32(a, vget_lane_s32(b, 0))
#define il2x_vqrdmulh_n_s16__s16_s16(a, b) vqrdmulh_n_s16(a, vget_lane_s16(b, 0))
#define il2x_vqrdmulh_n_s32__s32_s32(a, b) vqrdmulh_n_s32(a, vget_lane_s32(b, 0))
#define il2x_vmul_f32__f32_f32(a, b) vset_lane_f32(0.0f, vmul_f32(a, b), 1)
#define il2x_vmuls_laneq_f32__f32_f32(a, b, c) vset_lane_f32(vmuls_laneq_f32(vget_lane_f32(a, 0), b, c), vdup_n_f32(0), 0)
#define il2x_vmuls_lane_f32__f32_f32(a, b, c) vset_lane_f32(vmuls_lane_f32(vget_lane_f32(a, 0), b, c), vdup_n_f32(0), 0)
#define il2x_vmlsq_n_s16__s16_s16_s16(a, b, c) vmlsq_n_s16(a, b, vget_lane_s16(c, 0))
#define il2x_vmlsq_n_s32__s32_s32_s32(a, b, c) vmlsq_n_s32(a, b, vget_lane_s32(c, 0))
#define il2x_vmlsq_n_u16__u16_u16_u16(a, b, c) vmlsq_n_u16(a, b, vget_lane_u16(c, 0))
#define il2x_vmlsq_n_u32__u32_u32_u32(a, b, c) vmlsq_n_u32(a, b, vget_lane_u32(c, 0))
#define il2x_vmls_n_s16__s16_s16_s16(a, b, c) vmls_n_s16(a, b, vget_lane_s16(c, 0))
#define il2x_vmls_n_s32__s32_s32_s32(a, b, c) vmls_n_s32(a, b, vget_lane_s32(c, 0))
#define il2x_vmls_n_u16__u16_u16_u16(a, b, c) vmls_n_u16(a, b, vget_lane_u16(c, 0))
#define il2x_vmls_n_u32__u32_u32_u32(a, b, c) vmls_n_u32(a, b, vget_lane_u32(c, 0))
#define il2x_vneg_f32__f32(a) vset_lane_f32(0.0f, vneg_f32(a), 1)
#define il2x_vmvn_u8__f64(a) vreinterpret_f64_u8(vmvn_u8(vreinterpret_u8_f64(a)))
#define il2x_vmvn_u8__s64(a) vreinterpret_s64_u8(vmvn_u8(vreinterpret_u8_s64(a)))
#define il2x_vmvn_u8__f32(a) vreinterpret_f32_u8(vmvn_u8(vreinterpret_u8_f32(a)))
#define il2x_vmvn_u8__u64(a) vreinterpret_u64_u8(vmvn_u8(vreinterpret_u8_u64(a)))
#define il2x_vorr_u64__f64_f64(a, b) vreinterpret_f64_u64(vorr_u64(vreinterpret_u64_f64(a), vreinterpret_u64_f64(b)))
#define il2x_vorr_u32__f32_f32(a, b) vreinterpret_f32_u32(vorr_u32(vreinterpret_u32_f32(a), vreinterpret_u32_f32(b)))
#define il2x_vorn_u64__f64_f64(a, b) vreinterpret_f64_u64(vorn_u64(vreinterpret_u64_f64(a), vreinterpret_u64_f64(b)))
#define il2x_vorn_u32__f32_f32(a, b) vreinterpret_f32_u32(vorn_u32(vreinterpret_u32_f32(a), vreinterpret_u32_f32(b)))
#define il2x_vmulq_p8__u8_u8(a, b) vreinterpretq_u8_p8(vmulq_p8(vreinterpretq_p8_u8(a), vreinterpretq_p8_u8(b)))
#define il2x_vmulq_p8__s8_s8(a, b) vreinterpretq_s8_p8(vmulq_p8(vreinterpretq_p8_s8(a), vreinterpretq_p8_s8(b)))
#define il2x_vmul_p8__u8_u8(a, b) vreinterpret_u8_p8(vmul_p8(vreinterpret_p8_u8(a), vreinterpret_p8_u8(b)))
#define il2x_vmul_p8__s8_s8(a, b) vreinterpret_s8_p8(vmul_p8(vreinterpret_p8_s8(a), vreinterpret_p8_s8(b)))
#define il2x_vmull_p8__u8_u8(a, b) vreinterpretq_u16_p16(vmull_p8(vreinterpret_p8_u8(a), vreinterpret_p8_u8(b)))
#define il2x_vmull_p8__s8_s8(a, b) vreinterpretq_s16_p16(vmull_p8(vreinterpret_p8_s8(a), vreinterpret_p8_s8(b)))
#define il2x_vmull_high_p8__u8_u8(a, b) vreinterpretq_u16_p16(vmull_high_p8(vreinterpretq_p8_u8(a), vreinterpretq_p8_u8(b)))
#define il2x_vmull_high_p8__s8_s8(a, b) vreinterpretq_s16_p16(vmull_high_p8(vreinterpretq_p8_s8(a), vreinterpretq_p8_s8(b)))
#define il2x_vrev32_s16__s32(a) vreinterpret_s32_s16(vrev32_s16(vreinterpret_s16_s32(a)))
#define il2x_vrev64_s16__s64(a) vreinterpret_s64_s16(vrev64_s16(vreinterpret_s16_s64(a)))
#define il2x_vrev32_u16__u32(a) vreinterpret_u32_u16(vrev32_u16(vreinterpret_u16_u32(a)))
#define il2x_vrev64_u16__u64(a) vreinterpret_u64_u16(vrev64_u16(vreinterpret_u16_u64(a)))
#define il2x_vrev64_s32__s64(a) vreinterpret_s64_s32(vrev64_s32(vreinterpret_s32_s64(a)))
#define il2x_vrev64_u32__u64(a) vreinterpret_u64_u32(vrev64_u32(vreinterpret_u32_u64(a)))
#define il2x_vrev16_s8__s16(a) vreinterpret_s16_s8(vrev16_s8(vreinterpret_s8_s16(a)))
#define il2x_vrev32_s8__s32(a) vreinterpret_s32_s8(vrev32_s8(vreinterpret_s8_s32(a)))
#define il2x_vrev64_s8__s64(a) vreinterpret_s64_s8(vrev64_s8(vreinterpret_s8_s64(a)))
#define il2x_vrev16_u8__u16(a) vreinterpret_u16_u8(vrev16_u8(vreinterpret_u8_u16(a)))
#define il2x_vrev32_u8__u32(a) vreinterpret_u32_u8(vrev32_u8(vreinterpret_u8_u32(a)))
#define il2x_vrev64_u8__u64(a) vreinterpret_u64_u8(vrev64_u8(vreinterpret_u8_u64(a)))
#define il2x_vrnda_f32__f32(a) vset_lane_f32(0.0f, vrnda_f32(a), 1)
#define il2x_vrndns_f32__f32(a) vset_lane_f32(vrndns_f32(vget_lane_f32(a, 0)), vdup_n_f32(0), 0)
#define il2x_vrnd_f32__f32(a) vset_lane_f32(0.0f, vrnd_f32(a), 1)
#define il2x_vslid_n_s64__s64_s64(a, b, c) vdup_n_s64(vslid_n_s64(vget_lane_s64(a, 0), vget_lane_s64(b, 0), c))
#define il2x_vslid_n_u64__u64_u64(a, b, c) vdup_n_u64(vslid_n_u64(vget_lane_u64(a, 0), vget_lane_u64(b, 0), c))
#define il2x_vshl_u16__s16_s16(a, b) vreinterpret_s16_u16(vshl_u16(vreinterpret_u16_s16(a), b))
#define il2x_vshl_u32__s32_s32(a, b) vreinterpret_s32_u32(vshl_u32(vreinterpret_u32_s32(a), b))
#define il2x_vshl_u8__s8_s8(a, b) vreinterpret_s8_u8(vshl_u8(vreinterpret_u8_s8(a), b))
#define il2x_vrshlq_u16__s16_s16(a, b) vreinterpretq_s16_u16(vrshlq_u16(vreinterpretq_u16_s16(a), b))
#define il2x_vrshlq_u32__s32_s32(a, b) vreinterpretq_s32_u32(vrshlq_u32(vreinterpretq_u32_s32(a), b))
#define il2x_vrshlq_u64__s64_s64(a, b) vreinterpretq_s64_u64(vrshlq_u64(vreinterpretq_u64_s64(a), b))
#define il2x_vrshlq_u8__s8_s8(a, b) vreinterpretq_s8_u8(vrshlq_u8(vreinterpretq_u8_s8(a), b))
#define il2x_vrshl_u16__s16_s16(a, b) vreinterpret_s16_u16(vrshl_u16(vreinterpret_u16_s16(a), b))
#define il2x_vrshl_u32__s32_s32(a, b) vreinterpret_s32_u32(vrshl_u32(vreinterpret_u32_s32(a), b))
#define il2x_vrshl_u8__s8_s8(a, b) vreinterpret_s8_u8(vrshl_u8(vreinterpret_u8_s8(a), b))
#define il2x_vqrshlq_u16__s16_s16(a, b) vreinterpretq_s16_u16(vqrshlq_u16(vreinterpretq_u16_s16(a), b))
#define il2x_vqrshlq_u32__s32_s32(a, b) vreinterpretq_s32_u32(vqrshlq_u32(vreinterpretq_u32_s32(a), b))
#define il2x_vqrshlq_u64__s64_s64(a, b) vreinterpretq_s64_u64(vqrshlq_u64(vreinterpretq_u64_s64(a), b))
#define il2x_vqrshlq_u8__s8_s8(a, b) vreinterpretq_s8_u8(vqrshlq_u8(vreinterpretq_u8_s8(a), b))
#define il2x_vqrshl_u16__s16_s16(a, b) vreinterpret_s16_u16(vqrshl_u16(vreinterpret_u16_s16(a), b))
#define il2x_vqrshl_u32__s32_s32(a, b) vreinterpret_s32_u32(vqrshl_u32(vreinterpret_u32_s32(a), b))
#define il2x_vqrshl_u8__s8_s8(a, b) vreinterpret_s8_u8(vqrshl_u8(vreinterpret_u8_s8(a), b))
#define il2x_vqrshl_u64__s64_s64(a, b) vreinterpret_s64_u64(vqrshl_u64(vreinterpret_u64_s64(a), b))
#define il2x_vrshl_u64__s64_s64(a, b) vreinterpret_s64_u64(vrshl_u64(vreinterpret_u64_s64(a), b))
#define il2x_vqshlq_u16__s16_s16(a, b) vreinterpretq_s16_u16(vqshlq_u16(vreinterpretq_u16_s16(a), b))
#define il2x_vqshlq_u32__s32_s32(a, b) vreinterpretq_s32_u32(vqshlq_u32(vreinterpretq_u32_s32(a), b))
#define il2x_vqshlq_u64__s64_s64(a, b) vreinterpretq_s64_u64(vqshlq_u64(vreinterpretq_u64_s64(a), b))
#define il2x_vqshlq_u8__s8_s8(a, b) vreinterpretq_s8_u8(vqshlq_u8(vreinterpretq_u8_s8(a), b))
#define il2x_vqshl_u16__s16_s16(a, b) vreinterpret_s16_u16(vqshl_u16(vreinterpret_u16_s16(a), b))
#define il2x_vqshl_u32__s32_s32(a, b) vreinterpret_s32_u32(vqshl_u32(vreinterpret_u32_s32(a), b))
#define il2x_vqshl_u8__s8_s8(a, b) vreinterpret_s8_u8(vqshl_u8(vreinterpret_u8_s8(a), b))
#define il2x_vqshl_u64__s64_s64(a, b) vreinterpret_s64_u64(vqshl_u64(vreinterpret_u64_s64(a), b))
#define il2x_vshl_u64__s64_s64(a, b) vreinterpret_s64_u64(vshl_u64(vreinterpret_u64_s64(a), b))
#define il2x_vsrid_n_s64__s64_s64(a, b, c) vdup_n_s64(vsrid_n_s64(vget_lane_s64(a, 0), vget_lane_s64(b, 0), c))
#define il2x_vsrid_n_u64__u64_u64(a, b, c) vdup_n_u64(vsrid_n_u64(vget_lane_u64(a, 0), vget_lane_u64(b, 0), c))
#define il2x_vshr_n_u16__s16(a, b) vreinterpret_s16_u16(vshr_n_u16(vreinterpret_u16_s16(a), b))
#define il2x_vshr_n_u32__s32(a, b) vreinterpret_s32_u32(vshr_n_u32(vreinterpret_u32_s32(a), b))
#define il2x_vshr_n_u8__s8(a, b) vreinterpret_s8_u8(vshr_n_u8(vreinterpret_u8_s8(a), b))
#define il2x_vsraq_n_u16__s16_s16(a, b, c) vreinterpretq_s16_u16(vsraq_n_u16(vreinterpretq_u16_s16(a), vreinterpretq_u16_s16(b), c))
#define il2x_vsraq_n_u32__s32_s32(a, b, c) vreinterpretq_s32_u32(vsraq_n_u32(vreinterpretq_u32_s32(a), vreinterpretq_u32_s32(b), c))
#define il2x_vsraq_n_u64__s64_s64(a, b, c) vreinterpretq_s64_u64(vsraq_n_u64(vreinterpretq_u64_s64(a), vreinterpretq_u64_s64(b), c))
#define il2x_vsraq_n_u8__s8_s8(a, b, c) vreinterpretq_s8_u8(vsraq_n_u8(vreinterpretq_u8_s8(a), vreinterpretq_u8_s8(b), c))
#define il2x_vsra_n_u16__s16_s16(a, b, c) vreinterpret_s16_u16(vsra_n_u16(vreinterpret_u16_s16(a), vreinterpret_u16_s16(b), c))
#define il2x_vsra_n_u32__s32_s32(a, b, c) vreinterpret_s32_u32(vsra_n_u32(vreinterpret_u32_s32(a), vreinterpret_u32_s32(b), c))
#define il2x_vsra_n_u8__s8_s8(a, b, c) vreinterpret_s8_u8(vsra_n_u8(vreinterpret_u8_s8(a), vreinterpret_u8_s8(b), c))
#define il2x_vsra_n_u64__s64_s64(a, b, c) vreinterpret_s64_u64(vsra_n_u64(vreinterpret_u64_s64(a), vreinterpret_u64_s64(b), c))
#define il2x_vqshrn_n_u16__s16(a, b) vreinterpret_s8_u8(vqshrn_n_u16(vreinterpretq_u16_s16(a), b))
#define il2x_vqshrn_n_u32__s32(a, b) vreinterpret_s16_u16(vqshrn_n_u32(vreinterpretq_u32_s32(a), b))
#define il2x_vqshrn_n_u64__s64(a, b) vreinterpret_s32_u32(vqshrn_n_u64(vreinterpretq_u64_s64(a), b))
#define il2x_vqshrn_high_n_u32__s16_s32(a, b, c) vreinterpretq_s16_u16(vqshrn_high_n_u32(vreinterpret_u16_s16(a), vreinterpretq_u32_s32(b), c))
#define il2x_vqshrn_high_n_u64__s32_s64(a, b, c) vreinterpretq_s32_u32(vqshrn_high_n_u64(vreinterpret_u32_s32(a), vreinterpretq_u64_s64(b), c))
#define il2x_vqshrn_high_n_u16__s8_s16(a, b, c) vreinterpretq_s8_u8(vqshrn_high_n_u16(vreinterpret_u8_s8(a), vreinterpretq_u16_s16(b), c))
#define il2x_vrshrq_n_u16__s16(a, b) vreinterpretq_s16_u16(vrshrq_n_u16(vreinterpretq_u16_s16(a), b))
#define il2x_vrshrq_n_u32__s32(a, b) vreinterpretq_s32_u32(vrshrq_n_u32(vreinterpretq_u32_s32(a), b))
#define il2x_vrshrq_n_u64__s64(a, b) vreinterpretq_s64_u64(vrshrq_n_u64(vreinterpretq_u64_s64(a), b))
#define il2x_vrshrq_n_u8__s8(a, b) vreinterpretq_s8_u8(vrshrq_n_u8(vreinterpretq_u8_s8(a), b))
#define il2x_vrshr_n_u16__s16(a, b) vreinterpret_s16_u16(vrshr_n_u16(vreinterpret_u16_s16(a), b))
#define il2x_vrshr_n_u32__s32(a, b) vreinterpret_s32_u32(vrshr_n_u32(vreinterpret_u32_s32(a), b))
#define il2x_vrshr_n_u8__s8(a, b) vreinterpret_s8_u8(vrshr_n_u8(vreinterpret_u8_s8(a), b))
#define il2x_vrsraq_n_u16__s16_s16(a, b, c) vreinterpretq_s16_u16(vrsraq_n_u16(vreinterpretq_u16_s16(a), vreinterpretq_u16_s16(b), c))
#define il2x_vrsraq_n_u32__s32_s32(a, b, c) vreinterpretq_s32_u32(vrsraq_n_u32(vreinterpretq_u32_s32(a), vreinterpretq_u32_s32(b), c))
#define il2x_vrsraq_n_u64__s64_s64(a, b, c) vreinterpretq_s64_u64(vrsraq_n_u64(vreinterpretq_u64_s64(a), vreinterpretq_u64_s64(b), c))
#define il2x_vrsraq_n_u8__s8_s8(a, b, c) vreinterpretq_s8_u8(vrsraq_n_u8(vreinterpretq_u8_s8(a), vreinterpretq_u8_s8(b), c))
#define il2x_vrsra_n_u16__s16_s16(a, b, c) vreinterpret_s16_u16(vrsra_n_u16(vreinterpret_u16_s16(a), vreinterpret_u16_s16(b), c))
#define il2x_vrsra_n_u32__s32_s32(a, b, c) vreinterpret_s32_u32(vrsra_n_u32(vreinterpret_u32_s32(a), vreinterpret_u32_s32(b), c))
#define il2x_vrsra_n_u8__s8_s8(a, b, c) vreinterpret_s8_u8(vrsra_n_u8(vreinterpret_u8_s8(a), vreinterpret_u8_s8(b), c))
#define il2x_vrsra_n_u64__s64_s64(a, b, c) vreinterpret_s64_u64(vrsra_n_u64(vreinterpret_u64_s64(a), vreinterpret_u64_s64(b), c))
#define il2x_vqrshrn_n_u16__s16(a, b) vreinterpret_s8_u8(vqrshrn_n_u16(vreinterpretq_u16_s16(a), b))
#define il2x_vqrshrn_n_u32__s32(a, b) vreinterpret_s16_u16(vqrshrn_n_u32(vreinterpretq_u32_s32(a), b))
#define il2x_vqrshrn_n_u64__s64(a, b) vreinterpret_s32_u32(vqrshrn_n_u64(vreinterpretq_u64_s64(a), b))
#define il2x_vqrshrn_high_n_u32__s16_s32(a, b, c) vreinterpretq_s16_u16(vqrshrn_high_n_u32(vreinterpret_u16_s16(a), vreinterpretq_u32_s32(b), c))
#define il2x_vqrshrn_high_n_u64__s32_s64(a, b, c) vreinterpretq_s32_u32(vqrshrn_high_n_u64(vreinterpret_u32_s32(a), vreinterpretq_u64_s64(b), c))
#define il2x_vqrshrn_high_n_u16__s8_s16(a, b, c) vreinterpretq_s8_u8(vqrshrn_high_n_u16(vreinterpret_u8_s8(a), vreinterpretq_u16_s16(b), c))
#define il2x_vrshr_n_u64__s64(a, b) vreinterpret_s64_u64(vrshr_n_u64(vreinterpret_u64_s64(a), b))
#define il2x_vshr_n_u64__s64(a, b) vreinterpret_s64_u64(vshr_n_u64(vreinterpret_u64_s64(a), b))
#define il2x_vsqrt_f32__f32(a) vset_lane_f32(0.0f, vsqrt_f32(a), 1)
#define il2x_vsub_f32__f32_f32(a, b) vset_lane_f32(0.0f, vsub_f32(a, b), 1)
#define il2x_vqtbl1_s8__s8_s8(a, b) vqtbl1_s8(a, vreinterpret_u8_s8(b))
#define il2x_vqtbx1_s8__s8_s8_s8(a, b, c) vqtbx1_s8(a, b, vreinterpret_u8_s8(c))
#define il2x_veor_u64__f64_f64(a, b) vreinterpret_f64_u64(veor_u64(vreinterpret_u64_f64(a), vreinterpret_u64_f64(b)))
#define il2x_veor_u32__f32_f32(a, b) vreinterpret_f32_u32(veor_u32(vreinterpret_u32_f32(a), vreinterpret_u32_f32(b)))
#define il2x_vmovl_u16__s16(a) vreinterpretq_s32_u32(vmovl_u16(vreinterpret_u16_s16(a)))
#define il2x_vmovl_u32__s32(a) vreinterpretq_s64_u64(vmovl_u32(vreinterpret_u32_s32(a)))
#define il2x_vmovl_u8__s8(a) vreinterpretq_s16_u16(vmovl_u8(vreinterpret_u8_s8(a)))
#define il2x_vmovl_high_u16__s16(a) vreinterpretq_s32_u32(vmovl_high_u16(vreinterpretq_u16_s16(a)))
#define il2x_vmovl_high_u32__s32(a) vreinterpretq_s64_u64(vmovl_high_u32(vreinterpretq_u32_s32(a)))
#define il2x_vmovl_high_u8__s8(a) vreinterpretq_s16_u16(vmovl_high_u8(vreinterpretq_u8_s8(a)))
#define il2x_vcagtq_f64__f64_f64(a, b) vreinterpretq_f64_u64(vcagtq_f64(a, b))
#define il2x_vcageq_f64__f64_f64(a, b) vreinterpretq_f64_u64(vcageq_f64(a, b))
#define il2x_vcage_f64__f64_f64(a, b) vreinterpret_f64_u64(vcage_f64(a, b))
#define il2x_vcages_f32__f32_f32(a, b) vreinterpret_f32_u32(vset_lane_u32(vcages_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_u32(0), 0))
#define il2x_vcagt_f64__f64_f64(a, b) vreinterpret_f64_u64(vcagt_f64(a, b))
#define il2x_vcagts_f32__f32_f32(a, b) vreinterpret_f32_u32(vset_lane_u32(vcagts_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_u32(0), 0))
#define il2x_vcaltq_f64__f64_f64(a, b) vreinterpretq_f64_u64(vcaltq_f64(a, b))
#define il2x_vcaleq_f64__f64_f64(a, b) vreinterpretq_f64_u64(vcaleq_f64(a, b))
#define il2x_vcale_f64__f64_f64(a, b) vreinterpret_f64_u64(vcale_f64(a, b))
#define il2x_vcales_f32__f32_f32(a, b) vreinterpret_f32_u32(vset_lane_u32(vcales_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_u32(0), 0))
#define il2x_vcalt_f64__f64_f64(a, b) vreinterpret_f64_u64(vcalt_f64(a, b))
#define il2x_vcalts_f32__f32_f32(a, b) vreinterpret_f32_u32(vset_lane_u32(vcalts_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_u32(0), 0))
#define il2x_vabds_f32__f32_f32(a, b) vset_lane_f32(vabds_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_f32(0), 0)
#define il2x_vqabsh_s16__s16(a) vset_lane_s16(vqabsh_s16(vget_lane_s16(a, 0)), vdup_n_s16(0), 0)
#define il2x_vqabss_s32__s32(a) vset_lane_s32(vqabss_s32(vget_lane_s32(a, 0)), vdup_n_s32(0), 0)
#define il2x_vqabsd_s64__s64(a) vdup_n_s64(vqabsd_s64(vget_lane_s64(a, 0)))
#define il2x_vqabsb_s8__s8(a) vset_lane_s8(vqabsb_s8(vget_lane_s8(a, 0)), vdup_n_s8(0), 0)
#define il2x_vabs_s64__s64(a) vreinterpret_u64_s64(vabs_s64(a))
#define il2x_vaddvq_u8__u8(a) vset_lane_u8(vaddvq_u8(a), vdup_n_u8(0), 0)
#define il2x_vaddvq_s16__s16(a) vset_lane_s16(vaddvq_s16(a), vdup_n_s16(0), 0)
#define il2x_vaddvq_s32__s32(a) vset_lane_s32(vaddvq_s32(a), vdup_n_s32(0), 0)
#define il2x_vaddvq_s8__s8(a) vset_lane_s8(vaddvq_s8(a), vdup_n_s8(0), 0)
#define il2x_vaddvq_u16__u16(a) vset_lane_u16(vaddvq_u16(a), vdup_n_u16(0), 0)
#define il2x_vaddvq_u32__u32(a) vset_lane_u32(vaddvq_u32(a), vdup_n_u32(0), 0)
#define il2x_vaddv_u8__u8(a) vset_lane_u8(vaddv_u8(a), vdup_n_u8(0), 0)
#define il2x_vaddv_s16__s16(a) vset_lane_s16(vaddv_s16(a), vdup_n_s16(0), 0)
#define il2x_vaddv_s8__s8(a) vset_lane_s8(vaddv_s8(a), vdup_n_s8(0), 0)
#define il2x_vaddv_u16__u16(a) vset_lane_u16(vaddv_u16(a), vdup_n_u16(0), 0)
#define il2x_vaddlvq_u8__u8(a) vset_lane_u16(vaddlvq_u8(a), vdup_n_u16(0), 0)
#define il2x_vaddlvq_s16__s16(a) vset_lane_s32(vaddlvq_s16(a), vdup_n_s32(0), 0)
#define il2x_vaddlvq_s32__s32(a) vdup_n_s64(vaddlvq_s32(a))
#define il2x_vaddlvq_s8__s8(a) vset_lane_s16(vaddlvq_s8(a), vdup_n_s16(0), 0)
#define il2x_vaddlvq_u16__u16(a) vset_lane_u32(vaddlvq_u16(a), vdup_n_u32(0), 0)
#define il2x_vaddlvq_u32__u32(a) vdup_n_u64(vaddlvq_u32(a))
#define il2x_vaddlv_u8__u8(a) vset_lane_u16(vaddlv_u8(a), vdup_n_u16(0), 0)
#define il2x_vaddlv_s16__s16(a) vset_lane_s32(vaddlv_s16(a), vdup_n_s32(0), 0)
#define il2x_vaddlv_s8__s8(a) vset_lane_s16(vaddlv_s8(a), vdup_n_s16(0), 0)
#define il2x_vaddlv_u16__u16(a) vset_lane_u32(vaddlv_u16(a), vdup_n_u32(0), 0)
#define il2x_vpaddd_f64__f64(a) vdup_n_f64(vpaddd_f64(a))
#define il2x_vpaddd_s64__s64(a) vdup_n_s64(vpaddd_s64(a))
#define il2x_vpaddd_u64__u64(a) vdup_n_u64(vpaddd_u64(a))
#define il2x_vpadds_f32__f32(a) vset_lane_f32(vpadds_f32(a), vdup_n_f32(0), 0)
#define il2x_vqaddb_u8__u8_u8(a, b) vset_lane_u8(vqaddb_u8(vget_lane_u8(a, 0), vget_lane_u8(b, 0)), vdup_n_u8(0), 0)
#define il2x_vsqaddb_u8__u8_s8(a, b) vset_lane_u8(vsqaddb_u8(vget_lane_u8(a, 0), vget_lane_s8(b, 0)), vdup_n_u8(0), 0)
#define il2x_vqaddh_s16__s16_s16(a, b) vset_lane_s16(vqaddh_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0)), vdup_n_s16(0), 0)
#define il2x_vuqaddh_s16__s16_u16(a, b) vset_lane_s16(vuqaddh_s16(vget_lane_s16(a, 0), vget_lane_u16(b, 0)), vdup_n_s16(0), 0)
#define il2x_vqadds_s32__s32_s32(a, b) vset_lane_s32(vqadds_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0)), vdup_n_s32(0), 0)
#define il2x_vuqadds_s32__s32_u32(a, b) vset_lane_s32(vuqadds_s32(vget_lane_s32(a, 0), vget_lane_u32(b, 0)), vdup_n_s32(0), 0)
#define il2x_vuqaddb_s8__s8_u8(a, b) vset_lane_s8(vuqaddb_s8(vget_lane_s8(a, 0), vget_lane_u8(b, 0)), vdup_n_s8(0), 0)
#define il2x_vqaddb_s8__s8_s8(a, b) vset_lane_s8(vqaddb_s8(vget_lane_s8(a, 0), vget_lane_s8(b, 0)), vdup_n_s8(0), 0)
#define il2x_vsqaddh_u16__u16_s16(a, b) vset_lane_u16(vsqaddh_u16(vget_lane_u16(a, 0), vget_lane_s16(b, 0)), vdup_n_u16(0), 0)
#define il2x_vqaddh_u16__u16_u16(a, b) vset_lane_u16(vqaddh_u16(vget_lane_u16(a, 0), vget_lane_u16(b, 0)), vdup_n_u16(0), 0)
#define il2x_vsqadds_u32__u32_s32(a, b) vset_lane_u32(vsqadds_u32(vget_lane_u32(a, 0), vget_lane_s32(b, 0)), vdup_n_u32(0), 0)
#define il2x_vqadds_u32__u32_u32(a, b) vset_lane_u32(vqadds_u32(vget_lane_u32(a, 0), vget_lane_u32(b, 0)), vdup_n_u32(0), 0)
#define il2x_vceq_f64__f64_f64(a, b) vreinterpret_f64_u64(vceq_f64(a, b))
#define il2x_vceq_s64__s64_s64(a, b) vreinterpret_s64_u64(vceq_s64(a, b))
#define il2x_vceqs_f32__f32_f32(a, b) vreinterpret_f32_u32(vset_lane_u32(vceqs_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_u32(0), 0))
#define il2x_vcge_f64__f64_f64(a, b) vreinterpret_f64_u64(vcge_f64(a, b))
#define il2x_vcge_s64__s64_s64(a, b) vreinterpret_s64_u64(vcge_s64(a, b))
#define il2x_vcges_f32__f32_f32(a, b) vreinterpret_f32_u32(vset_lane_u32(vcges_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_u32(0), 0))
#define il2x_vcgt_f64__f64_f64(a, b) vreinterpret_f64_u64(vcgt_f64(a, b))
#define il2x_vcgt_s64__s64_s64(a, b) vreinterpret_s64_u64(vcgt_s64(a, b))
#define il2x_vcgts_f32__f32_f32(a, b) vreinterpret_f32_u32(vset_lane_u32(vcgts_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_u32(0), 0))
#define il2x_vcle_f64__f64_f64(a, b) vreinterpret_f64_u64(vcle_f64(a, b))
#define il2x_vcle_s64__s64_s64(a, b) vreinterpret_s64_u64(vcle_s64(a, b))
#define il2x_vcles_f32__f32_f32(a, b) vreinterpret_f32_u32(vset_lane_u32(vcles_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_u32(0), 0))
#define il2x_vclt_f64__f64_f64(a, b) vreinterpret_f64_u64(vclt_f64(a, b))
#define il2x_vclt_s64__s64_s64(a, b) vreinterpret_s64_u64(vclt_s64(a, b))
#define il2x_vclts_f32__f32_f32(a, b) vreinterpret_f32_u32(vset_lane_u32(vclts_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_u32(0), 0))
#define il2x_vtstq_u64__f64_f64(a, b) vreinterpretq_f64_u64(vtstq_u64(vreinterpretq_u64_f64(a), vreinterpretq_u64_f64(b)))
#define il2x_vtstq_s64__s64_s64(a, b) vreinterpretq_s64_u64(vtstq_s64(a, b))
#define il2x_vtst_u64__f64_f64(a, b) vreinterpret_f64_u64(vtst_u64(vreinterpret_u64_f64(a), vreinterpret_u64_f64(b)))
#define il2x_vtst_s64__s64_s64(a, b) vreinterpret_s64_u64(vtst_s64(a, b))
#define il2x_vqmovnh_s16__s16(a) vset_lane_s8(vqmovnh_s16(vget_lane_s16(a, 0)), vdup_n_s8(0), 0)
#define il2x_vqmovns_s32__s32(a) vset_lane_s16(vqmovns_s32(vget_lane_s32(a, 0)), vdup_n_s16(0), 0)
#define il2x_vqmovnd_s64__s64(a) vset_lane_s32(vqmovnd_s64(vget_lane_s64(a, 0)), vdup_n_s32(0), 0)
#define il2x_vqmovnh_u16__u16(a) vset_lane_u8(vqmovnh_u16(vget_lane_u16(a, 0)), vdup_n_u8(0), 0)
#define il2x_vqmovns_u32__u32(a) vset_lane_u16(vqmovns_u32(vget_lane_u32(a, 0)), vdup_n_u16(0), 0)
#define il2x_vqmovnd_u64__u64(a) vset_lane_u32(vqmovnd_u64(vget_lane_u64(a, 0)), vdup_n_u32(0), 0)
#define il2x_vqmovunh_s16__s16(a) vset_lane_u8(vqmovunh_s16(vget_lane_s16(a, 0)), vdup_n_u8(0), 0)
#define il2x_vqmovuns_s32__s32(a) vset_lane_u16(vqmovuns_s32(vget_lane_s32(a, 0)), vdup_n_u16(0), 0)
#define il2x_vqmovund_s64__s64(a) vset_lane_u32(vqmovund_s64(vget_lane_s64(a, 0)), vdup_n_u32(0), 0)
#define il2x_vfmaq_n_f64__f64_f64_f64(a, b, c) vfmaq_n_f64(a, b, vget_lane_f64(c, 0))
#define il2x_vfmaq_n_f32__f32_f32_f32(a, b, c) vfmaq_n_f32(a, b, vget_lane_f32(c, 0))
#define il2x_vfma_n_f32__f32_f32_f32(a, b, c) vfma_n_f32(a, b, vget_lane_f32(c, 0))
#define il2x_vfmad_laneq_f64__f64_f64_f64(a, b, c, d) vdup_n_f64(vfmad_laneq_f64(vget_lane_f64(a, 0), vget_lane_f64(b, 0), c, d))
#define il2x_vfmas_laneq_f32__f32_f32_f32(a, b, c, d) vset_lane_f32(vfmas_laneq_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0), c, d), vdup_n_f32(0), 0)
#define il2x_vfmas_lane_f32__f32_f32_f32(a, b, c, d) vset_lane_f32(vfmas_lane_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0), c, d), vdup_n_f32(0), 0)
#define il2x_vfmsq_n_f64__f64_f64_f64(a, b, c) vfmsq_n_f64(a, b, vget_lane_f64(c, 0))
#define il2x_vfmsq_n_f32__f32_f32_f32(a, b, c) vfmsq_n_f32(a, b, vget_lane_f32(c, 0))
#define il2x_vfms_n_f32__f32_f32_f32(a, b, c) vfms_n_f32(a, b, vget_lane_f32(c, 0))
#define il2x_vfmsd_laneq_f64__f64_f64_f64(a, b, c, d) vdup_n_f64(vfmsd_laneq_f64(vget_lane_f64(a, 0), vget_lane_f64(b, 0), c, d))
#define il2x_vfmss_laneq_f32__f32_f32_f32(a, b, c, d) vset_lane_f32(vfmss_laneq_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0), c, d), vdup_n_f32(0), 0)
#define il2x_vfmss_lane_f32__f32_f32_f32(a, b, c, d) vset_lane_f32(vfmss_lane_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0), c, d), vdup_n_f32(0), 0)
#define il2x_vmaxvq_u8__u8(a) vset_lane_u8(vmaxvq_u8(a), vdup_n_u8(0), 0)
#define il2x_vmaxvq_s16__s16(a) vset_lane_s16(vmaxvq_s16(a), vdup_n_s16(0), 0)
#define il2x_vmaxvq_s32__s32(a) vset_lane_s32(vmaxvq_s32(a), vdup_n_s32(0), 0)
#define il2x_vmaxvq_s8__s8(a) vset_lane_s8(vmaxvq_s8(a), vdup_n_s8(0), 0)
#define il2x_vmaxvq_f32__f32(a) vset_lane_f32(vmaxvq_f32(a), vdup_n_f32(0), 0)
#define il2x_vmaxvq_u16__u16(a) vset_lane_u16(vmaxvq_u16(a), vdup_n_u16(0), 0)
#define il2x_vmaxvq_u32__u32(a) vset_lane_u32(vmaxvq_u32(a), vdup_n_u32(0), 0)
#define il2x_vmaxv_u8__u8(a) vset_lane_u8(vmaxv_u8(a), vdup_n_u8(0), 0)
#define il2x_vmaxv_s16__s16(a) vset_lane_s16(vmaxv_s16(a), vdup_n_s16(0), 0)
#define il2x_vmaxv_s8__s8(a) vset_lane_s8(vmaxv_s8(a), vdup_n_s8(0), 0)
#define il2x_vmaxv_u16__u16(a) vset_lane_u16(vmaxv_u16(a), vdup_n_u16(0), 0)
#define il2x_vmaxnmvq_f32__f32(a) vset_lane_f32(vmaxnmvq_f32(a), vdup_n_f32(0), 0)
#define il2x_vpmaxnmqd_f64__f64(a) vdup_n_f64(vpmaxnmqd_f64(a))
#define il2x_vpmaxnms_f32__f32(a) vset_lane_f32(vpmaxnms_f32(a), vdup_n_f32(0), 0)
#define il2x_vpmaxqd_f64__f64(a) vdup_n_f64(vpmaxqd_f64(a))
#define il2x_vpmaxs_f32__f32(a) vset_lane_f32(vpmaxs_f32(a), vdup_n_f32(0), 0)
#define il2x_vmax_f32__f32_f32(a, b) vset_lane_f32(0.0f, vmax_f32(a, b), 1)
#define il2x_vminvq_u8__u8(a) vset_lane_u8(vminvq_u8(a), vdup_n_u8(0), 0)
#define il2x_vminvq_s16__s16(a) vset_lane_s16(vminvq_s16(a), vdup_n_s16(0), 0)
#define il2x_vminvq_s32__s32(a) vset_lane_s32(vminvq_s32(a), vdup_n_s32(0), 0)
#define il2x_vminvq_s8__s8(a) vset_lane_s8(vminvq_s8(a), vdup_n_s8(0), 0)
#define il2x_vminvq_f32__f32(a) vset_lane_f32(vminvq_f32(a), vdup_n_f32(0), 0)
#define il2x_vminvq_u16__u16(a) vset_lane_u16(vminvq_u16(a), vdup_n_u16(0), 0)
#define il2x_vminvq_u32__u32(a) vset_lane_u32(vminvq_u32(a), vdup_n_u32(0), 0)
#define il2x_vminv_u8__u8(a) vset_lane_u8(vminv_u8(a), vdup_n_u8(0), 0)
#define il2x_vminv_s16__s16(a) vset_lane_s16(vminv_s16(a), vdup_n_s16(0), 0)
#define il2x_vminv_s8__s8(a) vset_lane_s8(vminv_s8(a), vdup_n_s8(0), 0)
#define il2x_vminv_u16__u16(a) vset_lane_u16(vminv_u16(a), vdup_n_u16(0), 0)
#define il2x_vminnmvq_f32__f32(a) vset_lane_f32(vminnmvq_f32(a), vdup_n_f32(0), 0)
#define il2x_vpminnmqd_f64__f64(a) vdup_n_f64(vpminnmqd_f64(a))
#define il2x_vpminnms_f32__f32(a) vset_lane_f32(vpminnms_f32(a), vdup_n_f32(0), 0)
#define il2x_vpminqd_f64__f64(a) vdup_n_f64(vpminqd_f64(a))
#define il2x_vpmins_f32__f32(a) vset_lane_f32(vpmins_f32(a), vdup_n_f32(0), 0)
#define il2x_vmin_f32__f32_f32(a, b) vset_lane_f32(0.0f, vmin_f32(a, b), 1)
#define il2x_vmulq_n_f64__f64_f64(a, b) vmulq_n_f64(a, vget_lane_f64(b, 0))
#define il2x_vqdmulhh_s16__s16_s16(a, b) vset_lane_s16(vqdmulhh_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0)), vdup_n_s16(0), 0)
#define il2x_vqdmulhs_s32__s32_s32(a, b) vset_lane_s32(vqdmulhs_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0)), vdup_n_s32(0), 0)
#define il2x_vqdmulhh_laneq_s16__s16_s16(a, b, c) vset_lane_s16(vqdmulhh_laneq_s16(vget_lane_s16(a, 0), b, c), vdup_n_s16(0), 0)
#define il2x_vqdmulhh_lane_s16__s16_s16(a, b, c) vset_lane_s16(vqdmulhh_lane_s16(vget_lane_s16(a, 0), b, c), vdup_n_s16(0), 0)
#define il2x_vqdmulhs_laneq_s32__s32_s32(a, b, c) vset_lane_s32(vqdmulhs_laneq_s32(vget_lane_s32(a, 0), b, c), vdup_n_s32(0), 0)
#define il2x_vqdmulhs_lane_s32__s32_s32(a, b, c) vset_lane_s32(vqdmulhs_lane_s32(vget_lane_s32(a, 0), b, c), vdup_n_s32(0), 0)
#define il2x_vqdmlalh_s16__s32_s16_s16(a, b, c) vset_lane_s32(vqdmlalh_s16(vget_lane_s32(a, 0), vget_lane_s16(b, 0), vget_lane_s16(c, 0)), vdup_n_s32(0), 0)
#define il2x_vqdmlals_s32__s64_s32_s32(a, b, c) vdup_n_s64(vqdmlals_s32(vget_lane_s64(a, 0), vget_lane_s32(b, 0), vget_lane_s32(c, 0)))
#define il2x_vqdmlslh_s16__s32_s16_s16(a, b, c) vset_lane_s32(vqdmlslh_s16(vget_lane_s32(a, 0), vget_lane_s16(b, 0), vget_lane_s16(c, 0)), vdup_n_s32(0), 0)
#define il2x_vqdmlsls_s32__s64_s32_s32(a, b, c) vdup_n_s64(vqdmlsls_s32(vget_lane_s64(a, 0), vget_lane_s32(b, 0), vget_lane_s32(c, 0)))
#define il2x_vqdmullh_s16__s16_s16(a, b) vset_lane_s32(vqdmullh_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0)), vdup_n_s32(0), 0)
#define il2x_vqdmulls_s32__s32_s32(a, b) vdup_n_s64(vqdmulls_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0)))
#define il2x_vqdmullh_laneq_s16__s16_s16(a, b, c) vset_lane_s32(vqdmullh_laneq_s16(vget_lane_s16(a, 0), b, c), vdup_n_s32(0), 0)
#define il2x_vqdmullh_lane_s16__s16_s16(a, b, c) vset_lane_s32(vqdmullh_lane_s16(vget_lane_s16(a, 0), b, c), vdup_n_s32(0), 0)
#define il2x_vqdmulls_laneq_s32__s32_s32(a, b, c) vdup_n_s64(vqdmulls_laneq_s32(vget_lane_s32(a, 0), b, c))
#define il2x_vqdmulls_lane_s32__s32_s32(a, b, c) vdup_n_s64(vqdmulls_lane_s32(vget_lane_s32(a, 0), b, c))
#define il2x_vqdmlalh_laneq_s16__s32_s16_s16(a, b, c, d) vset_lane_s32(vqdmlalh_laneq_s16(vget_lane_s32(a, 0), vget_lane_s16(b, 0), c, d), vdup_n_s32(0), 0)
#define il2x_vqdmlalh_lane_s16__s32_s16_s16(a, b, c, d) vset_lane_s32(vqdmlalh_lane_s16(vget_lane_s32(a, 0), vget_lane_s16(b, 0), c, d), vdup_n_s32(0), 0)
#define il2x_vqdmlals_laneq_s32__s64_s32_s32(a, b, c, d) vdup_n_s64(vqdmlals_laneq_s32(vget_lane_s64(a, 0), vget_lane_s32(b, 0), c, d))
#define il2x_vqdmlals_lane_s32__s64_s32_s32(a, b, c, d) vdup_n_s64(vqdmlals_lane_s32(vget_lane_s64(a, 0), vget_lane_s32(b, 0), c, d))
#define il2x_vqdmlslh_laneq_s16__s32_s16_s16(a, b, c, d) vset_lane_s32(vqdmlslh_laneq_s16(vget_lane_s32(a, 0), vget_lane_s16(b, 0), c, d), vdup_n_s32(0), 0)
#define il2x_vqdmlslh_lane_s16__s32_s16_s16(a, b, c, d) vset_lane_s32(vqdmlslh_lane_s16(vget_lane_s32(a, 0), vget_lane_s16(b, 0), c, d), vdup_n_s32(0), 0)
#define il2x_vqdmlsls_laneq_s32__s64_s32_s32(a, b, c, d) vdup_n_s64(vqdmlsls_laneq_s32(vget_lane_s64(a, 0), vget_lane_s32(b, 0), c, d))
#define il2x_vqdmlsls_lane_s32__s64_s32_s32(a, b, c, d) vdup_n_s64(vqdmlsls_lane_s32(vget_lane_s64(a, 0), vget_lane_s32(b, 0), c, d))
#define il2x_vmulxq_lane_f64__f64_f64(a, b) vmulxq_lane_f64(a, b, 0)
#define il2x_vmulxs_f32__f32_f32(a, b) vset_lane_f32(vmulxs_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_f32(0), 0)
#define il2x_vmulxd_laneq_f64__f64_f64(a, b, c) vdup_n_f64(vmulxd_laneq_f64(vget_lane_f64(a, 0), b, c))
#define il2x_vmulxs_laneq_f32__f32_f32(a, b, c) vset_lane_f32(vmulxs_laneq_f32(vget_lane_f32(a, 0), b, c), vdup_n_f32(0), 0)
#define il2x_vmulxs_lane_f32__f32_f32(a, b, c) vset_lane_f32(vmulxs_lane_f32(vget_lane_f32(a, 0), b, c), vdup_n_f32(0), 0)
#define il2x_vqrdmulhh_s16__s16_s16(a, b) vset_lane_s16(vqrdmulhh_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0)), vdup_n_s16(0), 0)
#define il2x_vqrdmulhs_s32__s32_s32(a, b) vset_lane_s32(vqrdmulhs_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0)), vdup_n_s32(0), 0)
#define il2x_vqrdmulhh_laneq_s16__s16_s16(a, b, c) vset_lane_s16(vqrdmulhh_laneq_s16(vget_lane_s16(a, 0), b, c), vdup_n_s16(0), 0)
#define il2x_vqrdmulhh_lane_s16__s16_s16(a, b, c) vset_lane_s16(vqrdmulhh_lane_s16(vget_lane_s16(a, 0), b, c), vdup_n_s16(0), 0)
#define il2x_vqrdmulhs_laneq_s32__s32_s32(a, b, c) vset_lane_s32(vqrdmulhs_laneq_s32(vget_lane_s32(a, 0), b, c), vdup_n_s32(0), 0)
#define il2x_vqrdmulhs_lane_s32__s32_s32(a, b, c) vset_lane_s32(vqrdmulhs_lane_s32(vget_lane_s32(a, 0), b, c), vdup_n_s32(0), 0)
#define il2x_vmuld_laneq_f64__f64_f64(a, b, c) vdup_n_f64(vmuld_laneq_f64(vget_lane_f64(a, 0), b, c))
#define il2x_vqnegh_s16__s16(a) vset_lane_s16(vqnegh_s16(vget_lane_s16(a, 0)), vdup_n_s16(0), 0)
#define il2x_vqnegs_s32__s32(a) vset_lane_s32(vqnegs_s32(vget_lane_s32(a, 0)), vdup_n_s32(0), 0)
#define il2x_vqnegd_s64__s64(a) vdup_n_s64(vqnegd_s64(vget_lane_s64(a, 0)))
#define il2x_vqnegb_s8__s8(a) vset_lane_s8(vqnegb_s8(vget_lane_s8(a, 0)), vdup_n_s8(0), 0)
#define il2x_vrecpes_f32__f32(a) vset_lane_f32(vrecpes_f32(vget_lane_f32(a, 0)), vdup_n_f32(0), 0)
#define il2x_vrecpxd_f64__f64(a) vdup_n_f64(vrecpxd_f64(vget_lane_f64(a, 0)))
#define il2x_vrecpxs_f32__f32(a) vset_lane_f32(vrecpxs_f32(vget_lane_f32(a, 0)), vdup_n_f32(0), 0)
#define il2x_vrsqrtes_f32__f32(a) vset_lane_f32(vrsqrtes_f32(vget_lane_f32(a, 0)), vdup_n_f32(0), 0)
#define il2x_vrsqrtss_f32__f32_f32(a, b) vset_lane_f32(vrsqrtss_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_f32(0), 0)
#define il2x_vrecpss_f32__f32_f32(a, b) vset_lane_f32(vrecpss_f32(vget_lane_f32(a, 0), vget_lane_f32(b, 0)), vdup_n_f32(0), 0)
#define il2x_vqrshlh_s16__s16_s16(a, b) vset_lane_s16(vqrshlh_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0)), vdup_n_s16(0), 0)
#define il2x_vqrshls_s32__s32_s32(a, b) vset_lane_s32(vqrshls_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0)), vdup_n_s32(0), 0)
#define il2x_vqrshlb_s8__s8_s8(a, b) vset_lane_s8(vqrshlb_s8(vget_lane_s8(a, 0), vget_lane_s8(b, 0)), vdup_n_s8(0), 0)
#define il2x_vqshlh_s16__s16_s16(a, b) vset_lane_s16(vqshlh_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0)), vdup_n_s16(0), 0)
#define il2x_vqshls_s32__s32_s32(a, b) vset_lane_s32(vqshls_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0)), vdup_n_s32(0), 0)
#define il2x_vqshlb_s8__s8_s8(a, b) vset_lane_s8(vqshlb_s8(vget_lane_s8(a, 0), vget_lane_s8(b, 0)), vdup_n_s8(0), 0)
#define il2x_vqshlb_n_u8__u8(a, b) vset_lane_u8(vqshlb_n_u8(vget_lane_u8(a, 0), b), vdup_n_u8(0), 0)
#define il2x_vqshlh_n_s16__s16(a, b) vset_lane_s16(vqshlh_n_s16(vget_lane_s16(a, 0), b), vdup_n_s16(0), 0)
#define il2x_vqshls_n_s32__s32(a, b) vset_lane_s32(vqshls_n_s32(vget_lane_s32(a, 0), b), vdup_n_s32(0), 0)
#define il2x_vqshlb_n_s8__s8(a, b) vset_lane_s8(vqshlb_n_s8(vget_lane_s8(a, 0), b), vdup_n_s8(0), 0)
#define il2x_vqshlh_n_u16__u16(a, b) vset_lane_u16(vqshlh_n_u16(vget_lane_u16(a, 0), b), vdup_n_u16(0), 0)
#define il2x_vqshls_n_u32__u32(a, b) vset_lane_u32(vqshls_n_u32(vget_lane_u32(a, 0), b), vdup_n_u32(0), 0)
#define il2x_vqshluh_n_s16__s16(a, b) vset_lane_u16(vqshluh_n_s16(vget_lane_s16(a, 0), b), vdup_n_u16(0), 0)
#define il2x_vqshlus_n_s32__s32(a, b) vset_lane_u32(vqshlus_n_s32(vget_lane_s32(a, 0), b), vdup_n_u32(0), 0)
#define il2x_vqshlub_n_s8__s8(a, b) vset_lane_u8(vqshlub_n_s8(vget_lane_s8(a, 0), b), vdup_n_u8(0), 0)
#define il2x_vqrshlb_u8__u8_s8(a, b) vset_lane_u8(vqrshlb_u8(vget_lane_u8(a, 0), vget_lane_s8(b, 0)), vdup_n_u8(0), 0)
#define il2x_vqrshlh_u16__s16_s16(a, b) vreinterpret_s16_u16(vset_lane_u16(vqrshlh_u16((uint16_t)vget_lane_s16(a, 0), vget_lane_s16(b, 0)), vdup_n_u16(0), 0))
#define il2x_vqrshls_u32__s32_s32(a, b) vreinterpret_s32_u32(vset_lane_u32(vqrshls_u32((uint32_t)vget_lane_s32(a, 0), vget_lane_s32(b, 0)), vdup_n_u32(0), 0))
#define il2x_vqrshlb_u8__s8_s8(a, b) vreinterpret_s8_u8(vset_lane_u8(vqrshlb_u8((uint8_t)vget_lane_s8(a, 0), vget_lane_s8(b, 0)), vdup_n_u8(0), 0))
#define il2x_vqrshlh_u16__u16_s16(a, b) vset_lane_u16(vqrshlh_u16(vget_lane_u16(a, 0), vget_lane_s16(b, 0)), vdup_n_u16(0), 0)
#define il2x_vqrshls_u32__u32_s32(a, b) vset_lane_u32(vqrshls_u32(vget_lane_u32(a, 0), vget_lane_s32(b, 0)), vdup_n_u32(0), 0)
#define il2x_vqshlb_u8__u8_s8(a, b) vset_lane_u8(vqshlb_u8(vget_lane_u8(a, 0), vget_lane_s8(b, 0)), vdup_n_u8(0), 0)
#define il2x_vqshlh_u16__s16_s16(a, b) vreinterpret_s16_u16(vset_lane_u16(vqshlh_u16((uint16_t)vget_lane_s16(a, 0), vget_lane_s16(b, 0)), vdup_n_u16(0), 0))
#define il2x_vqshls_u32__s32_s32(a, b) vreinterpret_s32_u32(vset_lane_u32(vqshls_u32((uint32_t)vget_lane_s32(a, 0), vget_lane_s32(b, 0)), vdup_n_u32(0), 0))
#define il2x_vqshlb_u8__s8_s8(a, b) vreinterpret_s8_u8(vset_lane_u8(vqshlb_u8((uint8_t)vget_lane_s8(a, 0), vget_lane_s8(b, 0)), vdup_n_u8(0), 0))
#define il2x_vqshlh_u16__u16_s16(a, b) vset_lane_u16(vqshlh_u16(vget_lane_u16(a, 0), vget_lane_s16(b, 0)), vdup_n_u16(0), 0)
#define il2x_vqshls_u32__u32_s32(a, b) vset_lane_u32(vqshls_u32(vget_lane_u32(a, 0), vget_lane_s32(b, 0)), vdup_n_u32(0), 0)
#define il2x_vqshrnh_n_s16__s16(a, b) vset_lane_s8(vqshrnh_n_s16(vget_lane_s16(a, 0), b), vdup_n_s8(0), 0)
#define il2x_vqshrns_n_s32__s32(a, b) vset_lane_s16(vqshrns_n_s32(vget_lane_s32(a, 0), b), vdup_n_s16(0), 0)
#define il2x_vqshrnd_n_s64__s64(a, b) vset_lane_s32(vqshrnd_n_s64(vget_lane_s64(a, 0), b), vdup_n_s32(0), 0)
#define il2x_vqshrunh_n_s16__s16(a, b) vset_lane_u8(vqshrunh_n_s16(vget_lane_s16(a, 0), b), vdup_n_u8(0), 0)
#define il2x_vqshruns_n_s32__s32(a, b) vset_lane_u16(vqshruns_n_s32(vget_lane_s32(a, 0), b), vdup_n_u16(0), 0)
#define il2x_vqshrund_n_s64__s64(a, b) vset_lane_u32(vqshrund_n_s64(vget_lane_s64(a, 0), b), vdup_n_u32(0), 0)
#define il2x_vqrshrnh_n_s16__s16(a, b) vset_lane_s8(vqrshrnh_n_s16(vget_lane_s16(a, 0), b), vdup_n_s8(0), 0)
#define il2x_vqrshrns_n_s32__s32(a, b) vset_lane_s16(vqrshrns_n_s32(vget_lane_s32(a, 0), b), vdup_n_s16(0), 0)
#define il2x_vqrshrnd_n_s64__s64(a, b) vset_lane_s32(vqrshrnd_n_s64(vget_lane_s64(a, 0), b), vdup_n_s32(0), 0)
#define il2x_vqrshrunh_n_s16__s16(a, b) vset_lane_u8(vqrshrunh_n_s16(vget_lane_s16(a, 0), b), vdup_n_u8(0), 0)
#define il2x_vqrshruns_n_s32__s32(a, b) vset_lane_u16(vqrshruns_n_s32(vget_lane_s32(a, 0), b), vdup_n_u16(0), 0)
#define il2x_vqrshrund_n_s64__s64(a, b) vset_lane_u32(vqrshrund_n_s64(vget_lane_s64(a, 0), b), vdup_n_u32(0), 0)
#define il2x_vqshrnh_n_u16__s16(a, b) vreinterpret_s8_u8(vset_lane_u8(vqshrnh_n_u16((uint16_t)vget_lane_s16(a, 0), b), vdup_n_u8(0), 0))
#define il2x_vqshrns_n_u32__s32(a, b) vreinterpret_s16_u16(vset_lane_u16(vqshrns_n_u32((uint32_t)vget_lane_s32(a, 0), b), vdup_n_u16(0), 0))
#define il2x_vqshrnd_n_u64__s64(a, b) vreinterpret_s32_u32(vset_lane_u32(vqshrnd_n_u64((uint64_t)vget_lane_s64(a, 0), b), vdup_n_u32(0), 0))
#define il2x_vqshrnh_n_u16__u16(a, b) vset_lane_u8(vqshrnh_n_u16(vget_lane_u16(a, 0), b), vdup_n_u8(0), 0)
#define il2x_vqshrns_n_u32__u32(a, b) vset_lane_u16(vqshrns_n_u32(vget_lane_u32(a, 0), b), vdup_n_u16(0), 0)
#define il2x_vqshrnd_n_u64__u64(a, b) vset_lane_u32(vqshrnd_n_u64(vget_lane_u64(a, 0), b), vdup_n_u32(0), 0)
#define il2x_vqrshrnh_n_u16__s16(a, b) vreinterpret_s8_u8(vset_lane_u8(vqrshrnh_n_u16((uint16_t)vget_lane_s16(a, 0), b), vdup_n_u8(0), 0))
#define il2x_vqrshrns_n_u32__s32(a, b) vreinterpret_s16_u16(vset_lane_u16(vqrshrns_n_u32((uint32_t)vget_lane_s32(a, 0), b), vdup_n_u16(0), 0))
#define il2x_vqrshrnd_n_u64__s64(a, b) vreinterpret_s32_u32(vset_lane_u32(vqrshrnd_n_u64((uint64_t)vget_lane_s64(a, 0), b), vdup_n_u32(0), 0))
#define il2x_vqrshrnh_n_u16__u16(a, b) vset_lane_u8(vqrshrnh_n_u16(vget_lane_u16(a, 0), b), vdup_n_u8(0), 0)
#define il2x_vqrshrns_n_u32__u32(a, b) vset_lane_u16(vqrshrns_n_u32(vget_lane_u32(a, 0), b), vdup_n_u16(0), 0)
#define il2x_vqrshrnd_n_u64__u64(a, b) vset_lane_u32(vqrshrnd_n_u64(vget_lane_u64(a, 0), b), vdup_n_u32(0), 0)
#define il2x_vqsubb_u8__u8_u8(a, b) vset_lane_u8(vqsubb_u8(vget_lane_u8(a, 0), vget_lane_u8(b, 0)), vdup_n_u8(0), 0)
#define il2x_vqsubh_s16__s16_s16(a, b) vset_lane_s16(vqsubh_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0)), vdup_n_s16(0), 0)
#define il2x_vqsubs_s32__s32_s32(a, b) vset_lane_s32(vqsubs_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0)), vdup_n_s32(0), 0)
#define il2x_vqsubb_s8__s8_s8(a, b) vset_lane_s8(vqsubb_s8(vget_lane_s8(a, 0), vget_lane_s8(b, 0)), vdup_n_s8(0), 0)
#define il2x_vqsubh_u16__u16_u16(a, b) vset_lane_u16(vqsubh_u16(vget_lane_u16(a, 0), vget_lane_u16(b, 0)), vdup_n_u16(0), 0)
#define il2x_vqsubs_u32__u32_u32(a, b) vset_lane_u32(vqsubs_u32(vget_lane_u32(a, 0), vget_lane_u32(b, 0)), vdup_n_u32(0), 0)
#define il2x_vqtbx1q_s8__s8_s8_s8(a, b, c) vqtbx1q_s8(a, b, vreinterpretq_u8_s8(c))
#define il2x_vqrdmlahh_s16__s16_s16_s16(a, b, c) vset_lane_s16(vqrdmlahh_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0), vget_lane_s16(c, 0)), vdup_n_s16(0), 0)
#define il2x_vqrdmlahs_s32__s32_s32_s32(a, b, c) vset_lane_s32(vqrdmlahs_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0), vget_lane_s32(c, 0)), vdup_n_s32(0), 0)
#define il2x_vqrdmlshh_s16__s16_s16_s16(a, b, c) vset_lane_s16(vqrdmlshh_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0), vget_lane_s16(c, 0)), vdup_n_s16(0), 0)
#define il2x_vqrdmlshs_s32__s32_s32_s32(a, b, c) vset_lane_s32(vqrdmlshs_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0), vget_lane_s32(c, 0)), vdup_n_s32(0), 0)
#define il2x_vqrdmlahh_laneq_s16__s16_s16_s16(a, b, c, d) vset_lane_s16(vqrdmlahh_laneq_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0), c, d), vdup_n_s16(0), 0)
#define il2x_vqrdmlahh_lane_s16__s16_s16_s16(a, b, c, d) vset_lane_s16(vqrdmlahh_lane_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0), c, d), vdup_n_s16(0), 0)
#define il2x_vqrdmlahs_laneq_s32__s32_s32_s32(a, b, c, d) vset_lane_s32(vqrdmlahs_laneq_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0), c, d), vdup_n_s32(0), 0)
#define il2x_vqrdmlahs_lane_s32__s32_s32_s32(a, b, c, d) vset_lane_s32(vqrdmlahs_lane_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0), c, d), vdup_n_s32(0), 0)
#define il2x_vqrdmlshh_laneq_s16__s16_s16_s16(a, b, c, d) vset_lane_s16(vqrdmlshh_laneq_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0), c, d), vdup_n_s16(0), 0)
#define il2x_vqrdmlshh_lane_s16__s16_s16_s16(a, b, c, d) vset_lane_s16(vqrdmlshh_lane_s16(vget_lane_s16(a, 0), vget_lane_s16(b, 0), c, d), vdup_n_s16(0), 0)
#define il2x_vqrdmlshs_laneq_s32__s32_s32_s32(a, b, c, d) vset_lane_s32(vqrdmlshs_laneq_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0), c, d), vdup_n_s32(0), 0)
#define il2x_vqrdmlshs_lane_s32__s32_s32_s32(a, b, c, d) vset_lane_s32(vqrdmlshs_lane_s32(vget_lane_s32(a, 0), vget_lane_s32(b, 0), c, d), vdup_n_s32(0), 0)
/* ---- end of generated: more of NEON ---- */

/*
 * The instructions .NET has no class for (System.Runtime.Intrinsics.Extensions.Arm; each is an extension of --simd-extension, and a
 * macro here is only used in a build that has it). Most methods there name their function of arm_neon.h or
 * arm_acle.h directly. What is here is what has other types in a method:
 *
 *  - A BFloat16 number is 16 bits in a vector of ushort to a method and a type of its own to the compiler.
 *  - The rounding to a whole number of 32 or 64 bits has no form on vectors of double in Clang before
 *    version 18 or so (Clang 15 has none, Clang 22 has it; asked through the name of its builtin function),
 *    where each element is rounded by the form on one number. And that form is __frint32x in the arm_acle.h
 *    of such a Clang (Clang 15) where the documents of ARM, GCC and a later Clang say __rint32x.
 *  - LUTI4 on numbers of 16 bits takes its table of two vectors as one struct, and a method has each as a
 *    parameter of its own.
 */
#if defined(IL2X_SIMD_ARM64)
/*
 * Half precision numbers (the classes HalfConvert, Fp16 and Fp16Fml of System.Runtime.Intrinsics.Extensions.Arm).
 * Such a number is its 16 bits in a vector of ushort to a method and float16_t to the compiler. The
 * conversions to and from float are instructions of every ARM64 CPU (HalfConvert); the arithmetic is the
 * extension 'fp16' and the widening products are 'fp16fml', and a macro of those is only used in a build
 * that has its extension. (Written by a generator.)
 */
#define IL2X_HD(value) vreinterpret_f16_u16(value)
#define IL2X_HQ(value) vreinterpretq_f16_u16(value)
#define il2x_vcvt_f32_f16(value) vcvt_f32_f16(IL2X_HD(value))
#define il2x_vcvt_high_f32_f16(value) vcvt_high_f32_f16(IL2X_HQ(value))
#define il2x_vcvt_f16_f32(value) vreinterpret_u16_f16(vcvt_f16_f32(value))
#define il2x_vcvt_high_f16_f32(lower, value) vreinterpretq_u16_f16(vcvt_high_f16_f32(IL2X_HD(lower), value))
#define il2x_vaddq_f16(a, b) vreinterpretq_u16_f16(vaddq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vsubq_f16(a, b) vreinterpretq_u16_f16(vsubq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vmulq_f16(a, b) vreinterpretq_u16_f16(vmulq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vdivq_f16(a, b) vreinterpretq_u16_f16(vdivq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vmaxq_f16(a, b) vreinterpretq_u16_f16(vmaxq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vminq_f16(a, b) vreinterpretq_u16_f16(vminq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vmaxnmq_f16(a, b) vreinterpretq_u16_f16(vmaxnmq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vminnmq_f16(a, b) vreinterpretq_u16_f16(vminnmq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vabdq_f16(a, b) vreinterpretq_u16_f16(vabdq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vmulxq_f16(a, b) vreinterpretq_u16_f16(vmulxq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vpaddq_f16(a, b) vreinterpretq_u16_f16(vpaddq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vpmaxq_f16(a, b) vreinterpretq_u16_f16(vpmaxq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vpminq_f16(a, b) vreinterpretq_u16_f16(vpminq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vpmaxnmq_f16(a, b) vreinterpretq_u16_f16(vpmaxnmq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vpminnmq_f16(a, b) vreinterpretq_u16_f16(vpminnmq_f16(IL2X_HQ(a), IL2X_HQ(b)))
#define il2x_vabsq_f16(a) vreinterpretq_u16_f16(vabsq_f16(IL2X_HQ(a)))
#define il2x_vnegq_f16(a) vreinterpretq_u16_f16(vnegq_f16(IL2X_HQ(a)))
#define il2x_vsqrtq_f16(a) vreinterpretq_u16_f16(vsqrtq_f16(IL2X_HQ(a)))
#define il2x_vrndnq_f16(a) vreinterpretq_u16_f16(vrndnq_f16(IL2X_HQ(a)))
#define il2x_vrndaq_f16(a) vreinterpretq_u16_f16(vrndaq_f16(IL2X_HQ(a)))
#define il2x_vrndmq_f16(a) vreinterpretq_u16_f16(vrndmq_f16(IL2X_HQ(a)))
#define il2x_vrndpq_f16(a) vreinterpretq_u16_f16(vrndpq_f16(IL2X_HQ(a)))
#define il2x_vrndq_f16(a) vreinterpretq_u16_f16(vrndq_f16(IL2X_HQ(a)))
#define il2x_vfmaq_f16(a, b, c) vreinterpretq_u16_f16(vfmaq_f16(IL2X_HQ(a), IL2X_HQ(b), IL2X_HQ(c)))
#define il2x_vfmsq_f16(a, b, c) vreinterpretq_u16_f16(vfmsq_f16(IL2X_HQ(a), IL2X_HQ(b), IL2X_HQ(c)))
#define il2x_vceqq_f16(a, b) vceqq_f16(IL2X_HQ(a), IL2X_HQ(b))
#define il2x_vcgtq_f16(a, b) vcgtq_f16(IL2X_HQ(a), IL2X_HQ(b))
#define il2x_vcgeq_f16(a, b) vcgeq_f16(IL2X_HQ(a), IL2X_HQ(b))
#define il2x_vcltq_f16(a, b) vcltq_f16(IL2X_HQ(a), IL2X_HQ(b))
#define il2x_vcleq_f16(a, b) vcleq_f16(IL2X_HQ(a), IL2X_HQ(b))
#define il2x_vcagtq_f16(a, b) vcagtq_f16(IL2X_HQ(a), IL2X_HQ(b))
#define il2x_vcageq_f16(a, b) vcageq_f16(IL2X_HQ(a), IL2X_HQ(b))
#define il2x_vcaltq_f16(a, b) vcaltq_f16(IL2X_HQ(a), IL2X_HQ(b))
#define il2x_vcaleq_f16(a, b) vcaleq_f16(IL2X_HQ(a), IL2X_HQ(b))
#define il2x_vcvtq_s16_f16(a) vcvtq_s16_f16(IL2X_HQ(a))
#define il2x_vcvtq_u16_f16(a) vcvtq_u16_f16(IL2X_HQ(a))
#define il2x_vcvtnq_s16_f16(a) vcvtnq_s16_f16(IL2X_HQ(a))
#define il2x_vcvtnq_u16_f16(a) vcvtnq_u16_f16(IL2X_HQ(a))
#define il2x_vcvtaq_s16_f16(a) vcvtaq_s16_f16(IL2X_HQ(a))
#define il2x_vcvtaq_u16_f16(a) vcvtaq_u16_f16(IL2X_HQ(a))
#define il2x_vcvtmq_s16_f16(a) vcvtmq_s16_f16(IL2X_HQ(a))
#define il2x_vcvtmq_u16_f16(a) vcvtmq_u16_f16(IL2X_HQ(a))
#define il2x_vcvtpq_s16_f16(a) vcvtpq_s16_f16(IL2X_HQ(a))
#define il2x_vcvtpq_u16_f16(a) vcvtpq_u16_f16(IL2X_HQ(a))
#define il2x_vcvtq_f16_s16(a) vreinterpretq_u16_f16(vcvtq_f16_s16(a))
#define il2x_vcvtq_f16_u16(a) vreinterpretq_u16_f16(vcvtq_f16_u16(a))
#define il2x_vadd_f16(a, b) vreinterpret_u16_f16(vadd_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vsub_f16(a, b) vreinterpret_u16_f16(vsub_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vmul_f16(a, b) vreinterpret_u16_f16(vmul_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vdiv_f16(a, b) vreinterpret_u16_f16(vdiv_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vmax_f16(a, b) vreinterpret_u16_f16(vmax_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vmin_f16(a, b) vreinterpret_u16_f16(vmin_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vmaxnm_f16(a, b) vreinterpret_u16_f16(vmaxnm_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vminnm_f16(a, b) vreinterpret_u16_f16(vminnm_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vabd_f16(a, b) vreinterpret_u16_f16(vabd_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vmulx_f16(a, b) vreinterpret_u16_f16(vmulx_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vpadd_f16(a, b) vreinterpret_u16_f16(vpadd_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vpmax_f16(a, b) vreinterpret_u16_f16(vpmax_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vpmin_f16(a, b) vreinterpret_u16_f16(vpmin_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vpmaxnm_f16(a, b) vreinterpret_u16_f16(vpmaxnm_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vpminnm_f16(a, b) vreinterpret_u16_f16(vpminnm_f16(IL2X_HD(a), IL2X_HD(b)))
#define il2x_vabs_f16(a) vreinterpret_u16_f16(vabs_f16(IL2X_HD(a)))
#define il2x_vneg_f16(a) vreinterpret_u16_f16(vneg_f16(IL2X_HD(a)))
#define il2x_vsqrt_f16(a) vreinterpret_u16_f16(vsqrt_f16(IL2X_HD(a)))
#define il2x_vrndn_f16(a) vreinterpret_u16_f16(vrndn_f16(IL2X_HD(a)))
#define il2x_vrnda_f16(a) vreinterpret_u16_f16(vrnda_f16(IL2X_HD(a)))
#define il2x_vrndm_f16(a) vreinterpret_u16_f16(vrndm_f16(IL2X_HD(a)))
#define il2x_vrndp_f16(a) vreinterpret_u16_f16(vrndp_f16(IL2X_HD(a)))
#define il2x_vrnd_f16(a) vreinterpret_u16_f16(vrnd_f16(IL2X_HD(a)))
#define il2x_vfma_f16(a, b, c) vreinterpret_u16_f16(vfma_f16(IL2X_HD(a), IL2X_HD(b), IL2X_HD(c)))
#define il2x_vfms_f16(a, b, c) vreinterpret_u16_f16(vfms_f16(IL2X_HD(a), IL2X_HD(b), IL2X_HD(c)))
#define il2x_vceq_f16(a, b) vceq_f16(IL2X_HD(a), IL2X_HD(b))
#define il2x_vcgt_f16(a, b) vcgt_f16(IL2X_HD(a), IL2X_HD(b))
#define il2x_vcge_f16(a, b) vcge_f16(IL2X_HD(a), IL2X_HD(b))
#define il2x_vclt_f16(a, b) vclt_f16(IL2X_HD(a), IL2X_HD(b))
#define il2x_vcle_f16(a, b) vcle_f16(IL2X_HD(a), IL2X_HD(b))
#define il2x_vcagt_f16(a, b) vcagt_f16(IL2X_HD(a), IL2X_HD(b))
#define il2x_vcage_f16(a, b) vcage_f16(IL2X_HD(a), IL2X_HD(b))
#define il2x_vcalt_f16(a, b) vcalt_f16(IL2X_HD(a), IL2X_HD(b))
#define il2x_vcale_f16(a, b) vcale_f16(IL2X_HD(a), IL2X_HD(b))
#define il2x_vcvt_s16_f16(a) vcvt_s16_f16(IL2X_HD(a))
#define il2x_vcvt_u16_f16(a) vcvt_u16_f16(IL2X_HD(a))
#define il2x_vcvtn_s16_f16(a) vcvtn_s16_f16(IL2X_HD(a))
#define il2x_vcvtn_u16_f16(a) vcvtn_u16_f16(IL2X_HD(a))
#define il2x_vcvta_s16_f16(a) vcvta_s16_f16(IL2X_HD(a))
#define il2x_vcvta_u16_f16(a) vcvta_u16_f16(IL2X_HD(a))
#define il2x_vcvtm_s16_f16(a) vcvtm_s16_f16(IL2X_HD(a))
#define il2x_vcvtm_u16_f16(a) vcvtm_u16_f16(IL2X_HD(a))
#define il2x_vcvtp_s16_f16(a) vcvtp_s16_f16(IL2X_HD(a))
#define il2x_vcvtp_u16_f16(a) vcvtp_u16_f16(IL2X_HD(a))
#define il2x_vcvt_f16_s16(a) vreinterpret_u16_f16(vcvt_f16_s16(a))
#define il2x_vcvt_f16_u16(a) vreinterpret_u16_f16(vcvt_f16_u16(a))
#define il2x_vfmlalq_low_f16(a, b, c) vfmlalq_low_f16(a, IL2X_HQ(b), IL2X_HQ(c))
#define il2x_vfmlslq_low_f16(a, b, c) vfmlslq_low_f16(a, IL2X_HQ(b), IL2X_HQ(c))
#define il2x_vfmlalq_high_f16(a, b, c) vfmlalq_high_f16(a, IL2X_HQ(b), IL2X_HQ(c))
#define il2x_vfmlslq_high_f16(a, b, c) vfmlslq_high_f16(a, IL2X_HQ(b), IL2X_HQ(c))
#define il2x_vfmlal_low_f16(a, b, c) vfmlal_low_f16(a, IL2X_HD(b), IL2X_HD(c))
#define il2x_vfmlsl_low_f16(a, b, c) vfmlsl_low_f16(a, IL2X_HD(b), IL2X_HD(c))
#define il2x_vfmlal_high_f16(a, b, c) vfmlal_high_f16(a, IL2X_HD(b), IL2X_HD(c))
#define il2x_vfmlsl_high_f16(a, b, c) vfmlsl_high_f16(a, IL2X_HD(b), IL2X_HD(c))
#define il2x_vfmlalq_laneq_low_f16(a, b, c, index) vfmlalq_laneq_low_f16(a, IL2X_HQ(b), IL2X_HQ(c), index)
#define il2x_vfmlslq_laneq_low_f16(a, b, c, index) vfmlslq_laneq_low_f16(a, IL2X_HQ(b), IL2X_HQ(c), index)
#define il2x_vfmlalq_laneq_high_f16(a, b, c, index) vfmlalq_laneq_high_f16(a, IL2X_HQ(b), IL2X_HQ(c), index)
#define il2x_vfmlslq_laneq_high_f16(a, b, c, index) vfmlslq_laneq_high_f16(a, IL2X_HQ(b), IL2X_HQ(c), index)

#define il2x_vbfdotq_f32(addend, left, right) vbfdotq_f32(addend, vreinterpretq_bf16_u16(left), vreinterpretq_bf16_u16(right))
#define il2x_vbfdotq_laneq_f32(addend, left, right, index) vbfdotq_laneq_f32(addend, vreinterpretq_bf16_u16(left), vreinterpretq_bf16_u16(right), index)
#define il2x_vbfmmlaq_f32(addend, left, right) vbfmmlaq_f32(addend, vreinterpretq_bf16_u16(left), vreinterpretq_bf16_u16(right))
#define il2x_vbfmlalbq_f32(addend, left, right) vbfmlalbq_f32(addend, vreinterpretq_bf16_u16(left), vreinterpretq_bf16_u16(right))
#define il2x_vbfmlaltq_f32(addend, left, right) vbfmlaltq_f32(addend, vreinterpretq_bf16_u16(left), vreinterpretq_bf16_u16(right))
#define il2x_vbfmlalbq_laneq_f32(addend, left, right, index) vbfmlalbq_laneq_f32(addend, vreinterpretq_bf16_u16(left), vreinterpretq_bf16_u16(right), index)
#define il2x_vbfmlaltq_laneq_f32(addend, left, right, index) vbfmlaltq_laneq_f32(addend, vreinterpretq_bf16_u16(left), vreinterpretq_bf16_u16(right), index)
#define il2x_vcvt_bf16_f32(value) vreinterpret_u16_bf16(vcvt_bf16_f32(value))
#define il2x_vcvtq_low_bf16_f32(value) vreinterpretq_u16_bf16(vcvtq_low_bf16_f32(value))
#define il2x_vcvtq_high_bf16_f32(lower, value) vreinterpretq_u16_bf16(vcvtq_high_bf16_f32(vreinterpretq_bf16_u16(lower), value))
#define il2x_vcvt_f32_bf16(value) vcvt_f32_bf16(vreinterpret_bf16_u16(value))
#define il2x_vcvtq_low_f32_bf16(value) vcvtq_low_f32_bf16(vreinterpretq_bf16_u16(value))
#define il2x_vcvtq_high_f32_bf16(value) vcvtq_high_f32_bf16(vreinterpretq_bf16_u16(value))

#if defined(IL2X_COMPILER_MSVC)
/*
 * The C compiler of Microsoft has no function for the rounding to a whole number of 32 or 64 bits (FRINT32X,
 * FRINT32Z, FRINT64X, FRINT64Z) and none for the conversion of JavaScript (FJCVTZS; arm64_neon.h of 14.52),
 * and no way to write an instruction by its number. Both are in the level armv9-a, which every compiler has
 * to build, so with this compiler they are C code that computes what the instructions compute:
 *  - the rounding is the rounding of ARMv8.0 (FRINTX in the mode of the thread, FRINTZ toward zero), and a
 *    result that is no number of the integer type (too large, an infinity, a NaN) is the lowest number of
 *    that type, which is what the instruction returns;
 *  - the conversion cuts the fraction off and takes the result modulo 2^32, 0 for an infinity and a NaN.
 * Tests/IntrinsicsExtensions holds them to the same plain code as the instructions.
 */
#define IL2X_MSVC_ROUNDS(NAME, ROUNDQ, ROUND, LIMIT_F32, LIMIT_F64) \
IL2X_MSVC_ROUND_OF(NAME##q, float32x4_t, uint32x4_t, q, f32, 32, ROUNDQ, LIMIT_F32) \
IL2X_MSVC_ROUND_OF(NAME##q, float64x2_t, uint64x2_t, q, f64, 64, ROUNDQ, LIMIT_F64) \
IL2X_MSVC_ROUND_OF(NAME, float32x2_t, uint32x2_t, , f32, 32, ROUND, LIMIT_F32)
#define IL2X_MSVC_ROUND_OF(NAME, TYPE, MASK, Q, S, BITS, ROUND, LIMIT) \
IL2X_SIMD_INLINE TYPE il2x_msvc_##NAME##_##S(TYPE value) \
{ \
	TYPE rounded = ROUND##_##S(value); \
	MASK fits = vand##Q##_u##BITS(vcge##Q##_##S(rounded, vdup##Q##_n_##S(-LIMIT)), vclt##Q##_##S(rounded, vdup##Q##_n_##S(LIMIT))); \
	return vbsl##Q##_##S(fits, rounded, vdup##Q##_n_##S(-LIMIT)); \
}
IL2X_MSVC_ROUNDS(vrnd32x, vrndxq, vrndx, 2147483648.0f, 2147483648.0)
IL2X_MSVC_ROUNDS(vrnd32z, vrndq, vrnd, 2147483648.0f, 2147483648.0)
IL2X_MSVC_ROUNDS(vrnd64x, vrndxq, vrndx, 9223372036854775808.0f, 9223372036854775808.0)
IL2X_MSVC_ROUNDS(vrnd64z, vrndq, vrnd, 9223372036854775808.0f, 9223372036854775808.0)
#define vrnd32xq_f32(value) il2x_msvc_vrnd32xq_f32(value)
#define vrnd32zq_f32(value) il2x_msvc_vrnd32zq_f32(value)
#define vrnd64xq_f32(value) il2x_msvc_vrnd64xq_f32(value)
#define vrnd64zq_f32(value) il2x_msvc_vrnd64zq_f32(value)
#define vrnd32x_f32(value) il2x_msvc_vrnd32x_f32(value)
#define vrnd32z_f32(value) il2x_msvc_vrnd32z_f32(value)
#define vrnd64x_f32(value) il2x_msvc_vrnd64x_f32(value)
#define vrnd64z_f32(value) il2x_msvc_vrnd64z_f32(value)
#define il2x_vrnd32xq_f64(value) il2x_msvc_vrnd32xq_f64(value)
#define il2x_vrnd32zq_f64(value) il2x_msvc_vrnd32zq_f64(value)
#define il2x_vrnd64xq_f64(value) il2x_msvc_vrnd64xq_f64(value)
#define il2x_vrnd64zq_f64(value) il2x_msvc_vrnd64zq_f64(value)
#define il2x_rint32xf(value) vgetq_lane_f32(il2x_msvc_vrnd32xq_f32(vdupq_n_f32(value)), 0)
#define il2x_rint32zf(value) vgetq_lane_f32(il2x_msvc_vrnd32zq_f32(vdupq_n_f32(value)), 0)
#define il2x_rint64xf(value) vgetq_lane_f32(il2x_msvc_vrnd64xq_f32(vdupq_n_f32(value)), 0)
#define il2x_rint64zf(value) vgetq_lane_f32(il2x_msvc_vrnd64zq_f32(vdupq_n_f32(value)), 0)
#define il2x_rint32x(value) vgetq_lane_f64(il2x_msvc_vrnd32xq_f64(vdupq_n_f64(value)), 0)
#define il2x_rint32z(value) vgetq_lane_f64(il2x_msvc_vrnd32zq_f64(vdupq_n_f64(value)), 0)
#define il2x_rint64x(value) vgetq_lane_f64(il2x_msvc_vrnd64xq_f64(vdupq_n_f64(value)), 0)
#define il2x_rint64z(value) vgetq_lane_f64(il2x_msvc_vrnd64zq_f64(vdupq_n_f64(value)), 0)

IL2X_SIMD_INLINE int il2x_msvc_jcvt(double value)
{
	union { double number; unsigned __int64 bits; } parts;
	unsigned __int64 mantissa;
	unsigned int result;
	int exponent;
	parts.number = value;
	exponent = (int)((parts.bits >> 52) & 0x7FF) - 1023;
	/* below 1, an infinity or a NaN, or a multiple of 2^32 */
	if (exponent < 0 || exponent > 83) return 0;
	mantissa = (parts.bits & 0xFFFFFFFFFFFFFui64) | 0x10000000000000ui64;
	result = exponent >= 52 ? (unsigned int)(mantissa << (exponent - 52)) : (unsigned int)(mantissa >> (52 - exponent));
	return (int)((parts.bits >> 63) != 0 ? 0u - result : result);
}
#define __jcvt(value) il2x_msvc_jcvt(value)
#else
#if defined(__clang__) && !__has_builtin(__builtin_arm_rint32x)
#define il2x_rint32x(value) __frint32x(value)
#define il2x_rint32z(value) __frint32z(value)
#define il2x_rint64x(value) __frint64x(value)
#define il2x_rint64z(value) __frint64z(value)
#define il2x_rint32xf(value) __frint32xf(value)
#define il2x_rint32zf(value) __frint32zf(value)
#define il2x_rint64xf(value) __frint64xf(value)
#define il2x_rint64zf(value) __frint64zf(value)
#else
#define il2x_rint32x(value) __rint32x(value)
#define il2x_rint32z(value) __rint32z(value)
#define il2x_rint64x(value) __rint64x(value)
#define il2x_rint64z(value) __rint64z(value)
#define il2x_rint32xf(value) __rint32xf(value)
#define il2x_rint32zf(value) __rint32zf(value)
#define il2x_rint64xf(value) __rint64xf(value)
#define il2x_rint64zf(value) __rint64zf(value)
#endif

#if defined(__clang__) && defined(__ARM_FEATURE_FRINT) && !__has_builtin(__builtin_neon_vrnd32xq_f64)
#define IL2X_NEON_ROUND_F64(NAME, ONE) \
IL2X_SIMD_INLINE float64x2_t il2x_##NAME##_f64(float64x2_t value) { return vsetq_lane_f64(ONE(vgetq_lane_f64(value, 1)), vdupq_n_f64(ONE(vgetq_lane_f64(value, 0))), 1); }
IL2X_NEON_ROUND_F64(vrnd32xq, il2x_rint32x)
IL2X_NEON_ROUND_F64(vrnd32zq, il2x_rint32z)
IL2X_NEON_ROUND_F64(vrnd64xq, il2x_rint64x)
IL2X_NEON_ROUND_F64(vrnd64zq, il2x_rint64z)
#else
#define il2x_vrnd32xq_f64(value) vrnd32xq_f64(value)
#define il2x_vrnd32zq_f64(value) vrnd32zq_f64(value)
#define il2x_vrnd64xq_f64(value) vrnd64xq_f64(value)
#define il2x_vrnd64zq_f64(value) vrnd64zq_f64(value)
#endif
#endif

IL2X_SIMD_INLINE uint16x8x2_t il2x_neon_pair_u16(uint16x8_t first, uint16x8_t second) { uint16x8x2_t pair; pair.val[0] = first; pair.val[1] = second; return pair; }
IL2X_SIMD_INLINE int16x8x2_t il2x_neon_pair_s16(int16x8_t first, int16x8_t second) { int16x8x2_t pair; pair.val[0] = first; pair.val[1] = second; return pair; }
#define il2x_vluti4q_laneq_u16_x2(table0, table1, indices, index) vluti4q_laneq_u16_x2(il2x_neon_pair_u16(table0, table1), indices, index)
#define il2x_vluti4q_laneq_s16_x2(table0, table1, indices, index) vluti4q_laneq_s16_x2(il2x_neon_pair_s16(table0, table1), indices, index)
#endif

/*
 * SME2 (--simd-extension sme2; the class System.Runtime.Intrinsics.Extensions.Arm.Sme). The instructions run in
 * the streaming mode of the CPU, which has registers of its own width (512 bits on the CPUs of Apple) and, on
 * those CPUs, none of the NEON instructions the rest of a program is made of. So no method of the class is an
 * instruction: each function here is a whole operation over memory, which enters the mode, works and leaves
 * it (__arm_locally_streaming), with the ZA array as its own (__arm_new("za")) where it uses it. A function
 * calls nothing, so nothing of the program runs in the mode.
 *
 * The results do not depend on the width of the registers: a sum of products is added up in the order of
 * its terms, each term with one rounding (FMOPA and FMLA are fused), and the dot product of floating point
 * numbers keeps a fixed number of running sums (16 of float, 8 of double), which it adds in pairs at the
 * end. With registers below 512 bits those sums go through memory; that path was not run (no test machine).
 */
#if defined(IL2X_SIMD_ARM64) && defined(__ARM_FEATURE_SME2)
#include <arm_sme.h>

/*
 * Never part of its caller: what the compiler keeps in a vector register across the end of the mode it
 * reads back with an instruction of the mode (see the dot product below), and code of a caller that was
 * mixed into such a function could be kept that way too.
 */
#define IL2X_SME_OPERATION __arm_locally_streaming __arm_new("za") static __attribute__((__noinline__, __unused__))
#define IL2X_SME_STREAMING __arm_locally_streaming static __attribute__((__noinline__, __unused__))
/*
 * The outer products of double precision numbers are an option of SME (FEAT_SME_F64F64, --simd-extension
 * smef64f64), and neither compiler defines a macro for it: the functions with them say so themselves, and
 * are only called in a build that has the option.
 */
#define IL2X_SME_SINGLE
#define IL2X_SME_DOUBLE __attribute__((target("+sme-f64f64")))

/* the width of the registers in streaming mode, in bits; RDSVL needs no mode */
IL2X_SIMD_INLINE int32_t il2x_sme_vector_bits(void) { return (int32_t)(svcntsb() * 8); }

/*
 * destination[row, column] = left[row] * right[column] + destination[row, column], or the same with the
 * product negated: one FMOPA or FMOPS for each block of the ZA tile 0, whose lines are read from the
 * destination and written back.
 */
#define IL2X_SME_OUTER(option_, name_, type_, vector_, bits_, suffix_, count_, tileMask_) \
	option_ IL2X_SME_OPERATION void name_(const type_* left, int32_t rowCount, const type_* right, int32_t columnCount, type_* destination, int32_t subtract) \
	{ \
		uint64_t width = count_(), rows = (uint64_t)rowCount, columns = (uint64_t)columnCount, row, column, line; \
		for (row = 0; row < rows; row += width) \
		{ \
			svbool_t rowMask = svwhilelt_b##bits_##_u64(row, rows); \
			uint64_t lines = rows - row < width ? rows - row : width; \
			vector_ leftPart = svld1_##suffix_(rowMask, left + row); \
			for (column = 0; column < columns; column += width) \
			{ \
				svbool_t columnMask = svwhilelt_b##bits_##_u64(column, columns); \
				type_* block = destination + row * columns + column; \
				for (line = 0; line < lines; line++) svld1_hor_za##bits_(0, (uint32_t)line, columnMask, block + line * columns); \
				if (subtract) svmops_za##bits_##_##suffix_##_m(0, rowMask, columnMask, leftPart, svld1_##suffix_(columnMask, right + column)); \
				else svmopa_za##bits_##_##suffix_##_m(0, rowMask, columnMask, leftPart, svld1_##suffix_(columnMask, right + column)); \
				for (line = 0; line < lines; line++) svst1_hor_za##bits_(0, (uint32_t)line, columnMask, block + line * columns); \
			} \
		} \
	}
IL2X_SME_OUTER(IL2X_SME_SINGLE, il2x_sme_outer_f32, float, svfloat32_t, 32, f32, svcntw, 0x11)
IL2X_SME_OUTER(IL2X_SME_DOUBLE, il2x_sme_outer_f64, double, svfloat64_t, 64, f64, svcntd, 0x01)

/*
 * destination (rows x columns) = left (rows x inner) * right (inner x columns), or that added to the
 * destination, all three row by row in memory. A block of the destination is tile 0. The rows of left that
 * belong to it are read into the lines of tile 1, so that a column of tile 1 is a column of left (streaming
 * mode has no instruction that gathers), and one FMOPA adds the products of such a column and a row of right.
 */
#define IL2X_SME_MULTIPLY(option_, name_, type_, vector_, bits_, suffix_, count_, accumulator_) \
	option_ IL2X_SME_OPERATION void name_(const type_* left, const type_* right, type_* destination, int32_t rowCount, int32_t innerCount, int32_t columnCount, int32_t add) \
	{ \
		uint64_t width = count_(), rows = (uint64_t)rowCount, inner = (uint64_t)innerCount, columns = (uint64_t)columnCount, row, column, at, line, k; \
		for (row = 0; row < rows; row += width) \
		{ \
			svbool_t rowMask = svwhilelt_b##bits_##_u64(row, rows); \
			uint64_t lines = rows - row < width ? rows - row : width; \
			for (column = 0; column < columns; column += width) \
			{ \
				svbool_t columnMask = svwhilelt_b##bits_##_u64(column, columns); \
				type_* block = destination + row * columns + column; \
				if (add) { for (line = 0; line < lines; line++) svld1_hor_za##bits_(0, (uint32_t)line, columnMask, block + line * columns); } \
				else svzero_mask_za(accumulator_); \
				for (at = 0; at < inner; at += width) \
				{ \
					svbool_t innerMask = svwhilelt_b##bits_##_u64(at, inner); \
					uint64_t count = inner - at < width ? inner - at : width; \
					for (line = 0; line < lines; line++) svld1_hor_za##bits_(1, (uint32_t)line, innerMask, left + (row + line) * inner + at); \
					for (k = 0; k < count; k++) \
					{ \
						svmopa_za##bits_##_##suffix_##_m(0, rowMask, columnMask, \
							svread_ver_za##bits_##_##suffix_##_m(svdup_##suffix_(0), rowMask, 1, (uint32_t)k), \
							svld1_##suffix_(columnMask, right + (at + k) * columns + column)); \
					} \
				} \
				for (line = 0; line < lines; line++) svst1_hor_za##bits_(0, (uint32_t)line, columnMask, block + line * columns); \
			} \
		} \
	}
IL2X_SME_MULTIPLY(IL2X_SME_SINGLE, il2x_sme_multiply_f32, float, svfloat32_t, 32, f32, svcntw, 0x11)
IL2X_SME_MULTIPLY(IL2X_SME_DOUBLE, il2x_sme_multiply_f64, double, svfloat64_t, 64, f64, svcntd, 0x01)

/*
 * The dot product of floating point numbers: element i is added to running sum i modulo 16 (8 for double)
 * as left[i] * right[i] with one rounding, and the sums are then added in pairs (0+1, 2+3, ..., then those
 * in pairs, and so on). The result is written to memory and not returned: Apple Clang 21 computes a
 * floating point number such a function returns after it has left streaming mode, with instructions that
 * exist only in that mode on a CPU of Apple (the program ends with an illegal instruction at -O2).
 */
#define IL2X_SME_DOT_FLOAT(name_, type_, vector_, bits_, suffix_, count_, sums_) \
	IL2X_SME_STREAMING void name_(const type_* left, const type_* right, int64_t length, type_* result) \
	{ \
		type_ sums[sums_]; \
		uint64_t lanes = count_(), total = (uint64_t)length, at; \
		int i, step; \
		for (i = 0; i < sums_; i++) sums[i] = 0; \
		if (lanes >= sums_) \
		{ \
			svbool_t all = svwhilelt_b##bits_##_u64(0, sums_); \
			vector_ running = svdup_##suffix_(0); \
			for (at = 0; at < total; at += sums_) \
			{ \
				svbool_t mask = svand_b_z(all, all, svwhilelt_b##bits_##_u64(at, total)); \
				running = svmla_##suffix_##_m(mask, running, svld1_##suffix_(mask, left + at), svld1_##suffix_(mask, right + at)); \
			} \
			svst1_##suffix_(all, sums, running); \
		} \
		else \
		{ \
			svbool_t all = svptrue_b##bits_(); \
			for (at = 0; at < total; at += lanes) \
			{ \
				svbool_t mask = svwhilelt_b##bits_##_u64(at, total); \
				type_* part = sums + (at & (sums_ - 1)); \
				svst1_##suffix_(all, part, svmla_##suffix_##_m(mask, svld1_##suffix_(all, part), svld1_##suffix_(mask, left + at), svld1_##suffix_(mask, right + at))); \
			} \
		} \
		for (step = 1; step < sums_; step *= 2) \
		{ \
			for (i = 0; i < sums_; i += 2 * step) sums[i] += sums[i + step]; \
		} \
		*result = sums[0]; \
	}
IL2X_SME_DOT_FLOAT(il2x_sme_dot_f32, float, svfloat32_t, 32, f32, svcntw, 16)
IL2X_SME_DOT_FLOAT(il2x_sme_dot_f64, double, svfloat64_t, 64, f64, svcntd, 8)

/*
 * The dot product of bytes, as a 64 bit number: SME2 adds the products of four vectors at once to four
 * lines of the ZA array, four products for each element of 32 bits. Such an element holds 8192 rounds of
 * them, so the lines are added up and cleared in time.
 */
#define IL2X_SME_DOT_BYTES(name_, type_, result_, vector_, suffix_, sum_) \
	IL2X_SME_OPERATION result_ name_(const type_* left, const type_* right, int64_t length) \
	{ \
		uint64_t total = (uint64_t)length, at = 0, step = svcntb() * 4; \
		uint32_t rounds = 0; \
		result_ result = 0; \
		svzero_za(); \
		while (at < total) \
		{ \
			svcount_t mask = svwhilelt_c8_u64(at, total, 4); \
			svdot_za32_##suffix_##_vg1x4(0, svld1_##suffix_##_x4(mask, left + at), svld1_##suffix_##_x4(mask, right + at)); \
			at += step; \
			if (++rounds == 8192 || at >= total) \
			{ \
				vector_ lines = svread_za32_##sum_##_vg1x4(0); \
				svbool_t all = svptrue_b32(); \
				result += (result_)svaddv_##sum_(all, svget4_##sum_(lines, 0)) + (result_)svaddv_##sum_(all, svget4_##sum_(lines, 1)) \
					+ (result_)svaddv_##sum_(all, svget4_##sum_(lines, 2)) + (result_)svaddv_##sum_(all, svget4_##sum_(lines, 3)); \
				svzero_za(); \
				rounds = 0; \
			} \
		} \
		return result; \
	}
IL2X_SME_DOT_BYTES(il2x_sme_dot_s8, int8_t, int64_t, svint32x4_t, s8, s32)
IL2X_SME_DOT_BYTES(il2x_sme_dot_u8, uint8_t, uint64_t, svuint32x4_t, u8, u32)

/* The dot product of 16 bit numbers, as a 64 bit number: four products for each element of 64 bits (SDOT, UDOT). */
#define IL2X_SME_DOT_WORDS(name_, type_, result_, vector_, suffix_, sum_) \
	IL2X_SME_STREAMING result_ name_(const type_* left, const type_* right, int64_t length) \
	{ \
		uint64_t total = (uint64_t)length, at, step = svcnth(); \
		vector_ running = svdup_##sum_(0); \
		for (at = 0; at < total; at += step) \
		{ \
			svbool_t mask = svwhilelt_b16_u64(at, total); \
			running = svdot_##sum_(running, svld1_##suffix_(mask, left + at), svld1_##suffix_(mask, right + at)); \
		} \
		return (result_)svaddv_##sum_(svptrue_b64(), running); \
	}
IL2X_SME_DOT_WORDS(il2x_sme_dot_s16, int16_t, int64_t, svint64_t, s16, s64)
IL2X_SME_DOT_WORDS(il2x_sme_dot_u16, uint16_t, uint64_t, svuint64_t, u16, u64)
#endif

/*
 * SVE: the functions of System.Runtime.Intrinsics.Arm.Sve (--simd-extension sve).
 *
 * The vectors of that class are Vector<T>, which has 128 bits on ARM and is the struct of Vector128<T>, so a
 * function here takes and returns the vector types of NEON and makes vectors of SVE of them inside. That is
 * a cast, and no instruction, when the compiler knows that a register of SVE has 128 bits: the program is
 * compiled with -msve-vector-bits=128, and when it starts it asks the system for that width
 * (il2x_require_sve_width in il2x_runtime.c). Clang 15 goes through memory for the cast all the same;
 * Clang 22 and GCC 12 do not.
 *
 * A mask is a vector, as in .NET: an element with any bit set counts as true, also for float and double
 * (the bits are compared, so -0.0 and NaN are true), and a function that returns a mask sets all bits of
 * its true elements. The instructions take masks in predicate registers, so each mask is compared with
 * zero on its way in (il2x_sve_mask_*) and written out as a vector on its way back (il2x_sve_unmask_*).
 * The way back is a select between -1 and 0 and not svdup_z, which is the same vector: LLVM 22 takes the
 * select for the sign extension of the predicate and drops the comparison that follows it, so a mask one
 * method returns and the next one takes stays in its predicate register (the sum of the positive ints of
 * an array, with a mask for the tail: 417 -> 193 ps for each element on a Cortex-A720, which is what the
 * NEON loop takes). GCC 12 and LLVM 15 keep both instructions with either form.
 *
 * One function for each element type, under the name of the instruction: il2x_sve_<name>_<type>. The lists
 * below name the types an instruction has, and each kind of function is one macro.
 */
#if defined(IL2X_SIMD_ARM64) && defined(__ARM_FEATURE_SVE) && defined(IL2X_GNU_EXTENSIONS)
#if !defined(__ARM_FEATURE_SVE_BITS) || __ARM_FEATURE_SVE_BITS != 128
#error "IL2X: a program with the SIMD extension sve is compiled for SVE registers of 128 bits (-msve-vector-bits=128)."
#endif
#include <arm_sve.h>

/* an element type: its vector of NEON, its vector of SVE with the width fixed, and the conversions */
#define IL2X_SVE_TYPE(s, SCALAR, NEON, SVE, bits, u) \
	typedef SCALAR il2x_sve_scalar_##s; \
	typedef NEON il2x_sve_neon_##s; \
	typedef SVE il2x_sve_fixed_##s __attribute__((arm_sve_vector_bits(128))); \
	IL2X_SIMD_INLINE il2x_sve_fixed_##s il2x_sve_in_##s(NEON value) { return (il2x_sve_fixed_##s)value; } \
	IL2X_SIMD_INLINE NEON il2x_sve_out_##s(il2x_sve_fixed_##s value) { return (NEON)value; } \
	IL2X_SIMD_INLINE svbool_t il2x_sve_mask_##s(NEON mask) { return svcmpne_n_##u(svptrue_b##bits(), svreinterpret_##u##_##s(il2x_sve_in_##s(mask)), 0); } \
	IL2X_SIMD_INLINE NEON il2x_sve_unmask_##s(svbool_t mask) { return il2x_sve_out_##s(svreinterpret_##s##_##u(svsel_##u(mask, svdup_n_##u(-1), svdup_n_##u(0)))); } \
	IL2X_SIMD_INLINE NEON il2x_sve_first_##s(SCALAR value) { return vsetq_lane_##s(value, vdupq_n_##s(0), 0); }

IL2X_SVE_TYPE(s8, int8_t, int8x16_t, svint8_t, 8, u8)
IL2X_SVE_TYPE(u8, uint8_t, uint8x16_t, svuint8_t, 8, u8)
IL2X_SVE_TYPE(s16, int16_t, int16x8_t, svint16_t, 16, u16)
IL2X_SVE_TYPE(u16, uint16_t, uint16x8_t, svuint16_t, 16, u16)
IL2X_SVE_TYPE(s32, int32_t, int32x4_t, svint32_t, 32, u32)
IL2X_SVE_TYPE(u32, uint32_t, uint32x4_t, svuint32_t, 32, u32)
IL2X_SVE_TYPE(s64, int64_t, int64x2_t, svint64_t, 64, u64)
IL2X_SVE_TYPE(u64, uint64_t, uint64x2_t, svuint64_t, 64, u64)
IL2X_SVE_TYPE(f32, float32_t, float32x4_t, svfloat32_t, 32, u32)
IL2X_SVE_TYPE(f64, float64_t, float64x2_t, svfloat64_t, 64, u64)

/* the lists of types: X(name, instruction, type, bits of an element, unsigned type of that size) */
#define IL2X_SVE_SIGNED_NARROW(X, name, op) X(name, op, s8, 8, u8) X(name, op, s16, 16, u16) X(name, op, s32, 32, u32)
#define IL2X_SVE_UNSIGNED_NARROW(X, name, op) X(name, op, u8, 8, u8) X(name, op, u16, 16, u16) X(name, op, u32, 32, u32)
#define IL2X_SVE_SIGNED(X, name, op) IL2X_SVE_SIGNED_NARROW(X, name, op) X(name, op, s64, 64, u64)
#define IL2X_SVE_UNSIGNED(X, name, op) IL2X_SVE_UNSIGNED_NARROW(X, name, op) X(name, op, u64, 64, u64)
#define IL2X_SVE_FLOAT(X, name, op) X(name, op, f32, 32, u32) X(name, op, f64, 64, u64)
#define IL2X_SVE_INT(X, name, op) IL2X_SVE_SIGNED(X, name, op) IL2X_SVE_UNSIGNED(X, name, op)
#define IL2X_SVE_ALL(X, name, op) IL2X_SVE_INT(X, name, op) IL2X_SVE_FLOAT(X, name, op)
/* the types with elements of 32 and 64 bits */
#define IL2X_SVE_WIDE(X, name, op) X(name, op, s32, 32, u32) X(name, op, u32, 32, u32) X(name, op, s64, 64, u64) X(name, op, u64, 64, u64) IL2X_SVE_FLOAT(X, name, op)

/* the kinds of functions; an instruction that has no mask in .NET runs on all elements */
#define IL2X_SVE_UNARY(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s(il2x_sve_neon_##s value) { return il2x_sve_out_##s(op##_##s##_x(svptrue_b##bits(), il2x_sve_in_##s(value))); }
#define IL2X_SVE_BINARY(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s(il2x_sve_neon_##s left, il2x_sve_neon_##s right) { return il2x_sve_out_##s(op##_##s##_x(svptrue_b##bits(), il2x_sve_in_##s(left), il2x_sve_in_##s(right))); }
/* an instruction without a mask of its own */
#define IL2X_SVE_BINARY_PLAIN(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s(il2x_sve_neon_##s left, il2x_sve_neon_##s right) { return il2x_sve_out_##s(op##_##s(il2x_sve_in_##s(left), il2x_sve_in_##s(right))); }
#define IL2X_SVE_TERNARY(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s(il2x_sve_neon_##s first, il2x_sve_neon_##s left, il2x_sve_neon_##s right) { return il2x_sve_out_##s(op##_##s##_x(svptrue_b##bits(), il2x_sve_in_##s(first), il2x_sve_in_##s(left), il2x_sve_in_##s(right))); }
#define IL2X_SVE_COMPARE(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s(il2x_sve_neon_##s left, il2x_sve_neon_##s right) { return il2x_sve_unmask_##s(op##_##s(svptrue_b##bits(), il2x_sve_in_##s(left), il2x_sve_in_##s(right))); }
/* each element against the element of 64 bits it lies in */
#define IL2X_SVE_COMPARE_SIGNED_64(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_wide_##s(il2x_sve_neon_##s left, int64x2_t right) { return il2x_sve_unmask_##s(op##_wide_##s(svptrue_b##bits(), il2x_sve_in_##s(left), il2x_sve_in_s64(right))); }
#define IL2X_SVE_COMPARE_UNSIGNED_64(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_wide_##s(il2x_sve_neon_##s left, uint64x2_t right) { return il2x_sve_unmask_##s(op##_wide_##s(svptrue_b##bits(), il2x_sve_in_##s(left), il2x_sve_in_u64(right))); }
/* the counts of a shift are unsigned numbers of the size of the elements, or of 64 bits */
#define IL2X_SVE_SHIFT(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s(il2x_sve_neon_##s left, il2x_sve_neon_##u right) { return il2x_sve_out_##s(op##_##s##_x(svptrue_b##bits(), il2x_sve_in_##s(left), il2x_sve_in_##u(right))); }
#define IL2X_SVE_SHIFT_64(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_wide_##s(il2x_sve_neon_##s left, uint64x2_t right) { return il2x_sve_out_##s(op##_wide_##s##_x(svptrue_b##bits(), il2x_sve_in_##s(left), il2x_sve_in_u64(right))); }
#define IL2X_SVE_SELECT(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s(il2x_sve_neon_##s mask, il2x_sve_neon_##s left, il2x_sve_neon_##s right) { return il2x_sve_out_##s(op##_##s(il2x_sve_mask_##s(mask), il2x_sve_in_##s(left), il2x_sve_in_##s(right))); }
#define IL2X_SVE_MASKED(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s(il2x_sve_neon_##s mask, il2x_sve_neon_##s value) { return il2x_sve_out_##s(op##_##s(il2x_sve_mask_##s(mask), il2x_sve_in_##s(value))); }
/* two masks to a number */
#define IL2X_SVE_COUNT(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_u64 il2x_sve_##name##_##s(il2x_sve_neon_##s mask, il2x_sve_neon_##s from) { return op##_b##bits(il2x_sve_mask_##s(mask), il2x_sve_mask_##s(from)); }
#define IL2X_SVE_TEST(name, op, s, bits, u) \
	IL2X_SIMD_INLINE int il2x_sve_##name##_##s(il2x_sve_neon_##s mask, il2x_sve_neon_##s from) { return op(il2x_sve_mask_##s(mask), il2x_sve_mask_##s(from)) ? 1 : 0; }
/* memory: an element whose mask is false is not read (it is 0 in the result) and not written */
#define IL2X_SVE_LOAD(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s(il2x_sve_neon_##s mask, const void* address) { return il2x_sve_out_##s(op##_##s(il2x_sve_mask_##s(mask), (const il2x_sve_scalar_##s*)address)); }
#define IL2X_SVE_STORE(name, op, s, bits, u) \
	IL2X_SIMD_INLINE void il2x_sve_##name##_##s(il2x_sve_neon_##s mask, void* address, il2x_sve_neon_##s data) { op##_##s(il2x_sve_mask_##s(mask), (il2x_sve_scalar_##s*)address, il2x_sve_in_##s(data)); }
/* all elements to one number, which is the first element of the result; the others are 0 */
#define IL2X_SVE_ACROSS(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s(il2x_sve_neon_##s value) { return il2x_sve_first_##s(op##_##s(svptrue_b##bits(), il2x_sve_in_##s(value))); }
#define IL2X_SVE_ACROSS_SIGNED_64(name, op, s, bits, u) \
	IL2X_SIMD_INLINE int64x2_t il2x_sve_##name##_##s(il2x_sve_neon_##s value) { return il2x_sve_first_s64(op##_##s(svptrue_b##bits(), il2x_sve_in_##s(value))); }
#define IL2X_SVE_ACROSS_UNSIGNED_64(name, op, s, bits, u) \
	IL2X_SIMD_INLINE uint64x2_t il2x_sve_##name##_##s(il2x_sve_neon_##s value) { return il2x_sve_first_u64(op##_##s(svptrue_b##bits(), il2x_sve_in_##s(value))); }
/* the elements added one after the other, in their order, to the first element of 'initial' */
#define IL2X_SVE_ACROSS_IN_ORDER(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s(il2x_sve_neon_##s initial, il2x_sve_neon_##s value) { return il2x_sve_first_##s(op##_##s(svptrue_b##bits(), vgetq_lane_##s(initial, 0), il2x_sve_in_##s(value))); }
/* a mask of the elements for which a counter that starts at 'left' is below 'right' (or not above it) */
#define IL2X_SVE_WHILE(name, op, s, bits, u) \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s##_s32(il2x_i32 left, il2x_i32 right) { return il2x_sve_unmask_##s(op##_b##bits##_s32(left, right)); } \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s##_u32(il2x_u32 left, il2x_u32 right) { return il2x_sve_unmask_##s(op##_b##bits##_u32(left, right)); } \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s##_s64(il2x_i64 left, il2x_i64 right) { return il2x_sve_unmask_##s(op##_b##bits##_s64(left, right)); } \
	IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_sve_##name##_##s##_u64(il2x_u64 left, il2x_u64 right) { return il2x_sve_unmask_##s(op##_b##bits##_u64(left, right)); }

/* arithmetic */
IL2X_SVE_SIGNED(IL2X_SVE_UNARY, abs, svabs) IL2X_SVE_FLOAT(IL2X_SVE_UNARY, abs, svabs)
IL2X_SVE_SIGNED(IL2X_SVE_UNARY, neg, svneg) IL2X_SVE_FLOAT(IL2X_SVE_UNARY, neg, svneg)
IL2X_SVE_FLOAT(IL2X_SVE_UNARY, sqrt, svsqrt)
IL2X_SVE_ALL(IL2X_SVE_BINARY, add, svadd)
IL2X_SVE_ALL(IL2X_SVE_BINARY, sub, svsub)
IL2X_SVE_ALL(IL2X_SVE_BINARY, mul, svmul)
IL2X_SVE_FLOAT(IL2X_SVE_BINARY, div, svdiv)
IL2X_SVE_ALL(IL2X_SVE_BINARY, min, svmin)
IL2X_SVE_ALL(IL2X_SVE_BINARY, max, svmax)
IL2X_SVE_FLOAT(IL2X_SVE_BINARY, minnm, svminnm)
IL2X_SVE_FLOAT(IL2X_SVE_BINARY, maxnm, svmaxnm)
IL2X_SVE_ALL(IL2X_SVE_BINARY, abd, svabd)
IL2X_SVE_INT(IL2X_SVE_BINARY_PLAIN, qadd, svqadd)
IL2X_SVE_INT(IL2X_SVE_BINARY_PLAIN, qsub, svqsub)
IL2X_SVE_ALL(IL2X_SVE_TERNARY, mla, svmla)
IL2X_SVE_ALL(IL2X_SVE_TERNARY, mls, svmls)

/* bits and shifts */
IL2X_SVE_INT(IL2X_SVE_UNARY, not, svnot)
IL2X_SVE_INT(IL2X_SVE_BINARY, and, svand)
IL2X_SVE_INT(IL2X_SVE_BINARY, orr, svorr)
IL2X_SVE_INT(IL2X_SVE_BINARY, eor, sveor)
IL2X_SVE_INT(IL2X_SVE_BINARY, bic, svbic)
IL2X_SVE_INT(IL2X_SVE_SHIFT, lsl, svlsl)
IL2X_SVE_SIGNED(IL2X_SVE_SHIFT, asr, svasr)
IL2X_SVE_UNSIGNED(IL2X_SVE_SHIFT, lsr, svlsr)
IL2X_SVE_SIGNED_NARROW(IL2X_SVE_SHIFT_64, lsl, svlsl) IL2X_SVE_UNSIGNED_NARROW(IL2X_SVE_SHIFT_64, lsl, svlsl)
IL2X_SVE_SIGNED_NARROW(IL2X_SVE_SHIFT_64, asr, svasr)
IL2X_SVE_UNSIGNED_NARROW(IL2X_SVE_SHIFT_64, lsr, svlsr)

/* comparisons, which return masks */
IL2X_SVE_ALL(IL2X_SVE_COMPARE, cmpeq, svcmpeq)
IL2X_SVE_ALL(IL2X_SVE_COMPARE, cmpne, svcmpne)
IL2X_SVE_ALL(IL2X_SVE_COMPARE, cmpgt, svcmpgt)
IL2X_SVE_ALL(IL2X_SVE_COMPARE, cmpge, svcmpge)
IL2X_SVE_ALL(IL2X_SVE_COMPARE, cmplt, svcmplt)
IL2X_SVE_ALL(IL2X_SVE_COMPARE, cmple, svcmple)
IL2X_SVE_FLOAT(IL2X_SVE_COMPARE, cmpuo, svcmpuo)
IL2X_SVE_SIGNED_NARROW(IL2X_SVE_COMPARE_SIGNED_64, cmpeq, svcmpeq)
IL2X_SVE_SIGNED_NARROW(IL2X_SVE_COMPARE_SIGNED_64, cmpne, svcmpne)
IL2X_SVE_SIGNED_NARROW(IL2X_SVE_COMPARE_SIGNED_64, cmpgt, svcmpgt) IL2X_SVE_UNSIGNED_NARROW(IL2X_SVE_COMPARE_UNSIGNED_64, cmpgt, svcmpgt)
IL2X_SVE_SIGNED_NARROW(IL2X_SVE_COMPARE_SIGNED_64, cmpge, svcmpge) IL2X_SVE_UNSIGNED_NARROW(IL2X_SVE_COMPARE_UNSIGNED_64, cmpge, svcmpge)
IL2X_SVE_SIGNED_NARROW(IL2X_SVE_COMPARE_SIGNED_64, cmplt, svcmplt) IL2X_SVE_UNSIGNED_NARROW(IL2X_SVE_COMPARE_UNSIGNED_64, cmplt, svcmplt)
IL2X_SVE_SIGNED_NARROW(IL2X_SVE_COMPARE_SIGNED_64, cmple, svcmple) IL2X_SVE_UNSIGNED_NARROW(IL2X_SVE_COMPARE_UNSIGNED_64, cmple, svcmple)

/* masks */
IL2X_SVE_ALL(IL2X_SVE_WHILE, whilelt, svwhilelt)
IL2X_SVE_ALL(IL2X_SVE_WHILE, whilele, svwhilele)
IL2X_SVE_ALL(IL2X_SVE_SELECT, sel, svsel)
IL2X_SVE_ALL(IL2X_SVE_COUNT, cntp, svcntp)
IL2X_SVE_ALL(IL2X_SVE_TEST, ptest_any, svptest_any)
IL2X_SVE_ALL(IL2X_SVE_TEST, ptest_first, svptest_first)
IL2X_SVE_ALL(IL2X_SVE_TEST, ptest_last, svptest_last)
IL2X_SVE_WIDE(IL2X_SVE_MASKED, compact, svcompact)

/* memory */
IL2X_SVE_ALL(IL2X_SVE_LOAD, ld1, svld1)
IL2X_SVE_ALL(IL2X_SVE_LOAD, ldnt1, svldnt1)
IL2X_SVE_ALL(IL2X_SVE_STORE, st1, svst1)
IL2X_SVE_ALL(IL2X_SVE_STORE, stnt1, svstnt1)

/* all elements to one number */
IL2X_SVE_SIGNED(IL2X_SVE_ACROSS_SIGNED_64, addv, svaddv) IL2X_SVE_UNSIGNED(IL2X_SVE_ACROSS_UNSIGNED_64, addv, svaddv) IL2X_SVE_FLOAT(IL2X_SVE_ACROSS, addv, svaddv)
IL2X_SVE_ALL(IL2X_SVE_ACROSS, maxv, svmaxv)
IL2X_SVE_ALL(IL2X_SVE_ACROSS, minv, svminv)
IL2X_SVE_FLOAT(IL2X_SVE_ACROSS, maxnmv, svmaxnmv)
IL2X_SVE_FLOAT(IL2X_SVE_ACROSS, minnmv, svminnmv)
IL2X_SVE_INT(IL2X_SVE_ACROSS, andv, svandv)
IL2X_SVE_INT(IL2X_SVE_ACROSS, orv, svorv)
IL2X_SVE_INT(IL2X_SVE_ACROSS, eorv, sveorv)
IL2X_SVE_FLOAT(IL2X_SVE_ACROSS_IN_ORDER, adda, svadda)

/* ---- generated: more of SVE ---- */
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_AbsoluteCompareGreaterThan_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_unmask_f64(svacgt(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_AbsoluteCompareGreaterThan_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_unmask_f32(svacgt(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_AbsoluteCompareGreaterThanOrEqual_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_unmask_f64(svacge(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_AbsoluteCompareGreaterThanOrEqual_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_unmask_f32(svacge(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_AbsoluteCompareLessThan_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_unmask_f64(svaclt(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_AbsoluteCompareLessThan_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_unmask_f32(svaclt(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_AbsoluteCompareLessThanOrEqual_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_unmask_f64(svacle(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_AbsoluteCompareLessThanOrEqual_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_unmask_f32(svacle(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_AddRotateComplex_f64_f64_nu8_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_f64(svcadd_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 90)); default: return il2x_sve_out_f64(svcadd_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_AddRotateComplex_f32_f32_nu8_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_f32(svcadd_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 90)); default: return il2x_sve_out_f32(svcadd_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_BooleanNot_u8_ru8(il2x_sve_neon_u8 a0) { return il2x_sve_out_u8(svcnot_x(svptrue_b8(), il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_BooleanNot_s32_rs32(il2x_sve_neon_s32 a0) { return il2x_sve_out_s32(svcnot_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_BooleanNot_s64_rs64(il2x_sve_neon_s64 a0) { return il2x_sve_out_s64(svcnot_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_BooleanNot_s8_rs8(il2x_sve_neon_s8 a0) { return il2x_sve_out_s8(svcnot_x(svptrue_b8(), il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_BooleanNot_s16_rs16(il2x_sve_neon_s16 a0) { return il2x_sve_out_s16(svcnot_x(svptrue_b16(), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_BooleanNot_u32_ru32(il2x_sve_neon_u32 a0) { return il2x_sve_out_u32(svcnot_x(svptrue_b32(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_BooleanNot_u64_ru64(il2x_sve_neon_u64 a0) { return il2x_sve_out_u64(svcnot_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_BooleanNot_u16_ru16(il2x_sve_neon_u16 a0) { return il2x_sve_out_u16(svcnot_x(svptrue_b16(), il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_Compute16BitAddresses_u32_s32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_u32(svadrh_index(il2x_sve_in_u32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_Compute16BitAddresses_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svadrh_index(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_Compute16BitAddresses_u64_s64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_u64(svadrh_index(il2x_sve_in_u64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_Compute16BitAddresses_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svadrh_index(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_Compute32BitAddresses_u32_s32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_u32(svadrw_index(il2x_sve_in_u32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_Compute32BitAddresses_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svadrw_index(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_Compute32BitAddresses_u64_s64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_u64(svadrw_index(il2x_sve_in_u64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_Compute32BitAddresses_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svadrw_index(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_Compute64BitAddresses_u32_s32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_u32(svadrd_index(il2x_sve_in_u32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_Compute64BitAddresses_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svadrd_index(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_Compute64BitAddresses_u64_s64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_u64(svadrd_index(il2x_sve_in_u64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_Compute64BitAddresses_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svadrd_index(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_Compute8BitAddresses_u32_s32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_u32(svadrb_offset(il2x_sve_in_u32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_Compute8BitAddresses_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svadrb_offset(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_Compute8BitAddresses_u64_s64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_u64(svadrb_offset(il2x_sve_in_u64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_Compute8BitAddresses_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svadrb_offset(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_ConditionalExtractAfterLastActiveElement_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_first_u8(svclasta(il2x_sve_mask_u8(a0), vgetq_lane_u8(a1, 0), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_u8 il2x_svx_ConditionalExtractAfterLastActiveElement_u8_nu8_u8_rnu8(il2x_sve_neon_u8 a0, il2x_sve_scalar_u8 a1, il2x_sve_neon_u8 a2) { return svclasta(il2x_sve_mask_u8(a0), a1, il2x_sve_in_u8(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ConditionalExtractAfterLastActiveElement_f64_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2) { return il2x_sve_first_f64(svclasta(il2x_sve_mask_f64(a0), vgetq_lane_f64(a1, 0), il2x_sve_in_f64(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_f64 il2x_svx_ConditionalExtractAfterLastActiveElement_f64_nf64_f64_rnf64(il2x_sve_neon_f64 a0, il2x_sve_scalar_f64 a1, il2x_sve_neon_f64 a2) { return svclasta(il2x_sve_mask_f64(a0), a1, il2x_sve_in_f64(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ConditionalExtractAfterLastActiveElement_f32_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2) { return il2x_sve_first_f32(svclasta(il2x_sve_mask_f32(a0), vgetq_lane_f32(a1, 0), il2x_sve_in_f32(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_f32 il2x_svx_ConditionalExtractAfterLastActiveElement_f32_nf32_f32_rnf32(il2x_sve_neon_f32 a0, il2x_sve_scalar_f32 a1, il2x_sve_neon_f32 a2) { return svclasta(il2x_sve_mask_f32(a0), a1, il2x_sve_in_f32(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ConditionalExtractAfterLastActiveElement_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_first_s32(svclasta(il2x_sve_mask_s32(a0), vgetq_lane_s32(a1, 0), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_s32 il2x_svx_ConditionalExtractAfterLastActiveElement_s32_ns32_s32_rns32(il2x_sve_neon_s32 a0, il2x_sve_scalar_s32 a1, il2x_sve_neon_s32 a2) { return svclasta(il2x_sve_mask_s32(a0), a1, il2x_sve_in_s32(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ConditionalExtractAfterLastActiveElement_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_first_s64(svclasta(il2x_sve_mask_s64(a0), vgetq_lane_s64(a1, 0), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_ConditionalExtractAfterLastActiveElement_s64_ns64_s64_rns64(il2x_sve_neon_s64 a0, il2x_sve_scalar_s64 a1, il2x_sve_neon_s64 a2) { return svclasta(il2x_sve_mask_s64(a0), a1, il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ConditionalExtractAfterLastActiveElement_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_first_s8(svclasta(il2x_sve_mask_s8(a0), vgetq_lane_s8(a1, 0), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_s8 il2x_svx_ConditionalExtractAfterLastActiveElement_s8_ns8_s8_rns8(il2x_sve_neon_s8 a0, il2x_sve_scalar_s8 a1, il2x_sve_neon_s8 a2) { return svclasta(il2x_sve_mask_s8(a0), a1, il2x_sve_in_s8(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ConditionalExtractAfterLastActiveElement_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_first_s16(svclasta(il2x_sve_mask_s16(a0), vgetq_lane_s16(a1, 0), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_s16 il2x_svx_ConditionalExtractAfterLastActiveElement_s16_ns16_s16_rns16(il2x_sve_neon_s16 a0, il2x_sve_scalar_s16 a1, il2x_sve_neon_s16 a2) { return svclasta(il2x_sve_mask_s16(a0), a1, il2x_sve_in_s16(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ConditionalExtractAfterLastActiveElement_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_first_u32(svclasta(il2x_sve_mask_u32(a0), vgetq_lane_u32(a1, 0), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_u32 il2x_svx_ConditionalExtractAfterLastActiveElement_u32_nu32_u32_rnu32(il2x_sve_neon_u32 a0, il2x_sve_scalar_u32 a1, il2x_sve_neon_u32 a2) { return svclasta(il2x_sve_mask_u32(a0), a1, il2x_sve_in_u32(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ConditionalExtractAfterLastActiveElement_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_first_u64(svclasta(il2x_sve_mask_u64(a0), vgetq_lane_u64(a1, 0), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_ConditionalExtractAfterLastActiveElement_u64_nu64_u64_rnu64(il2x_sve_neon_u64 a0, il2x_sve_scalar_u64 a1, il2x_sve_neon_u64 a2) { return svclasta(il2x_sve_mask_u64(a0), a1, il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ConditionalExtractAfterLastActiveElement_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_first_u16(svclasta(il2x_sve_mask_u16(a0), vgetq_lane_u16(a1, 0), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_u16 il2x_svx_ConditionalExtractAfterLastActiveElement_u16_nu16_u16_rnu16(il2x_sve_neon_u16 a0, il2x_sve_scalar_u16 a1, il2x_sve_neon_u16 a2) { return svclasta(il2x_sve_mask_u16(a0), a1, il2x_sve_in_u16(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(svclasta(il2x_sve_mask_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_f64_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2) { return il2x_sve_out_f64(svclasta(il2x_sve_mask_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_f32_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2) { return il2x_sve_out_f32(svclasta(il2x_sve_mask_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svclasta(il2x_sve_mask_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svclasta(il2x_sve_mask_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(svclasta(il2x_sve_mask_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(svclasta(il2x_sve_mask_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svclasta(il2x_sve_mask_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svclasta(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(svclasta(il2x_sve_mask_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_ConditionalExtractLastActiveElement_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_first_u8(svclastb(il2x_sve_mask_u8(a0), vgetq_lane_u8(a1, 0), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_u8 il2x_svx_ConditionalExtractLastActiveElement_u8_nu8_u8_rnu8(il2x_sve_neon_u8 a0, il2x_sve_scalar_u8 a1, il2x_sve_neon_u8 a2) { return svclastb(il2x_sve_mask_u8(a0), a1, il2x_sve_in_u8(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ConditionalExtractLastActiveElement_f64_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2) { return il2x_sve_first_f64(svclastb(il2x_sve_mask_f64(a0), vgetq_lane_f64(a1, 0), il2x_sve_in_f64(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_f64 il2x_svx_ConditionalExtractLastActiveElement_f64_nf64_f64_rnf64(il2x_sve_neon_f64 a0, il2x_sve_scalar_f64 a1, il2x_sve_neon_f64 a2) { return svclastb(il2x_sve_mask_f64(a0), a1, il2x_sve_in_f64(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ConditionalExtractLastActiveElement_f32_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2) { return il2x_sve_first_f32(svclastb(il2x_sve_mask_f32(a0), vgetq_lane_f32(a1, 0), il2x_sve_in_f32(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_f32 il2x_svx_ConditionalExtractLastActiveElement_f32_nf32_f32_rnf32(il2x_sve_neon_f32 a0, il2x_sve_scalar_f32 a1, il2x_sve_neon_f32 a2) { return svclastb(il2x_sve_mask_f32(a0), a1, il2x_sve_in_f32(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ConditionalExtractLastActiveElement_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_first_s32(svclastb(il2x_sve_mask_s32(a0), vgetq_lane_s32(a1, 0), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_s32 il2x_svx_ConditionalExtractLastActiveElement_s32_ns32_s32_rns32(il2x_sve_neon_s32 a0, il2x_sve_scalar_s32 a1, il2x_sve_neon_s32 a2) { return svclastb(il2x_sve_mask_s32(a0), a1, il2x_sve_in_s32(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ConditionalExtractLastActiveElement_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_first_s64(svclastb(il2x_sve_mask_s64(a0), vgetq_lane_s64(a1, 0), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_ConditionalExtractLastActiveElement_s64_ns64_s64_rns64(il2x_sve_neon_s64 a0, il2x_sve_scalar_s64 a1, il2x_sve_neon_s64 a2) { return svclastb(il2x_sve_mask_s64(a0), a1, il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ConditionalExtractLastActiveElement_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_first_s8(svclastb(il2x_sve_mask_s8(a0), vgetq_lane_s8(a1, 0), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_s8 il2x_svx_ConditionalExtractLastActiveElement_s8_ns8_s8_rns8(il2x_sve_neon_s8 a0, il2x_sve_scalar_s8 a1, il2x_sve_neon_s8 a2) { return svclastb(il2x_sve_mask_s8(a0), a1, il2x_sve_in_s8(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ConditionalExtractLastActiveElement_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_first_s16(svclastb(il2x_sve_mask_s16(a0), vgetq_lane_s16(a1, 0), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_s16 il2x_svx_ConditionalExtractLastActiveElement_s16_ns16_s16_rns16(il2x_sve_neon_s16 a0, il2x_sve_scalar_s16 a1, il2x_sve_neon_s16 a2) { return svclastb(il2x_sve_mask_s16(a0), a1, il2x_sve_in_s16(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ConditionalExtractLastActiveElement_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_first_u32(svclastb(il2x_sve_mask_u32(a0), vgetq_lane_u32(a1, 0), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_u32 il2x_svx_ConditionalExtractLastActiveElement_u32_nu32_u32_rnu32(il2x_sve_neon_u32 a0, il2x_sve_scalar_u32 a1, il2x_sve_neon_u32 a2) { return svclastb(il2x_sve_mask_u32(a0), a1, il2x_sve_in_u32(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ConditionalExtractLastActiveElement_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_first_u64(svclastb(il2x_sve_mask_u64(a0), vgetq_lane_u64(a1, 0), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_ConditionalExtractLastActiveElement_u64_nu64_u64_rnu64(il2x_sve_neon_u64 a0, il2x_sve_scalar_u64 a1, il2x_sve_neon_u64 a2) { return svclastb(il2x_sve_mask_u64(a0), a1, il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ConditionalExtractLastActiveElement_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_first_u16(svclastb(il2x_sve_mask_u16(a0), vgetq_lane_u16(a1, 0), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_scalar_u16 il2x_svx_ConditionalExtractLastActiveElement_u16_nu16_u16_rnu16(il2x_sve_neon_u16 a0, il2x_sve_scalar_u16 a1, il2x_sve_neon_u16 a2) { return svclastb(il2x_sve_mask_u16(a0), a1, il2x_sve_in_u16(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_ConditionalExtractLastActiveElementAndReplicate_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(svclastb(il2x_sve_mask_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ConditionalExtractLastActiveElementAndReplicate_f64_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2) { return il2x_sve_out_f64(svclastb(il2x_sve_mask_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ConditionalExtractLastActiveElementAndReplicate_f32_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2) { return il2x_sve_out_f32(svclastb(il2x_sve_mask_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ConditionalExtractLastActiveElementAndReplicate_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svclastb(il2x_sve_mask_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ConditionalExtractLastActiveElementAndReplicate_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svclastb(il2x_sve_mask_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ConditionalExtractLastActiveElementAndReplicate_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(svclastb(il2x_sve_mask_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ConditionalExtractLastActiveElementAndReplicate_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(svclastb(il2x_sve_mask_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ConditionalExtractLastActiveElementAndReplicate_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svclastb(il2x_sve_mask_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ConditionalExtractLastActiveElementAndReplicate_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svclastb(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ConditionalExtractLastActiveElementAndReplicate_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(svclastb(il2x_sve_mask_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ConvertToDouble_f32_rf64(il2x_sve_neon_f32 a0) { return il2x_sve_out_f64(svcvt_f64_x(svptrue_b64(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ConvertToDouble_s32_rf64(il2x_sve_neon_s32 a0) { return il2x_sve_out_f64(svcvt_f64_x(svptrue_b64(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ConvertToDouble_s64_rf64(il2x_sve_neon_s64 a0) { return il2x_sve_out_f64(svcvt_f64_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ConvertToDouble_u32_rf64(il2x_sve_neon_u32 a0) { return il2x_sve_out_f64(svcvt_f64_x(svptrue_b64(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ConvertToDouble_u64_rf64(il2x_sve_neon_u64 a0) { return il2x_sve_out_f64(svcvt_f64_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ConvertToInt32_f64_rs32(il2x_sve_neon_f64 a0) { return il2x_sve_out_s32(svcvt_s32_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ConvertToInt32_f32_rs32(il2x_sve_neon_f32 a0) { return il2x_sve_out_s32(svcvt_s32_x(svptrue_b32(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ConvertToInt64_f64_rs64(il2x_sve_neon_f64 a0) { return il2x_sve_out_s64(svcvt_s64_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ConvertToInt64_f32_rs64(il2x_sve_neon_f32 a0) { return il2x_sve_out_s64(svcvt_s64_x(svptrue_b64(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ConvertToSingle_f64_rf32(il2x_sve_neon_f64 a0) { return il2x_sve_out_f32(svcvt_f32_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ConvertToSingle_s32_rf32(il2x_sve_neon_s32 a0) { return il2x_sve_out_f32(svcvt_f32_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ConvertToSingle_s64_rf32(il2x_sve_neon_s64 a0) { return il2x_sve_out_f32(svcvt_f32_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ConvertToSingle_u32_rf32(il2x_sve_neon_u32 a0) { return il2x_sve_out_f32(svcvt_f32_x(svptrue_b32(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ConvertToSingle_u64_rf32(il2x_sve_neon_u64 a0) { return il2x_sve_out_f32(svcvt_f32_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ConvertToUInt32_f64_ru32(il2x_sve_neon_f64 a0) { return il2x_sve_out_u32(svcvt_u32_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ConvertToUInt32_f32_ru32(il2x_sve_neon_f32 a0) { return il2x_sve_out_u32(svcvt_u32_x(svptrue_b32(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ConvertToUInt64_f64_ru64(il2x_sve_neon_f64 a0) { return il2x_sve_out_u64(svcvt_u64_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ConvertToUInt64_f32_ru64(il2x_sve_neon_f32 a0) { return il2x_sve_out_u64(svcvt_u64_x(svptrue_b64(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_CreateBreakAfterMask_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_unmask_u8(svbrka_z(il2x_sve_mask_u8(a0), il2x_sve_mask_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_CreateBreakAfterMask_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_unmask_f64(svbrka_z(il2x_sve_mask_f64(a0), il2x_sve_mask_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_CreateBreakAfterMask_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_unmask_f32(svbrka_z(il2x_sve_mask_f32(a0), il2x_sve_mask_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_CreateBreakAfterMask_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_unmask_s32(svbrka_z(il2x_sve_mask_s32(a0), il2x_sve_mask_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_CreateBreakAfterMask_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_unmask_s64(svbrka_z(il2x_sve_mask_s64(a0), il2x_sve_mask_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_CreateBreakAfterMask_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_unmask_s8(svbrka_z(il2x_sve_mask_s8(a0), il2x_sve_mask_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_CreateBreakAfterMask_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_unmask_s16(svbrka_z(il2x_sve_mask_s16(a0), il2x_sve_mask_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_CreateBreakAfterMask_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_unmask_u32(svbrka_z(il2x_sve_mask_u32(a0), il2x_sve_mask_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_CreateBreakAfterMask_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_unmask_u64(svbrka_z(il2x_sve_mask_u64(a0), il2x_sve_mask_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_CreateBreakAfterMask_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_unmask_u16(svbrka_z(il2x_sve_mask_u16(a0), il2x_sve_mask_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_CreateBreakAfterPropagateMask_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_unmask_u8(svbrkpa_z(il2x_sve_mask_u8(a0), il2x_sve_mask_u8(a1), il2x_sve_mask_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_CreateBreakAfterPropagateMask_f64_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2) { return il2x_sve_unmask_f64(svbrkpa_z(il2x_sve_mask_f64(a0), il2x_sve_mask_f64(a1), il2x_sve_mask_f64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_CreateBreakAfterPropagateMask_f32_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2) { return il2x_sve_unmask_f32(svbrkpa_z(il2x_sve_mask_f32(a0), il2x_sve_mask_f32(a1), il2x_sve_mask_f32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_CreateBreakAfterPropagateMask_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_unmask_s32(svbrkpa_z(il2x_sve_mask_s32(a0), il2x_sve_mask_s32(a1), il2x_sve_mask_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_CreateBreakAfterPropagateMask_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_unmask_s64(svbrkpa_z(il2x_sve_mask_s64(a0), il2x_sve_mask_s64(a1), il2x_sve_mask_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_CreateBreakAfterPropagateMask_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_unmask_s8(svbrkpa_z(il2x_sve_mask_s8(a0), il2x_sve_mask_s8(a1), il2x_sve_mask_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_CreateBreakAfterPropagateMask_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_unmask_s16(svbrkpa_z(il2x_sve_mask_s16(a0), il2x_sve_mask_s16(a1), il2x_sve_mask_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_CreateBreakAfterPropagateMask_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_unmask_u32(svbrkpa_z(il2x_sve_mask_u32(a0), il2x_sve_mask_u32(a1), il2x_sve_mask_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_CreateBreakAfterPropagateMask_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_unmask_u64(svbrkpa_z(il2x_sve_mask_u64(a0), il2x_sve_mask_u64(a1), il2x_sve_mask_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_CreateBreakAfterPropagateMask_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_unmask_u16(svbrkpa_z(il2x_sve_mask_u16(a0), il2x_sve_mask_u16(a1), il2x_sve_mask_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_CreateBreakBeforeMask_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_unmask_u8(svbrkb_z(il2x_sve_mask_u8(a0), il2x_sve_mask_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_CreateBreakBeforeMask_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_unmask_f64(svbrkb_z(il2x_sve_mask_f64(a0), il2x_sve_mask_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_CreateBreakBeforeMask_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_unmask_f32(svbrkb_z(il2x_sve_mask_f32(a0), il2x_sve_mask_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_CreateBreakBeforeMask_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_unmask_s32(svbrkb_z(il2x_sve_mask_s32(a0), il2x_sve_mask_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_CreateBreakBeforeMask_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_unmask_s64(svbrkb_z(il2x_sve_mask_s64(a0), il2x_sve_mask_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_CreateBreakBeforeMask_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_unmask_s8(svbrkb_z(il2x_sve_mask_s8(a0), il2x_sve_mask_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_CreateBreakBeforeMask_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_unmask_s16(svbrkb_z(il2x_sve_mask_s16(a0), il2x_sve_mask_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_CreateBreakBeforeMask_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_unmask_u32(svbrkb_z(il2x_sve_mask_u32(a0), il2x_sve_mask_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_CreateBreakBeforeMask_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_unmask_u64(svbrkb_z(il2x_sve_mask_u64(a0), il2x_sve_mask_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_CreateBreakBeforeMask_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_unmask_u16(svbrkb_z(il2x_sve_mask_u16(a0), il2x_sve_mask_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_CreateBreakBeforePropagateMask_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_unmask_u8(svbrkpb_z(il2x_sve_mask_u8(a0), il2x_sve_mask_u8(a1), il2x_sve_mask_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_CreateBreakBeforePropagateMask_f64_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2) { return il2x_sve_unmask_f64(svbrkpb_z(il2x_sve_mask_f64(a0), il2x_sve_mask_f64(a1), il2x_sve_mask_f64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_CreateBreakBeforePropagateMask_f32_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2) { return il2x_sve_unmask_f32(svbrkpb_z(il2x_sve_mask_f32(a0), il2x_sve_mask_f32(a1), il2x_sve_mask_f32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_CreateBreakBeforePropagateMask_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_unmask_s32(svbrkpb_z(il2x_sve_mask_s32(a0), il2x_sve_mask_s32(a1), il2x_sve_mask_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_CreateBreakBeforePropagateMask_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_unmask_s64(svbrkpb_z(il2x_sve_mask_s64(a0), il2x_sve_mask_s64(a1), il2x_sve_mask_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_CreateBreakBeforePropagateMask_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_unmask_s8(svbrkpb_z(il2x_sve_mask_s8(a0), il2x_sve_mask_s8(a1), il2x_sve_mask_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_CreateBreakBeforePropagateMask_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_unmask_s16(svbrkpb_z(il2x_sve_mask_s16(a0), il2x_sve_mask_s16(a1), il2x_sve_mask_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_CreateBreakBeforePropagateMask_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_unmask_u32(svbrkpb_z(il2x_sve_mask_u32(a0), il2x_sve_mask_u32(a1), il2x_sve_mask_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_CreateBreakBeforePropagateMask_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_unmask_u64(svbrkpb_z(il2x_sve_mask_u64(a0), il2x_sve_mask_u64(a1), il2x_sve_mask_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_CreateBreakBeforePropagateMask_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_unmask_u16(svbrkpb_z(il2x_sve_mask_u16(a0), il2x_sve_mask_u16(a1), il2x_sve_mask_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_CreateBreakPropagateMask_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_unmask_u8(svbrkn_z(svptrue_b8(), il2x_sve_mask_u8(a0), il2x_sve_mask_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_CreateBreakPropagateMask_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_unmask_f64(svbrkn_z(svptrue_b64(), il2x_sve_mask_f64(a0), il2x_sve_mask_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_CreateBreakPropagateMask_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_unmask_f32(svbrkn_z(svptrue_b32(), il2x_sve_mask_f32(a0), il2x_sve_mask_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_CreateBreakPropagateMask_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_unmask_s32(svbrkn_z(svptrue_b32(), il2x_sve_mask_s32(a0), il2x_sve_mask_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_CreateBreakPropagateMask_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_unmask_s64(svbrkn_z(svptrue_b64(), il2x_sve_mask_s64(a0), il2x_sve_mask_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_CreateBreakPropagateMask_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_unmask_s8(svbrkn_z(svptrue_b8(), il2x_sve_mask_s8(a0), il2x_sve_mask_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_CreateBreakPropagateMask_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_unmask_s16(svbrkn_z(svptrue_b16(), il2x_sve_mask_s16(a0), il2x_sve_mask_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_CreateBreakPropagateMask_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_unmask_u32(svbrkn_z(svptrue_b32(), il2x_sve_mask_u32(a0), il2x_sve_mask_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_CreateBreakPropagateMask_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_unmask_u64(svbrkn_z(svptrue_b64(), il2x_sve_mask_u64(a0), il2x_sve_mask_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_CreateBreakPropagateMask_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_unmask_u16(svbrkn_z(svptrue_b16(), il2x_sve_mask_u16(a0), il2x_sve_mask_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_CreateMaskForFirstActiveElement_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_unmask_u8(svpfirst(il2x_sve_mask_u8(a0), il2x_sve_mask_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_CreateMaskForFirstActiveElement_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_unmask_f64(svpfirst(il2x_sve_mask_f64(a0), il2x_sve_mask_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_CreateMaskForFirstActiveElement_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_unmask_f32(svpfirst(il2x_sve_mask_f32(a0), il2x_sve_mask_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_CreateMaskForFirstActiveElement_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_unmask_s32(svpfirst(il2x_sve_mask_s32(a0), il2x_sve_mask_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_CreateMaskForFirstActiveElement_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_unmask_s64(svpfirst(il2x_sve_mask_s64(a0), il2x_sve_mask_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_CreateMaskForFirstActiveElement_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_unmask_s8(svpfirst(il2x_sve_mask_s8(a0), il2x_sve_mask_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_CreateMaskForFirstActiveElement_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_unmask_s16(svpfirst(il2x_sve_mask_s16(a0), il2x_sve_mask_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_CreateMaskForFirstActiveElement_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_unmask_u32(svpfirst(il2x_sve_mask_u32(a0), il2x_sve_mask_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_CreateMaskForFirstActiveElement_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_unmask_u64(svpfirst(il2x_sve_mask_u64(a0), il2x_sve_mask_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_CreateMaskForFirstActiveElement_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_unmask_u16(svpfirst(il2x_sve_mask_u16(a0), il2x_sve_mask_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_CreateMaskForNextActiveElement_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_unmask_u8(svpnext_b8(il2x_sve_mask_u8(a0), il2x_sve_mask_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_CreateMaskForNextActiveElement_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_unmask_u32(svpnext_b32(il2x_sve_mask_u32(a0), il2x_sve_mask_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_CreateMaskForNextActiveElement_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_unmask_u64(svpnext_b64(il2x_sve_mask_u64(a0), il2x_sve_mask_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_CreateMaskForNextActiveElement_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_unmask_u16(svpnext_b16(il2x_sve_mask_u16(a0), il2x_sve_mask_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_DotProduct_s32_s8_s8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s32(svdot(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_DotProduct_s64_s16_s16_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s64(svdot(il2x_sve_in_s64(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_DotProduct_u32_u8_u8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u32(svdot(il2x_sve_in_u32(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_DotProduct_u64_u16_u16_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u64(svdot(il2x_sve_in_u64(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_DotProductBySelectedScalar_s32_s8_s8_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s32(svdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 0)); case 1: return il2x_sve_out_s32(svdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 1)); case 2: return il2x_sve_out_s32(svdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 2)); default: return il2x_sve_out_s32(svdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 3)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_DotProductBySelectedScalar_s64_s16_s16_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s64(svdot_lane(il2x_sve_in_s64(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0)); default: return il2x_sve_out_s64(svdot_lane(il2x_sve_in_s64(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 1)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_DotProductBySelectedScalar_u32_u8_u8_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_u32(svdot_lane(il2x_sve_in_u32(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2), 0)); case 1: return il2x_sve_out_u32(svdot_lane(il2x_sve_in_u32(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2), 1)); case 2: return il2x_sve_out_u32(svdot_lane(il2x_sve_in_u32(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2), 2)); default: return il2x_sve_out_u32(svdot_lane(il2x_sve_in_u32(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2), 3)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_DotProductBySelectedScalar_u64_u16_u16_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_u64(svdot_lane(il2x_sve_in_u64(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 0)); default: return il2x_sve_out_u64(svdot_lane(il2x_sve_in_u64(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 1)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_DuplicateSelectedScalarToVector_u8_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_scalar_u8 a1) { return il2x_sve_out_u8(svdup_lane_u8(il2x_sve_in_u8(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_DuplicateSelectedScalarToVector_f64_nu8_rf64(il2x_sve_neon_f64 a0, il2x_sve_scalar_u8 a1) { return il2x_sve_out_f64(svdup_lane_f64(il2x_sve_in_f64(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_DuplicateSelectedScalarToVector_f32_nu8_rf32(il2x_sve_neon_f32 a0, il2x_sve_scalar_u8 a1) { return il2x_sve_out_f32(svdup_lane_f32(il2x_sve_in_f32(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_DuplicateSelectedScalarToVector_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_scalar_u8 a1) { return il2x_sve_out_s32(svdup_lane_s32(il2x_sve_in_s32(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_DuplicateSelectedScalarToVector_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_scalar_u8 a1) { return il2x_sve_out_s64(svdup_lane_s64(il2x_sve_in_s64(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_DuplicateSelectedScalarToVector_s8_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_scalar_u8 a1) { return il2x_sve_out_s8(svdup_lane_s8(il2x_sve_in_s8(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_DuplicateSelectedScalarToVector_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_scalar_u8 a1) { return il2x_sve_out_s16(svdup_lane_s16(il2x_sve_in_s16(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_DuplicateSelectedScalarToVector_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_scalar_u8 a1) { return il2x_sve_out_u32(svdup_lane_u32(il2x_sve_in_u32(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_DuplicateSelectedScalarToVector_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_scalar_u8 a1) { return il2x_sve_out_u64(svdup_lane_u64(il2x_sve_in_u64(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_DuplicateSelectedScalarToVector_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_scalar_u8 a1) { return il2x_sve_out_u16(svdup_lane_u16(il2x_sve_in_u16(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_ExtractAfterLastActiveElement_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_first_u8(svlasta(il2x_sve_mask_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ExtractAfterLastActiveElement_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_first_f64(svlasta(il2x_sve_mask_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ExtractAfterLastActiveElement_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_first_f32(svlasta(il2x_sve_mask_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ExtractAfterLastActiveElement_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_first_s32(svlasta(il2x_sve_mask_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ExtractAfterLastActiveElement_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_first_s64(svlasta(il2x_sve_mask_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ExtractAfterLastActiveElement_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_first_s8(svlasta(il2x_sve_mask_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ExtractAfterLastActiveElement_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_first_s16(svlasta(il2x_sve_mask_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ExtractAfterLastActiveElement_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_first_u32(svlasta(il2x_sve_mask_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ExtractAfterLastActiveElement_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_first_u64(svlasta(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ExtractAfterLastActiveElement_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_first_u16(svlasta(il2x_sve_mask_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_scalar_u8 il2x_svx_ExtractAfterLastActiveElementScalar_u8_u8_rnu8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return svlasta(il2x_sve_mask_u8(a0), il2x_sve_in_u8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_f64 il2x_svx_ExtractAfterLastActiveElementScalar_f64_f64_rnf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return svlasta(il2x_sve_mask_f64(a0), il2x_sve_in_f64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_f32 il2x_svx_ExtractAfterLastActiveElementScalar_f32_f32_rnf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return svlasta(il2x_sve_mask_f32(a0), il2x_sve_in_f32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s32 il2x_svx_ExtractAfterLastActiveElementScalar_s32_s32_rns32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return svlasta(il2x_sve_mask_s32(a0), il2x_sve_in_s32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_ExtractAfterLastActiveElementScalar_s64_s64_rns64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return svlasta(il2x_sve_mask_s64(a0), il2x_sve_in_s64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s8 il2x_svx_ExtractAfterLastActiveElementScalar_s8_s8_rns8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return svlasta(il2x_sve_mask_s8(a0), il2x_sve_in_s8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s16 il2x_svx_ExtractAfterLastActiveElementScalar_s16_s16_rns16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return svlasta(il2x_sve_mask_s16(a0), il2x_sve_in_s16(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u32 il2x_svx_ExtractAfterLastActiveElementScalar_u32_u32_rnu32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return svlasta(il2x_sve_mask_u32(a0), il2x_sve_in_u32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_ExtractAfterLastActiveElementScalar_u64_u64_rnu64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return svlasta(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u16 il2x_svx_ExtractAfterLastActiveElementScalar_u16_u16_rnu16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return svlasta(il2x_sve_mask_u16(a0), il2x_sve_in_u16(a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_ExtractLastActiveElement_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_first_u8(svlastb(il2x_sve_mask_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ExtractLastActiveElement_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_first_f64(svlastb(il2x_sve_mask_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ExtractLastActiveElement_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_first_f32(svlastb(il2x_sve_mask_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ExtractLastActiveElement_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_first_s32(svlastb(il2x_sve_mask_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ExtractLastActiveElement_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_first_s64(svlastb(il2x_sve_mask_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ExtractLastActiveElement_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_first_s8(svlastb(il2x_sve_mask_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ExtractLastActiveElement_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_first_s16(svlastb(il2x_sve_mask_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ExtractLastActiveElement_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_first_u32(svlastb(il2x_sve_mask_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ExtractLastActiveElement_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_first_u64(svlastb(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ExtractLastActiveElement_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_first_u16(svlastb(il2x_sve_mask_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_scalar_u8 il2x_svx_ExtractLastActiveElementScalar_u8_u8_rnu8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return svlastb(il2x_sve_mask_u8(a0), il2x_sve_in_u8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_f64 il2x_svx_ExtractLastActiveElementScalar_f64_f64_rnf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return svlastb(il2x_sve_mask_f64(a0), il2x_sve_in_f64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_f32 il2x_svx_ExtractLastActiveElementScalar_f32_f32_rnf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return svlastb(il2x_sve_mask_f32(a0), il2x_sve_in_f32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s32 il2x_svx_ExtractLastActiveElementScalar_s32_s32_rns32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return svlastb(il2x_sve_mask_s32(a0), il2x_sve_in_s32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_ExtractLastActiveElementScalar_s64_s64_rns64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return svlastb(il2x_sve_mask_s64(a0), il2x_sve_in_s64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s8 il2x_svx_ExtractLastActiveElementScalar_s8_s8_rns8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return svlastb(il2x_sve_mask_s8(a0), il2x_sve_in_s8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s16 il2x_svx_ExtractLastActiveElementScalar_s16_s16_rns16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return svlastb(il2x_sve_mask_s16(a0), il2x_sve_in_s16(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u32 il2x_svx_ExtractLastActiveElementScalar_u32_u32_rnu32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return svlastb(il2x_sve_mask_u32(a0), il2x_sve_in_u32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_ExtractLastActiveElementScalar_u64_u64_rnu64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return svlastb(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u16 il2x_svx_ExtractLastActiveElementScalar_u16_u16_rnu16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return svlastb(il2x_sve_mask_u16(a0), il2x_sve_in_u16(a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_ExtractVector_u8_u8_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 0)); case 1: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 1)); case 2: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 2)); case 3: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 3)); case 4: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 4)); case 5: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 5)); case 6: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 6)); case 7: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 7)); case 8: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 8)); case 9: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 9)); case 10: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 10)); case 11: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 11)); case 12: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 12)); case 13: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 13)); case 14: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 14)); default: return il2x_sve_out_u8(svext(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 15)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ExtractVector_f64_f64_nu8_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_f64(svext(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 0)); default: return il2x_sve_out_f64(svext(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 1)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ExtractVector_f32_f32_nu8_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_f32(svext(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 0)); case 1: return il2x_sve_out_f32(svext(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 1)); case 2: return il2x_sve_out_f32(svext(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 2)); default: return il2x_sve_out_f32(svext(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 3)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ExtractVector_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s32(svext(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), 0)); case 1: return il2x_sve_out_s32(svext(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), 1)); case 2: return il2x_sve_out_s32(svext(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), 2)); default: return il2x_sve_out_s32(svext(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), 3)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ExtractVector_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s64(svext(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), 0)); default: return il2x_sve_out_s64(svext(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), 1)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ExtractVector_s8_s8_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 0)); case 1: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 1)); case 2: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 2)); case 3: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 3)); case 4: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 4)); case 5: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 5)); case 6: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 6)); case 7: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 7)); case 8: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 8)); case 9: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 9)); case 10: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 10)); case 11: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 11)); case 12: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 12)); case 13: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 13)); case 14: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 14)); default: return il2x_sve_out_s8(svext(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 15)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ExtractVector_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s16(svext(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 0)); case 1: return il2x_sve_out_s16(svext(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 1)); case 2: return il2x_sve_out_s16(svext(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 2)); case 3: return il2x_sve_out_s16(svext(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 3)); case 4: return il2x_sve_out_s16(svext(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 4)); case 5: return il2x_sve_out_s16(svext(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 5)); case 6: return il2x_sve_out_s16(svext(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 6)); default: return il2x_sve_out_s16(svext(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 7)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ExtractVector_u32_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_u32(svext(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), 0)); case 1: return il2x_sve_out_u32(svext(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), 1)); case 2: return il2x_sve_out_u32(svext(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), 2)); default: return il2x_sve_out_u32(svext(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), 3)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ExtractVector_u64_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_u64(svext(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), 0)); default: return il2x_sve_out_u64(svext(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), 1)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ExtractVector_u16_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_u16(svext(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), 0)); case 1: return il2x_sve_out_u16(svext(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), 1)); case 2: return il2x_sve_out_u16(svext(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), 2)); case 3: return il2x_sve_out_u16(svext(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), 3)); case 4: return il2x_sve_out_u16(svext(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), 4)); case 5: return il2x_sve_out_u16(svext(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), 5)); case 6: return il2x_sve_out_u16(svext(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), 6)); default: return il2x_sve_out_u16(svext(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), 7)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_FloatingPointExponentialAccelerator_u32_rf32(il2x_sve_neon_u32 a0) { return il2x_sve_out_f32(svexpa(il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_FloatingPointExponentialAccelerator_u64_rf64(il2x_sve_neon_u64 a0) { return il2x_sve_out_f64(svexpa(il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_FusedMultiplyAddBySelectedScalar_f64_f64_f64_nu8_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_f64(svmla_lane(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2), 0)); default: return il2x_sve_out_f64(svmla_lane(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2), 1)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_FusedMultiplyAddBySelectedScalar_f32_f32_f32_nu8_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_f32(svmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 0)); case 1: return il2x_sve_out_f32(svmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 1)); case 2: return il2x_sve_out_f32(svmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 2)); default: return il2x_sve_out_f32(svmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 3)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_FusedMultiplyAddNegated_f64_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2) { return il2x_sve_out_f64(svnmla_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_FusedMultiplyAddNegated_f32_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2) { return il2x_sve_out_f32(svnmla_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_FusedMultiplySubtractBySelectedScalar_f64_f64_f64_nu8_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_f64(svmls_lane(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2), 0)); default: return il2x_sve_out_f64(svmls_lane(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2), 1)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_FusedMultiplySubtractBySelectedScalar_f32_f32_f32_nu8_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_f32(svmls_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 0)); case 1: return il2x_sve_out_f32(svmls_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 1)); case 2: return il2x_sve_out_f32(svmls_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 2)); default: return il2x_sve_out_f32(svmls_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 3)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_FusedMultiplySubtractNegated_f64_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2) { return il2x_sve_out_f64(svnmls_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_FusedMultiplySubtractNegated_f32_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2) { return il2x_sve_out_f32(svnmls_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2))); }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch16Bit_s16_u64_i_rv(il2x_sve_neon_s16 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { case 0: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PLDL1KEEP); break; case 1: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PLDL1STRM); break; case 2: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PLDL2KEEP); break; case 3: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PLDL2STRM); break; case 4: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PLDL3KEEP); break; case 5: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PLDL3STRM); break; case 8: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PSTL1KEEP); break; case 9: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PSTL1STRM); break; case 10: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PSTL2KEEP); break; case 11: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PSTL2STRM); break; case 12: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PSTL3KEEP); break; case 13: svprfh_gather(il2x_sve_mask_s16(a0), il2x_sve_in_u64(a1), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch16Bit_s16_pv_s32_i_rv(il2x_sve_neon_s16 a0, void* a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { case 0: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1KEEP); break; case 1: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1STRM); break; case 2: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2KEEP); break; case 3: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2STRM); break; case 4: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3KEEP); break; case 5: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3STRM); break; case 8: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1KEEP); break; case 9: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1STRM); break; case 10: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2KEEP); break; case 11: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2STRM); break; case 12: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3KEEP); break; case 13: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch16Bit_s16_pv_s64_i_rv(il2x_sve_neon_s16 a0, void* a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { case 0: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1KEEP); break; case 1: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1STRM); break; case 2: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2KEEP); break; case 3: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2STRM); break; case 4: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3KEEP); break; case 5: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3STRM); break; case 8: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1KEEP); break; case 9: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1STRM); break; case 10: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2KEEP); break; case 11: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2STRM); break; case 12: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3KEEP); break; case 13: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch16Bit_s16_pv_u32_i_rv(il2x_sve_neon_s16 a0, void* a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { case 0: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1KEEP); break; case 1: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1STRM); break; case 2: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2KEEP); break; case 3: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2STRM); break; case 4: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3KEEP); break; case 5: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3STRM); break; case 8: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1KEEP); break; case 9: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1STRM); break; case 10: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2KEEP); break; case 11: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2STRM); break; case 12: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3KEEP); break; case 13: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch16Bit_s16_pv_u64_i_rv(il2x_sve_neon_s16 a0, void* a1, il2x_sve_neon_u64 a2, int a3) { switch (a3) { case 0: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1KEEP); break; case 1: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1STRM); break; case 2: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2KEEP); break; case 3: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2STRM); break; case 4: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3KEEP); break; case 5: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3STRM); break; case 8: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1KEEP); break; case 9: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1STRM); break; case 10: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2KEEP); break; case 11: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2STRM); break; case 12: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3KEEP); break; case 13: svprfh_gather_index(il2x_sve_mask_s16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch16Bit_u16_u64_i_rv(il2x_sve_neon_u16 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { case 0: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PLDL1KEEP); break; case 1: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PLDL1STRM); break; case 2: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PLDL2KEEP); break; case 3: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PLDL2STRM); break; case 4: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PLDL3KEEP); break; case 5: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PLDL3STRM); break; case 8: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PSTL1KEEP); break; case 9: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PSTL1STRM); break; case 10: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PSTL2KEEP); break; case 11: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PSTL2STRM); break; case 12: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PSTL3KEEP); break; case 13: svprfh_gather(il2x_sve_mask_u16(a0), il2x_sve_in_u64(a1), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch16Bit_u16_pv_s32_i_rv(il2x_sve_neon_u16 a0, void* a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { case 0: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1KEEP); break; case 1: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1STRM); break; case 2: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2KEEP); break; case 3: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2STRM); break; case 4: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3KEEP); break; case 5: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3STRM); break; case 8: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1KEEP); break; case 9: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1STRM); break; case 10: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2KEEP); break; case 11: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2STRM); break; case 12: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3KEEP); break; case 13: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch16Bit_u16_pv_s64_i_rv(il2x_sve_neon_u16 a0, void* a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { case 0: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1KEEP); break; case 1: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1STRM); break; case 2: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2KEEP); break; case 3: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2STRM); break; case 4: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3KEEP); break; case 5: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3STRM); break; case 8: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1KEEP); break; case 9: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1STRM); break; case 10: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2KEEP); break; case 11: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2STRM); break; case 12: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3KEEP); break; case 13: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch16Bit_u16_pv_u32_i_rv(il2x_sve_neon_u16 a0, void* a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { case 0: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1KEEP); break; case 1: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1STRM); break; case 2: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2KEEP); break; case 3: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2STRM); break; case 4: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3KEEP); break; case 5: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3STRM); break; case 8: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1KEEP); break; case 9: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1STRM); break; case 10: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2KEEP); break; case 11: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2STRM); break; case 12: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3KEEP); break; case 13: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch16Bit_u16_pv_u64_i_rv(il2x_sve_neon_u16 a0, void* a1, il2x_sve_neon_u64 a2, int a3) { switch (a3) { case 0: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1KEEP); break; case 1: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1STRM); break; case 2: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2KEEP); break; case 3: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2STRM); break; case 4: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3KEEP); break; case 5: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3STRM); break; case 8: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1KEEP); break; case 9: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1STRM); break; case 10: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2KEEP); break; case 11: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2STRM); break; case 12: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3KEEP); break; case 13: svprfh_gather_index(il2x_sve_mask_u16(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch32Bit_s32_u64_i_rv(il2x_sve_neon_s32 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { case 0: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PLDL1KEEP); break; case 1: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PLDL1STRM); break; case 2: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PLDL2KEEP); break; case 3: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PLDL2STRM); break; case 4: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PLDL3KEEP); break; case 5: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PLDL3STRM); break; case 8: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PSTL1KEEP); break; case 9: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PSTL1STRM); break; case 10: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PSTL2KEEP); break; case 11: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PSTL2STRM); break; case 12: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PSTL3KEEP); break; case 13: svprfw_gather(il2x_sve_mask_s32(a0), il2x_sve_in_u64(a1), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch32Bit_s32_pv_s32_i_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { case 0: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1KEEP); break; case 1: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1STRM); break; case 2: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2KEEP); break; case 3: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2STRM); break; case 4: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3KEEP); break; case 5: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3STRM); break; case 8: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1KEEP); break; case 9: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1STRM); break; case 10: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2KEEP); break; case 11: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2STRM); break; case 12: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3KEEP); break; case 13: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch32Bit_s32_pv_s64_i_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { case 0: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1KEEP); break; case 1: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1STRM); break; case 2: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2KEEP); break; case 3: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2STRM); break; case 4: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3KEEP); break; case 5: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3STRM); break; case 8: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1KEEP); break; case 9: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1STRM); break; case 10: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2KEEP); break; case 11: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2STRM); break; case 12: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3KEEP); break; case 13: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch32Bit_s32_pv_u32_i_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { case 0: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1KEEP); break; case 1: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1STRM); break; case 2: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2KEEP); break; case 3: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2STRM); break; case 4: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3KEEP); break; case 5: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3STRM); break; case 8: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1KEEP); break; case 9: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1STRM); break; case 10: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2KEEP); break; case 11: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2STRM); break; case 12: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3KEEP); break; case 13: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch32Bit_s32_pv_u64_i_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u64 a2, int a3) { switch (a3) { case 0: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1KEEP); break; case 1: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1STRM); break; case 2: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2KEEP); break; case 3: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2STRM); break; case 4: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3KEEP); break; case 5: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3STRM); break; case 8: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1KEEP); break; case 9: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1STRM); break; case 10: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2KEEP); break; case 11: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2STRM); break; case 12: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3KEEP); break; case 13: svprfw_gather_index(il2x_sve_mask_s32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch32Bit_u32_u64_i_rv(il2x_sve_neon_u32 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { case 0: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PLDL1KEEP); break; case 1: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PLDL1STRM); break; case 2: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PLDL2KEEP); break; case 3: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PLDL2STRM); break; case 4: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PLDL3KEEP); break; case 5: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PLDL3STRM); break; case 8: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PSTL1KEEP); break; case 9: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PSTL1STRM); break; case 10: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PSTL2KEEP); break; case 11: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PSTL2STRM); break; case 12: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PSTL3KEEP); break; case 13: svprfw_gather(il2x_sve_mask_u32(a0), il2x_sve_in_u64(a1), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch32Bit_u32_pv_s32_i_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { case 0: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1KEEP); break; case 1: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1STRM); break; case 2: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2KEEP); break; case 3: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2STRM); break; case 4: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3KEEP); break; case 5: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3STRM); break; case 8: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1KEEP); break; case 9: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1STRM); break; case 10: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2KEEP); break; case 11: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2STRM); break; case 12: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3KEEP); break; case 13: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch32Bit_u32_pv_s64_i_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { case 0: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1KEEP); break; case 1: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1STRM); break; case 2: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2KEEP); break; case 3: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2STRM); break; case 4: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3KEEP); break; case 5: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3STRM); break; case 8: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1KEEP); break; case 9: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1STRM); break; case 10: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2KEEP); break; case 11: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2STRM); break; case 12: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3KEEP); break; case 13: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch32Bit_u32_pv_u32_i_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { case 0: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1KEEP); break; case 1: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1STRM); break; case 2: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2KEEP); break; case 3: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2STRM); break; case 4: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3KEEP); break; case 5: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3STRM); break; case 8: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1KEEP); break; case 9: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1STRM); break; case 10: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2KEEP); break; case 11: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2STRM); break; case 12: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3KEEP); break; case 13: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch32Bit_u32_pv_u64_i_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u64 a2, int a3) { switch (a3) { case 0: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1KEEP); break; case 1: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1STRM); break; case 2: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2KEEP); break; case 3: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2STRM); break; case 4: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3KEEP); break; case 5: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3STRM); break; case 8: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1KEEP); break; case 9: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1STRM); break; case 10: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2KEEP); break; case 11: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2STRM); break; case 12: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3KEEP); break; case 13: svprfw_gather_index(il2x_sve_mask_u32(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch64Bit_s64_u64_i_rv(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { case 0: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PLDL1KEEP); break; case 1: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PLDL1STRM); break; case 2: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PLDL2KEEP); break; case 3: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PLDL2STRM); break; case 4: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PLDL3KEEP); break; case 5: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PLDL3STRM); break; case 8: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PSTL1KEEP); break; case 9: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PSTL1STRM); break; case 10: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PSTL2KEEP); break; case 11: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PSTL2STRM); break; case 12: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PSTL3KEEP); break; case 13: svprfd_gather(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch64Bit_s64_pv_s32_i_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { case 0: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1KEEP); break; case 1: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1STRM); break; case 2: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2KEEP); break; case 3: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2STRM); break; case 4: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3KEEP); break; case 5: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3STRM); break; case 8: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1KEEP); break; case 9: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1STRM); break; case 10: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2KEEP); break; case 11: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2STRM); break; case 12: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3KEEP); break; case 13: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch64Bit_s64_pv_s64_i_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { case 0: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1KEEP); break; case 1: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1STRM); break; case 2: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2KEEP); break; case 3: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2STRM); break; case 4: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3KEEP); break; case 5: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3STRM); break; case 8: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1KEEP); break; case 9: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1STRM); break; case 10: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2KEEP); break; case 11: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2STRM); break; case 12: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3KEEP); break; case 13: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch64Bit_s64_pv_u32_i_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { case 0: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1KEEP); break; case 1: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1STRM); break; case 2: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2KEEP); break; case 3: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2STRM); break; case 4: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3KEEP); break; case 5: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3STRM); break; case 8: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1KEEP); break; case 9: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1STRM); break; case 10: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2KEEP); break; case 11: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2STRM); break; case 12: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3KEEP); break; case 13: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch64Bit_s64_pv_u64_i_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, int a3) { switch (a3) { case 0: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1KEEP); break; case 1: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1STRM); break; case 2: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2KEEP); break; case 3: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2STRM); break; case 4: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3KEEP); break; case 5: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3STRM); break; case 8: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1KEEP); break; case 9: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1STRM); break; case 10: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2KEEP); break; case 11: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2STRM); break; case 12: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3KEEP); break; case 13: svprfd_gather_index(il2x_sve_mask_s64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch64Bit_u64_u64_i_rv(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { case 0: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PLDL1KEEP); break; case 1: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PLDL1STRM); break; case 2: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PLDL2KEEP); break; case 3: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PLDL2STRM); break; case 4: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PLDL3KEEP); break; case 5: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PLDL3STRM); break; case 8: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PSTL1KEEP); break; case 9: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PSTL1STRM); break; case 10: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PSTL2KEEP); break; case 11: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PSTL2STRM); break; case 12: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PSTL3KEEP); break; case 13: svprfd_gather(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch64Bit_u64_pv_s32_i_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { case 0: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1KEEP); break; case 1: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1STRM); break; case 2: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2KEEP); break; case 3: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2STRM); break; case 4: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3KEEP); break; case 5: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3STRM); break; case 8: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1KEEP); break; case 9: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1STRM); break; case 10: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2KEEP); break; case 11: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2STRM); break; case 12: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3KEEP); break; case 13: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch64Bit_u64_pv_s64_i_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { case 0: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1KEEP); break; case 1: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1STRM); break; case 2: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2KEEP); break; case 3: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2STRM); break; case 4: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3KEEP); break; case 5: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3STRM); break; case 8: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1KEEP); break; case 9: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1STRM); break; case 10: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2KEEP); break; case 11: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2STRM); break; case 12: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3KEEP); break; case 13: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch64Bit_u64_pv_u32_i_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { case 0: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1KEEP); break; case 1: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1STRM); break; case 2: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2KEEP); break; case 3: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2STRM); break; case 4: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3KEEP); break; case 5: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3STRM); break; case 8: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1KEEP); break; case 9: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1STRM); break; case 10: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2KEEP); break; case 11: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2STRM); break; case 12: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3KEEP); break; case 13: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch64Bit_u64_pv_u64_i_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, int a3) { switch (a3) { case 0: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1KEEP); break; case 1: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1STRM); break; case 2: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2KEEP); break; case 3: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2STRM); break; case 4: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3KEEP); break; case 5: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3STRM); break; case 8: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1KEEP); break; case 9: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1STRM); break; case 10: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2KEEP); break; case 11: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2STRM); break; case 12: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3KEEP); break; case 13: svprfd_gather_index(il2x_sve_mask_u64(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch8Bit_u8_u64_i_rv(il2x_sve_neon_u8 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { case 0: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PLDL1KEEP); break; case 1: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PLDL1STRM); break; case 2: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PLDL2KEEP); break; case 3: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PLDL2STRM); break; case 4: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PLDL3KEEP); break; case 5: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PLDL3STRM); break; case 8: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PSTL1KEEP); break; case 9: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PSTL1STRM); break; case 10: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PSTL2KEEP); break; case 11: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PSTL2STRM); break; case 12: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PSTL3KEEP); break; case 13: svprfb_gather(il2x_sve_mask_u8(a0), il2x_sve_in_u64(a1), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch8Bit_u8_pv_s32_i_rv(il2x_sve_neon_u8 a0, void* a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { case 0: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1KEEP); break; case 1: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1STRM); break; case 2: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2KEEP); break; case 3: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2STRM); break; case 4: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3KEEP); break; case 5: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3STRM); break; case 8: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1KEEP); break; case 9: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1STRM); break; case 10: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2KEEP); break; case 11: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2STRM); break; case 12: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3KEEP); break; case 13: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch8Bit_u8_pv_s64_i_rv(il2x_sve_neon_u8 a0, void* a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { case 0: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1KEEP); break; case 1: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1STRM); break; case 2: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2KEEP); break; case 3: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2STRM); break; case 4: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3KEEP); break; case 5: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3STRM); break; case 8: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1KEEP); break; case 9: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1STRM); break; case 10: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2KEEP); break; case 11: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2STRM); break; case 12: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3KEEP); break; case 13: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch8Bit_u8_pv_u32_i_rv(il2x_sve_neon_u8 a0, void* a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { case 0: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1KEEP); break; case 1: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1STRM); break; case 2: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2KEEP); break; case 3: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2STRM); break; case 4: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3KEEP); break; case 5: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3STRM); break; case 8: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1KEEP); break; case 9: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1STRM); break; case 10: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2KEEP); break; case 11: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2STRM); break; case 12: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3KEEP); break; case 13: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch8Bit_u8_pv_u64_i_rv(il2x_sve_neon_u8 a0, void* a1, il2x_sve_neon_u64 a2, int a3) { switch (a3) { case 0: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1KEEP); break; case 1: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1STRM); break; case 2: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2KEEP); break; case 3: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2STRM); break; case 4: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3KEEP); break; case 5: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3STRM); break; case 8: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1KEEP); break; case 9: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1STRM); break; case 10: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2KEEP); break; case 11: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2STRM); break; case 12: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3KEEP); break; case 13: svprfb_gather_offset(il2x_sve_mask_u8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch8Bit_s8_u64_i_rv(il2x_sve_neon_s8 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { case 0: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PLDL1KEEP); break; case 1: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PLDL1STRM); break; case 2: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PLDL2KEEP); break; case 3: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PLDL2STRM); break; case 4: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PLDL3KEEP); break; case 5: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PLDL3STRM); break; case 8: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PSTL1KEEP); break; case 9: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PSTL1STRM); break; case 10: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PSTL2KEEP); break; case 11: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PSTL2STRM); break; case 12: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PSTL3KEEP); break; case 13: svprfb_gather(il2x_sve_mask_s8(a0), il2x_sve_in_u64(a1), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch8Bit_s8_pv_s32_i_rv(il2x_sve_neon_s8 a0, void* a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { case 0: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1KEEP); break; case 1: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL1STRM); break; case 2: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2KEEP); break; case 3: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL2STRM); break; case 4: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3KEEP); break; case 5: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PLDL3STRM); break; case 8: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1KEEP); break; case 9: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL1STRM); break; case 10: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2KEEP); break; case 11: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL2STRM); break; case 12: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3KEEP); break; case 13: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch8Bit_s8_pv_s64_i_rv(il2x_sve_neon_s8 a0, void* a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { case 0: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1KEEP); break; case 1: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL1STRM); break; case 2: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2KEEP); break; case 3: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL2STRM); break; case 4: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3KEEP); break; case 5: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PLDL3STRM); break; case 8: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1KEEP); break; case 9: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL1STRM); break; case 10: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2KEEP); break; case 11: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL2STRM); break; case 12: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3KEEP); break; case 13: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_s64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch8Bit_s8_pv_u32_i_rv(il2x_sve_neon_s8 a0, void* a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { case 0: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1KEEP); break; case 1: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL1STRM); break; case 2: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2KEEP); break; case 3: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL2STRM); break; case 4: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3KEEP); break; case 5: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PLDL3STRM); break; case 8: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1KEEP); break; case 9: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL1STRM); break; case 10: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2KEEP); break; case 11: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL2STRM); break; case 12: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3KEEP); break; case 13: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u32(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_GatherPrefetch8Bit_s8_pv_u64_i_rv(il2x_sve_neon_s8 a0, void* a1, il2x_sve_neon_u64 a2, int a3) { switch (a3) { case 0: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1KEEP); break; case 1: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL1STRM); break; case 2: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2KEEP); break; case 3: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL2STRM); break; case 4: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3KEEP); break; case 5: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PLDL3STRM); break; case 8: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1KEEP); break; case 9: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL1STRM); break; case 10: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2KEEP); break; case 11: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL2STRM); break; case 12: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3KEEP); break; case 13: svprfb_gather_offset(il2x_sve_mask_s8(a0), (const void*)a1, il2x_sve_in_u64(a2), SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_GatherVector_f64_u64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_f64(svld1_gather_f64(il2x_sve_mask_f64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_GatherVector_f64_pf64_s64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_f64(svld1_gather_index(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_GatherVector_f64_pf64_u64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_f64(svld1_gather_index(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_GatherVector_f32_pf32_s32_rf32(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_f32(svld1_gather_index(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_GatherVector_f32_pf32_u32_rf32(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_f32(svld1_gather_index(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVector_s32_ps32_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svld1_gather_index(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVector_s32_ps32_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svld1_gather_index(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVector_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svld1_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVector_s64_ps64_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1_gather_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVector_s64_ps64_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1_gather_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVector_u32_pu32_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svld1_gather_index(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVector_u32_pu32_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svld1_gather_index(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVector_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svld1_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVector_u64_pu64_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1_gather_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVector_u64_pu64_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1_gather_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorByteZeroExtend_s32_pu8_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svld1ub_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorByteZeroExtend_s32_pu8_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svld1ub_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorByteZeroExtend_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svld1ub_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorByteZeroExtend_s64_pu8_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1ub_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorByteZeroExtend_s64_pu8_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1ub_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorByteZeroExtend_u32_pu8_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svld1ub_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorByteZeroExtend_u32_pu8_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svld1ub_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorByteZeroExtend_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svld1ub_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorByteZeroExtend_u64_pu8_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1ub_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorByteZeroExtend_u64_pu8_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1ub_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorByteZeroExtendFirstFaulting_s32_pu8_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svldff1ub_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorByteZeroExtendFirstFaulting_s32_pu8_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldff1ub_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorByteZeroExtendFirstFaulting_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldff1ub_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorByteZeroExtendFirstFaulting_s64_pu8_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1ub_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorByteZeroExtendFirstFaulting_s64_pu8_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1ub_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorByteZeroExtendFirstFaulting_u32_pu8_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svldff1ub_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorByteZeroExtendFirstFaulting_u32_pu8_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldff1ub_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorByteZeroExtendFirstFaulting_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldff1ub_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorByteZeroExtendFirstFaulting_u64_pu8_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1ub_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorByteZeroExtendFirstFaulting_u64_pu8_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1ub_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_GatherVectorFirstFaulting_f64_u64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_f64(svldff1_gather_f64(il2x_sve_mask_f64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_GatherVectorFirstFaulting_f64_pf64_s64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_f64(svldff1_gather_index(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_GatherVectorFirstFaulting_f64_pf64_u64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_f64(svldff1_gather_index(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_GatherVectorFirstFaulting_f32_pf32_s32_rf32(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_f32(svldff1_gather_index(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_GatherVectorFirstFaulting_f32_pf32_u32_rf32(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_f32(svldff1_gather_index(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorFirstFaulting_s32_ps32_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svldff1_gather_index(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorFirstFaulting_s32_ps32_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldff1_gather_index(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorFirstFaulting_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldff1_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorFirstFaulting_s64_ps64_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1_gather_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorFirstFaulting_s64_ps64_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1_gather_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorFirstFaulting_u32_pu32_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svldff1_gather_index(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorFirstFaulting_u32_pu32_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldff1_gather_index(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorFirstFaulting_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldff1_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorFirstFaulting_u64_pu64_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1_gather_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorFirstFaulting_u64_pu64_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1_gather_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorInt16SignExtend_s32_ps16_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svld1sh_gather_index_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorInt16SignExtend_s32_ps16_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svld1sh_gather_index_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt16SignExtend_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svld1sh_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt16SignExtend_s64_ps16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1sh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt16SignExtend_s64_ps16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1sh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorInt16SignExtend_u32_ps16_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svld1sh_gather_index_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorInt16SignExtend_u32_ps16_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svld1sh_gather_index_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt16SignExtend_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svld1sh_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt16SignExtend_u64_ps16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1sh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt16SignExtend_u64_ps16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1sh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorInt16SignExtendFirstFaulting_s32_ps16_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svldff1sh_gather_index_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorInt16SignExtendFirstFaulting_s32_ps16_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldff1sh_gather_index_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt16SignExtendFirstFaulting_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldff1sh_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt16SignExtendFirstFaulting_s64_ps16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1sh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt16SignExtendFirstFaulting_s64_ps16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1sh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorInt16SignExtendFirstFaulting_u32_ps16_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svldff1sh_gather_index_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorInt16SignExtendFirstFaulting_u32_ps16_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldff1sh_gather_index_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt16SignExtendFirstFaulting_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldff1sh_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt16SignExtendFirstFaulting_u64_ps16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1sh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt16SignExtendFirstFaulting_u64_ps16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1sh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_s32_ps16_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svld1sh_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_s32_ps16_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svld1sh_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_s64_ps16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1sh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_s64_ps16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1sh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_u32_ps16_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svld1sh_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_u32_ps16_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svld1sh_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_u64_ps16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1sh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_u64_ps16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1sh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_s32_ps16_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svldff1sh_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_s32_ps16_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldff1sh_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_s64_ps16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1sh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_s64_ps16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1sh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_u32_ps16_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svldff1sh_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_u32_ps16_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldff1sh_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_u64_ps16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1sh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_u64_ps16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1sh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt32SignExtend_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svld1sw_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt32SignExtend_s64_ps32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1sw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt32SignExtend_s64_ps32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1sw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt32SignExtend_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svld1sw_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt32SignExtend_u64_ps32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1sw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt32SignExtend_u64_ps32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1sw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt32SignExtendFirstFaulting_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldff1sw_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt32SignExtendFirstFaulting_s64_ps32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1sw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt32SignExtendFirstFaulting_s64_ps32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1sw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt32SignExtendFirstFaulting_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldff1sw_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt32SignExtendFirstFaulting_u64_ps32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1sw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt32SignExtendFirstFaulting_u64_ps32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1sw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt32WithByteOffsetsSignExtend_s64_ps32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1sw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt32WithByteOffsetsSignExtend_s64_ps32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1sw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt32WithByteOffsetsSignExtend_u64_ps32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1sw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt32WithByteOffsetsSignExtend_u64_ps32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1sw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting_s64_ps32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1sw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting_s64_ps32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1sw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting_u64_ps32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1sw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting_u64_ps32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1sw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorSByteSignExtend_s32_ps8_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svld1sb_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorSByteSignExtend_s32_ps8_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svld1sb_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorSByteSignExtend_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svld1sb_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorSByteSignExtend_s64_ps8_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1sb_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorSByteSignExtend_s64_ps8_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1sb_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorSByteSignExtend_u32_ps8_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svld1sb_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorSByteSignExtend_u32_ps8_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svld1sb_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorSByteSignExtend_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svld1sb_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorSByteSignExtend_u64_ps8_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1sb_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorSByteSignExtend_u64_ps8_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1sb_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorSByteSignExtendFirstFaulting_s32_ps8_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svldff1sb_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorSByteSignExtendFirstFaulting_s32_ps8_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldff1sb_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorSByteSignExtendFirstFaulting_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldff1sb_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorSByteSignExtendFirstFaulting_s64_ps8_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1sb_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorSByteSignExtendFirstFaulting_s64_ps8_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1sb_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorSByteSignExtendFirstFaulting_u32_ps8_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svldff1sb_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorSByteSignExtendFirstFaulting_u32_ps8_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldff1sb_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorSByteSignExtendFirstFaulting_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldff1sb_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorSByteSignExtendFirstFaulting_u64_ps8_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1sb_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorSByteSignExtendFirstFaulting_u64_ps8_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1sb_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_s32_pu16_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svld1uh_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_s32_pu16_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svld1uh_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_s64_pu16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1uh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_s64_pu16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1uh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_u32_pu16_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svld1uh_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_u32_pu16_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svld1uh_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_u64_pu16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1uh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_u64_pu16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1uh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_s32_pu16_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svldff1uh_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_s32_pu16_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldff1uh_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_s64_pu16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1uh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_s64_pu16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1uh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_u32_pu16_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svldff1uh_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_u32_pu16_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldff1uh_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_u64_pu16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1uh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_u64_pu16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1uh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorUInt16ZeroExtend_s32_pu16_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svld1uh_gather_index_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorUInt16ZeroExtend_s32_pu16_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svld1uh_gather_index_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt16ZeroExtend_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svld1uh_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt16ZeroExtend_s64_pu16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1uh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt16ZeroExtend_s64_pu16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1uh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorUInt16ZeroExtend_u32_pu16_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svld1uh_gather_index_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorUInt16ZeroExtend_u32_pu16_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svld1uh_gather_index_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt16ZeroExtend_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svld1uh_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt16ZeroExtend_u64_pu16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1uh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt16ZeroExtend_u64_pu16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1uh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_s32_pu16_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svldff1uh_gather_index_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_s32_pu16_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldff1uh_gather_index_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldff1uh_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_s64_pu16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1uh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_s64_pu16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1uh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_u32_pu16_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svldff1uh_gather_index_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_u32_pu16_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldff1uh_gather_index_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldff1uh_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_u64_pu16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1uh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_u64_pu16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1uh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtend_s64_pu32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1uw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtend_s64_pu32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1uw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtend_u64_pu32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1uw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtend_u64_pu32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1uw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting_s64_pu32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1uw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting_s64_pu32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1uw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting_u64_pu32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1uw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting_u64_pu32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1uw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt32ZeroExtend_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svld1uw_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt32ZeroExtend_s64_pu32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1uw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt32ZeroExtend_s64_pu32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1uw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt32ZeroExtend_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svld1uw_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt32ZeroExtend_u64_pu32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1uw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt32ZeroExtend_u64_pu32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1uw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldff1uw_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_s64_pu32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1uw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_s64_pu32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1uw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldff1uw_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_u64_pu32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1uw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_u64_pu32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1uw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_f64_pf64_s64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_f64(svldff1_gather_offset(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_f64_pf64_u64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_f64(svldff1_gather_offset(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_f32_pf32_s32_rf32(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_f32(svldff1_gather_offset(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_f32_pf32_u32_rf32(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_f32(svldff1_gather_offset(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_s32_ps32_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svldff1_gather_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_s32_ps32_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldff1_gather_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_s64_ps64_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldff1_gather_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_s64_ps64_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldff1_gather_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_u32_pu32_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svldff1_gather_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_u32_pu32_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldff1_gather_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_u64_pu64_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldff1_gather_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorWithByteOffsetFirstFaulting_u64_pu64_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldff1_gather_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_GatherVectorWithByteOffsets_f64_pf64_s64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_f64(svld1_gather_offset(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_GatherVectorWithByteOffsets_f64_pf64_u64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_f64(svld1_gather_offset(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_GatherVectorWithByteOffsets_f32_pf32_s32_rf32(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_f32(svld1_gather_offset(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_GatherVectorWithByteOffsets_f32_pf32_u32_rf32(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_f32(svld1_gather_offset(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorWithByteOffsets_s32_ps32_s32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svld1_gather_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GatherVectorWithByteOffsets_s32_ps32_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svld1_gather_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorWithByteOffsets_s64_ps64_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svld1_gather_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GatherVectorWithByteOffsets_s64_ps64_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svld1_gather_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorWithByteOffsets_u32_pu32_s32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svld1_gather_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GatherVectorWithByteOffsets_u32_pu32_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svld1_gather_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorWithByteOffsets_u64_pu64_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svld1_gather_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GatherVectorWithByteOffsets_u64_pu64_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svld1_gather_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_GetFfrByte_ru8(void) { return il2x_sve_unmask_u8(svrdffr()); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_GetFfrDouble_rf64(void) { return il2x_sve_unmask_f64(svrdffr()); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_GetFfrInt16_rs16(void) { return il2x_sve_unmask_s16(svrdffr()); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_GetFfrInt32_rs32(void) { return il2x_sve_unmask_s32(svrdffr()); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_GetFfrInt64_rs64(void) { return il2x_sve_unmask_s64(svrdffr()); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_GetFfrSByte_rs8(void) { return il2x_sve_unmask_s8(svrdffr()); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_GetFfrSingle_rf32(void) { return il2x_sve_unmask_f32(svrdffr()); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_GetFfrUInt16_ru16(void) { return il2x_sve_unmask_u16(svrdffr()); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_GetFfrUInt32_ru32(void) { return il2x_sve_unmask_u32(svrdffr()); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_GetFfrUInt64_ru64(void) { return il2x_sve_unmask_u64(svrdffr()); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_InsertIntoShiftedVector_u8_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_scalar_u8 a1) { return il2x_sve_out_u8(svinsr(il2x_sve_in_u8(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_InsertIntoShiftedVector_f64_nf64_rf64(il2x_sve_neon_f64 a0, il2x_sve_scalar_f64 a1) { return il2x_sve_out_f64(svinsr(il2x_sve_in_f64(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_InsertIntoShiftedVector_f32_nf32_rf32(il2x_sve_neon_f32 a0, il2x_sve_scalar_f32 a1) { return il2x_sve_out_f32(svinsr(il2x_sve_in_f32(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_InsertIntoShiftedVector_s32_ns32_rs32(il2x_sve_neon_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_out_s32(svinsr(il2x_sve_in_s32(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_InsertIntoShiftedVector_s64_ns64_rs64(il2x_sve_neon_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_out_s64(svinsr(il2x_sve_in_s64(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_InsertIntoShiftedVector_s8_ns8_rs8(il2x_sve_neon_s8 a0, il2x_sve_scalar_s8 a1) { return il2x_sve_out_s8(svinsr(il2x_sve_in_s8(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_InsertIntoShiftedVector_s16_ns16_rs16(il2x_sve_neon_s16 a0, il2x_sve_scalar_s16 a1) { return il2x_sve_out_s16(svinsr(il2x_sve_in_s16(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_InsertIntoShiftedVector_u32_nu32_ru32(il2x_sve_neon_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_out_u32(svinsr(il2x_sve_in_u32(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_InsertIntoShiftedVector_u64_nu64_ru64(il2x_sve_neon_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_out_u64(svinsr(il2x_sve_in_u64(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_InsertIntoShiftedVector_u16_nu16_ru16(il2x_sve_neon_u16 a0, il2x_sve_scalar_u16 a1) { return il2x_sve_out_u16(svinsr(il2x_sve_in_u16(a0), a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LeadingSignCount_s32_ru32(il2x_sve_neon_s32 a0) { return il2x_sve_out_u32(svcls_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LeadingSignCount_s64_ru64(il2x_sve_neon_s64 a0) { return il2x_sve_out_u64(svcls_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_LeadingSignCount_s8_ru8(il2x_sve_neon_s8 a0) { return il2x_sve_out_u8(svcls_x(svptrue_b8(), il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LeadingSignCount_s16_ru16(il2x_sve_neon_s16 a0) { return il2x_sve_out_u16(svcls_x(svptrue_b16(), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_LeadingZeroCount_u8_ru8(il2x_sve_neon_u8 a0) { return il2x_sve_out_u8(svclz_x(svptrue_b8(), il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LeadingZeroCount_s32_ru32(il2x_sve_neon_s32 a0) { return il2x_sve_out_u32(svclz_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LeadingZeroCount_s64_ru64(il2x_sve_neon_s64 a0) { return il2x_sve_out_u64(svclz_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_LeadingZeroCount_s8_ru8(il2x_sve_neon_s8 a0) { return il2x_sve_out_u8(svclz_x(svptrue_b8(), il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LeadingZeroCount_s16_ru16(il2x_sve_neon_s16 a0) { return il2x_sve_out_u16(svclz_x(svptrue_b16(), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LeadingZeroCount_u32_ru32(il2x_sve_neon_u32 a0) { return il2x_sve_out_u32(svclz_x(svptrue_b32(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LeadingZeroCount_u64_ru64(il2x_sve_neon_u64 a0) { return il2x_sve_out_u64(svclz_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LeadingZeroCount_u16_ru16(il2x_sve_neon_u16 a0) { return il2x_sve_out_u16(svclz_x(svptrue_b16(), il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE void il2x_svx_ld2_u8(il2x_sve_neon_u8 mask, void* at, void* r0, void* r1) { svuint8x2_t v = svld2(il2x_sve_mask_u8(mask), (il2x_sve_scalar_u8*)at); svst1_u8(svptrue_b8(), (il2x_sve_scalar_u8*)r0, svget2_u8(v, 0)); svst1_u8(svptrue_b8(), (il2x_sve_scalar_u8*)r1, svget2_u8(v, 1)); }
IL2X_SIMD_INLINE void il2x_svx_ld2_f64(il2x_sve_neon_f64 mask, void* at, void* r0, void* r1) { svfloat64x2_t v = svld2(il2x_sve_mask_f64(mask), (il2x_sve_scalar_f64*)at); svst1_f64(svptrue_b64(), (il2x_sve_scalar_f64*)r0, svget2_f64(v, 0)); svst1_f64(svptrue_b64(), (il2x_sve_scalar_f64*)r1, svget2_f64(v, 1)); }
IL2X_SIMD_INLINE void il2x_svx_ld2_f32(il2x_sve_neon_f32 mask, void* at, void* r0, void* r1) { svfloat32x2_t v = svld2(il2x_sve_mask_f32(mask), (il2x_sve_scalar_f32*)at); svst1_f32(svptrue_b32(), (il2x_sve_scalar_f32*)r0, svget2_f32(v, 0)); svst1_f32(svptrue_b32(), (il2x_sve_scalar_f32*)r1, svget2_f32(v, 1)); }
IL2X_SIMD_INLINE void il2x_svx_ld2_s32(il2x_sve_neon_s32 mask, void* at, void* r0, void* r1) { svint32x2_t v = svld2(il2x_sve_mask_s32(mask), (il2x_sve_scalar_s32*)at); svst1_s32(svptrue_b32(), (il2x_sve_scalar_s32*)r0, svget2_s32(v, 0)); svst1_s32(svptrue_b32(), (il2x_sve_scalar_s32*)r1, svget2_s32(v, 1)); }
IL2X_SIMD_INLINE void il2x_svx_ld2_s64(il2x_sve_neon_s64 mask, void* at, void* r0, void* r1) { svint64x2_t v = svld2(il2x_sve_mask_s64(mask), (il2x_sve_scalar_s64*)at); svst1_s64(svptrue_b64(), (il2x_sve_scalar_s64*)r0, svget2_s64(v, 0)); svst1_s64(svptrue_b64(), (il2x_sve_scalar_s64*)r1, svget2_s64(v, 1)); }
IL2X_SIMD_INLINE void il2x_svx_ld2_s8(il2x_sve_neon_s8 mask, void* at, void* r0, void* r1) { svint8x2_t v = svld2(il2x_sve_mask_s8(mask), (il2x_sve_scalar_s8*)at); svst1_s8(svptrue_b8(), (il2x_sve_scalar_s8*)r0, svget2_s8(v, 0)); svst1_s8(svptrue_b8(), (il2x_sve_scalar_s8*)r1, svget2_s8(v, 1)); }
IL2X_SIMD_INLINE void il2x_svx_ld2_s16(il2x_sve_neon_s16 mask, void* at, void* r0, void* r1) { svint16x2_t v = svld2(il2x_sve_mask_s16(mask), (il2x_sve_scalar_s16*)at); svst1_s16(svptrue_b16(), (il2x_sve_scalar_s16*)r0, svget2_s16(v, 0)); svst1_s16(svptrue_b16(), (il2x_sve_scalar_s16*)r1, svget2_s16(v, 1)); }
IL2X_SIMD_INLINE void il2x_svx_ld2_u32(il2x_sve_neon_u32 mask, void* at, void* r0, void* r1) { svuint32x2_t v = svld2(il2x_sve_mask_u32(mask), (il2x_sve_scalar_u32*)at); svst1_u32(svptrue_b32(), (il2x_sve_scalar_u32*)r0, svget2_u32(v, 0)); svst1_u32(svptrue_b32(), (il2x_sve_scalar_u32*)r1, svget2_u32(v, 1)); }
IL2X_SIMD_INLINE void il2x_svx_ld2_u64(il2x_sve_neon_u64 mask, void* at, void* r0, void* r1) { svuint64x2_t v = svld2(il2x_sve_mask_u64(mask), (il2x_sve_scalar_u64*)at); svst1_u64(svptrue_b64(), (il2x_sve_scalar_u64*)r0, svget2_u64(v, 0)); svst1_u64(svptrue_b64(), (il2x_sve_scalar_u64*)r1, svget2_u64(v, 1)); }
IL2X_SIMD_INLINE void il2x_svx_ld2_u16(il2x_sve_neon_u16 mask, void* at, void* r0, void* r1) { svuint16x2_t v = svld2(il2x_sve_mask_u16(mask), (il2x_sve_scalar_u16*)at); svst1_u16(svptrue_b16(), (il2x_sve_scalar_u16*)r0, svget2_u16(v, 0)); svst1_u16(svptrue_b16(), (il2x_sve_scalar_u16*)r1, svget2_u16(v, 1)); }
IL2X_SIMD_INLINE void il2x_svx_ld3_u8(il2x_sve_neon_u8 mask, void* at, void* r0, void* r1, void* r2) { svuint8x3_t v = svld3(il2x_sve_mask_u8(mask), (il2x_sve_scalar_u8*)at); svst1_u8(svptrue_b8(), (il2x_sve_scalar_u8*)r0, svget3_u8(v, 0)); svst1_u8(svptrue_b8(), (il2x_sve_scalar_u8*)r1, svget3_u8(v, 1)); svst1_u8(svptrue_b8(), (il2x_sve_scalar_u8*)r2, svget3_u8(v, 2)); }
IL2X_SIMD_INLINE void il2x_svx_ld3_f64(il2x_sve_neon_f64 mask, void* at, void* r0, void* r1, void* r2) { svfloat64x3_t v = svld3(il2x_sve_mask_f64(mask), (il2x_sve_scalar_f64*)at); svst1_f64(svptrue_b64(), (il2x_sve_scalar_f64*)r0, svget3_f64(v, 0)); svst1_f64(svptrue_b64(), (il2x_sve_scalar_f64*)r1, svget3_f64(v, 1)); svst1_f64(svptrue_b64(), (il2x_sve_scalar_f64*)r2, svget3_f64(v, 2)); }
IL2X_SIMD_INLINE void il2x_svx_ld3_f32(il2x_sve_neon_f32 mask, void* at, void* r0, void* r1, void* r2) { svfloat32x3_t v = svld3(il2x_sve_mask_f32(mask), (il2x_sve_scalar_f32*)at); svst1_f32(svptrue_b32(), (il2x_sve_scalar_f32*)r0, svget3_f32(v, 0)); svst1_f32(svptrue_b32(), (il2x_sve_scalar_f32*)r1, svget3_f32(v, 1)); svst1_f32(svptrue_b32(), (il2x_sve_scalar_f32*)r2, svget3_f32(v, 2)); }
IL2X_SIMD_INLINE void il2x_svx_ld3_s32(il2x_sve_neon_s32 mask, void* at, void* r0, void* r1, void* r2) { svint32x3_t v = svld3(il2x_sve_mask_s32(mask), (il2x_sve_scalar_s32*)at); svst1_s32(svptrue_b32(), (il2x_sve_scalar_s32*)r0, svget3_s32(v, 0)); svst1_s32(svptrue_b32(), (il2x_sve_scalar_s32*)r1, svget3_s32(v, 1)); svst1_s32(svptrue_b32(), (il2x_sve_scalar_s32*)r2, svget3_s32(v, 2)); }
IL2X_SIMD_INLINE void il2x_svx_ld3_s64(il2x_sve_neon_s64 mask, void* at, void* r0, void* r1, void* r2) { svint64x3_t v = svld3(il2x_sve_mask_s64(mask), (il2x_sve_scalar_s64*)at); svst1_s64(svptrue_b64(), (il2x_sve_scalar_s64*)r0, svget3_s64(v, 0)); svst1_s64(svptrue_b64(), (il2x_sve_scalar_s64*)r1, svget3_s64(v, 1)); svst1_s64(svptrue_b64(), (il2x_sve_scalar_s64*)r2, svget3_s64(v, 2)); }
IL2X_SIMD_INLINE void il2x_svx_ld3_s8(il2x_sve_neon_s8 mask, void* at, void* r0, void* r1, void* r2) { svint8x3_t v = svld3(il2x_sve_mask_s8(mask), (il2x_sve_scalar_s8*)at); svst1_s8(svptrue_b8(), (il2x_sve_scalar_s8*)r0, svget3_s8(v, 0)); svst1_s8(svptrue_b8(), (il2x_sve_scalar_s8*)r1, svget3_s8(v, 1)); svst1_s8(svptrue_b8(), (il2x_sve_scalar_s8*)r2, svget3_s8(v, 2)); }
IL2X_SIMD_INLINE void il2x_svx_ld3_s16(il2x_sve_neon_s16 mask, void* at, void* r0, void* r1, void* r2) { svint16x3_t v = svld3(il2x_sve_mask_s16(mask), (il2x_sve_scalar_s16*)at); svst1_s16(svptrue_b16(), (il2x_sve_scalar_s16*)r0, svget3_s16(v, 0)); svst1_s16(svptrue_b16(), (il2x_sve_scalar_s16*)r1, svget3_s16(v, 1)); svst1_s16(svptrue_b16(), (il2x_sve_scalar_s16*)r2, svget3_s16(v, 2)); }
IL2X_SIMD_INLINE void il2x_svx_ld3_u32(il2x_sve_neon_u32 mask, void* at, void* r0, void* r1, void* r2) { svuint32x3_t v = svld3(il2x_sve_mask_u32(mask), (il2x_sve_scalar_u32*)at); svst1_u32(svptrue_b32(), (il2x_sve_scalar_u32*)r0, svget3_u32(v, 0)); svst1_u32(svptrue_b32(), (il2x_sve_scalar_u32*)r1, svget3_u32(v, 1)); svst1_u32(svptrue_b32(), (il2x_sve_scalar_u32*)r2, svget3_u32(v, 2)); }
IL2X_SIMD_INLINE void il2x_svx_ld3_u64(il2x_sve_neon_u64 mask, void* at, void* r0, void* r1, void* r2) { svuint64x3_t v = svld3(il2x_sve_mask_u64(mask), (il2x_sve_scalar_u64*)at); svst1_u64(svptrue_b64(), (il2x_sve_scalar_u64*)r0, svget3_u64(v, 0)); svst1_u64(svptrue_b64(), (il2x_sve_scalar_u64*)r1, svget3_u64(v, 1)); svst1_u64(svptrue_b64(), (il2x_sve_scalar_u64*)r2, svget3_u64(v, 2)); }
IL2X_SIMD_INLINE void il2x_svx_ld3_u16(il2x_sve_neon_u16 mask, void* at, void* r0, void* r1, void* r2) { svuint16x3_t v = svld3(il2x_sve_mask_u16(mask), (il2x_sve_scalar_u16*)at); svst1_u16(svptrue_b16(), (il2x_sve_scalar_u16*)r0, svget3_u16(v, 0)); svst1_u16(svptrue_b16(), (il2x_sve_scalar_u16*)r1, svget3_u16(v, 1)); svst1_u16(svptrue_b16(), (il2x_sve_scalar_u16*)r2, svget3_u16(v, 2)); }
IL2X_SIMD_INLINE void il2x_svx_ld4_u8(il2x_sve_neon_u8 mask, void* at, void* r0, void* r1, void* r2, void* r3) { svuint8x4_t v = svld4(il2x_sve_mask_u8(mask), (il2x_sve_scalar_u8*)at); svst1_u8(svptrue_b8(), (il2x_sve_scalar_u8*)r0, svget4_u8(v, 0)); svst1_u8(svptrue_b8(), (il2x_sve_scalar_u8*)r1, svget4_u8(v, 1)); svst1_u8(svptrue_b8(), (il2x_sve_scalar_u8*)r2, svget4_u8(v, 2)); svst1_u8(svptrue_b8(), (il2x_sve_scalar_u8*)r3, svget4_u8(v, 3)); }
IL2X_SIMD_INLINE void il2x_svx_ld4_f64(il2x_sve_neon_f64 mask, void* at, void* r0, void* r1, void* r2, void* r3) { svfloat64x4_t v = svld4(il2x_sve_mask_f64(mask), (il2x_sve_scalar_f64*)at); svst1_f64(svptrue_b64(), (il2x_sve_scalar_f64*)r0, svget4_f64(v, 0)); svst1_f64(svptrue_b64(), (il2x_sve_scalar_f64*)r1, svget4_f64(v, 1)); svst1_f64(svptrue_b64(), (il2x_sve_scalar_f64*)r2, svget4_f64(v, 2)); svst1_f64(svptrue_b64(), (il2x_sve_scalar_f64*)r3, svget4_f64(v, 3)); }
IL2X_SIMD_INLINE void il2x_svx_ld4_f32(il2x_sve_neon_f32 mask, void* at, void* r0, void* r1, void* r2, void* r3) { svfloat32x4_t v = svld4(il2x_sve_mask_f32(mask), (il2x_sve_scalar_f32*)at); svst1_f32(svptrue_b32(), (il2x_sve_scalar_f32*)r0, svget4_f32(v, 0)); svst1_f32(svptrue_b32(), (il2x_sve_scalar_f32*)r1, svget4_f32(v, 1)); svst1_f32(svptrue_b32(), (il2x_sve_scalar_f32*)r2, svget4_f32(v, 2)); svst1_f32(svptrue_b32(), (il2x_sve_scalar_f32*)r3, svget4_f32(v, 3)); }
IL2X_SIMD_INLINE void il2x_svx_ld4_s32(il2x_sve_neon_s32 mask, void* at, void* r0, void* r1, void* r2, void* r3) { svint32x4_t v = svld4(il2x_sve_mask_s32(mask), (il2x_sve_scalar_s32*)at); svst1_s32(svptrue_b32(), (il2x_sve_scalar_s32*)r0, svget4_s32(v, 0)); svst1_s32(svptrue_b32(), (il2x_sve_scalar_s32*)r1, svget4_s32(v, 1)); svst1_s32(svptrue_b32(), (il2x_sve_scalar_s32*)r2, svget4_s32(v, 2)); svst1_s32(svptrue_b32(), (il2x_sve_scalar_s32*)r3, svget4_s32(v, 3)); }
IL2X_SIMD_INLINE void il2x_svx_ld4_s64(il2x_sve_neon_s64 mask, void* at, void* r0, void* r1, void* r2, void* r3) { svint64x4_t v = svld4(il2x_sve_mask_s64(mask), (il2x_sve_scalar_s64*)at); svst1_s64(svptrue_b64(), (il2x_sve_scalar_s64*)r0, svget4_s64(v, 0)); svst1_s64(svptrue_b64(), (il2x_sve_scalar_s64*)r1, svget4_s64(v, 1)); svst1_s64(svptrue_b64(), (il2x_sve_scalar_s64*)r2, svget4_s64(v, 2)); svst1_s64(svptrue_b64(), (il2x_sve_scalar_s64*)r3, svget4_s64(v, 3)); }
IL2X_SIMD_INLINE void il2x_svx_ld4_s8(il2x_sve_neon_s8 mask, void* at, void* r0, void* r1, void* r2, void* r3) { svint8x4_t v = svld4(il2x_sve_mask_s8(mask), (il2x_sve_scalar_s8*)at); svst1_s8(svptrue_b8(), (il2x_sve_scalar_s8*)r0, svget4_s8(v, 0)); svst1_s8(svptrue_b8(), (il2x_sve_scalar_s8*)r1, svget4_s8(v, 1)); svst1_s8(svptrue_b8(), (il2x_sve_scalar_s8*)r2, svget4_s8(v, 2)); svst1_s8(svptrue_b8(), (il2x_sve_scalar_s8*)r3, svget4_s8(v, 3)); }
IL2X_SIMD_INLINE void il2x_svx_ld4_s16(il2x_sve_neon_s16 mask, void* at, void* r0, void* r1, void* r2, void* r3) { svint16x4_t v = svld4(il2x_sve_mask_s16(mask), (il2x_sve_scalar_s16*)at); svst1_s16(svptrue_b16(), (il2x_sve_scalar_s16*)r0, svget4_s16(v, 0)); svst1_s16(svptrue_b16(), (il2x_sve_scalar_s16*)r1, svget4_s16(v, 1)); svst1_s16(svptrue_b16(), (il2x_sve_scalar_s16*)r2, svget4_s16(v, 2)); svst1_s16(svptrue_b16(), (il2x_sve_scalar_s16*)r3, svget4_s16(v, 3)); }
IL2X_SIMD_INLINE void il2x_svx_ld4_u32(il2x_sve_neon_u32 mask, void* at, void* r0, void* r1, void* r2, void* r3) { svuint32x4_t v = svld4(il2x_sve_mask_u32(mask), (il2x_sve_scalar_u32*)at); svst1_u32(svptrue_b32(), (il2x_sve_scalar_u32*)r0, svget4_u32(v, 0)); svst1_u32(svptrue_b32(), (il2x_sve_scalar_u32*)r1, svget4_u32(v, 1)); svst1_u32(svptrue_b32(), (il2x_sve_scalar_u32*)r2, svget4_u32(v, 2)); svst1_u32(svptrue_b32(), (il2x_sve_scalar_u32*)r3, svget4_u32(v, 3)); }
IL2X_SIMD_INLINE void il2x_svx_ld4_u64(il2x_sve_neon_u64 mask, void* at, void* r0, void* r1, void* r2, void* r3) { svuint64x4_t v = svld4(il2x_sve_mask_u64(mask), (il2x_sve_scalar_u64*)at); svst1_u64(svptrue_b64(), (il2x_sve_scalar_u64*)r0, svget4_u64(v, 0)); svst1_u64(svptrue_b64(), (il2x_sve_scalar_u64*)r1, svget4_u64(v, 1)); svst1_u64(svptrue_b64(), (il2x_sve_scalar_u64*)r2, svget4_u64(v, 2)); svst1_u64(svptrue_b64(), (il2x_sve_scalar_u64*)r3, svget4_u64(v, 3)); }
IL2X_SIMD_INLINE void il2x_svx_ld4_u16(il2x_sve_neon_u16 mask, void* at, void* r0, void* r1, void* r2, void* r3) { svuint16x4_t v = svld4(il2x_sve_mask_u16(mask), (il2x_sve_scalar_u16*)at); svst1_u16(svptrue_b16(), (il2x_sve_scalar_u16*)r0, svget4_u16(v, 0)); svst1_u16(svptrue_b16(), (il2x_sve_scalar_u16*)r1, svget4_u16(v, 1)); svst1_u16(svptrue_b16(), (il2x_sve_scalar_u16*)r2, svget4_u16(v, 2)); svst1_u16(svptrue_b16(), (il2x_sve_scalar_u16*)r3, svget4_u16(v, 3)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_LoadVector128AndReplicateToVector_u8_pu8_ru8(il2x_sve_neon_u8 a0, void* a1) { return il2x_sve_out_u8(svld1rq(il2x_sve_mask_u8(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_LoadVector128AndReplicateToVector_f64_pf64_rf64(il2x_sve_neon_f64 a0, void* a1) { return il2x_sve_out_f64(svld1rq(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_LoadVector128AndReplicateToVector_f32_pf32_rf32(il2x_sve_neon_f32 a0, void* a1) { return il2x_sve_out_f32(svld1rq(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVector128AndReplicateToVector_s32_ps32_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svld1rq(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVector128AndReplicateToVector_s64_ps64_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svld1rq(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_LoadVector128AndReplicateToVector_s8_ps8_rs8(il2x_sve_neon_s8 a0, void* a1) { return il2x_sve_out_s8(svld1rq(il2x_sve_mask_s8(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_LoadVector128AndReplicateToVector_s16_ps16_rs16(il2x_sve_neon_s16 a0, void* a1) { return il2x_sve_out_s16(svld1rq(il2x_sve_mask_s16(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVector128AndReplicateToVector_u32_pu32_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svld1rq(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVector128AndReplicateToVector_u64_pu64_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svld1rq(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LoadVector128AndReplicateToVector_u16_pu16_ru16(il2x_sve_neon_u16 a0, void* a1) { return il2x_sve_out_u16(svld1rq(il2x_sve_mask_u16(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_LoadVectorByteNonFaultingZeroExtendToInt16_s16_pu8_rs16(il2x_sve_neon_s16 a0, void* a1) { return il2x_sve_out_s16(svldnf1ub_s16(il2x_sve_mask_s16(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorByteNonFaultingZeroExtendToInt32_s32_pu8_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svldnf1ub_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorByteNonFaultingZeroExtendToInt64_s64_pu8_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldnf1ub_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LoadVectorByteNonFaultingZeroExtendToUInt16_u16_pu8_ru16(il2x_sve_neon_u16 a0, void* a1) { return il2x_sve_out_u16(svldnf1ub_u16(il2x_sve_mask_u16(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorByteNonFaultingZeroExtendToUInt32_u32_pu8_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svldnf1ub_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorByteNonFaultingZeroExtendToUInt64_u64_pu8_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldnf1ub_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorByteZeroExtendFirstFaulting_s32_pu8_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svldff1ub_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorByteZeroExtendFirstFaulting_s64_pu8_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldff1ub_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_LoadVectorByteZeroExtendFirstFaulting_s16_pu8_rs16(il2x_sve_neon_s16 a0, void* a1) { return il2x_sve_out_s16(svldff1ub_s16(il2x_sve_mask_s16(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorByteZeroExtendFirstFaulting_u32_pu8_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svldff1ub_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorByteZeroExtendFirstFaulting_u64_pu8_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldff1ub_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LoadVectorByteZeroExtendFirstFaulting_u16_pu8_ru16(il2x_sve_neon_u16 a0, void* a1) { return il2x_sve_out_u16(svldff1ub_u16(il2x_sve_mask_u16(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_LoadVectorByteZeroExtendToInt16_s16_pu8_rs16(il2x_sve_neon_s16 a0, void* a1) { return il2x_sve_out_s16(svld1ub_s16(il2x_sve_mask_s16(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorByteZeroExtendToInt32_s32_pu8_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svld1ub_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorByteZeroExtendToInt64_s64_pu8_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svld1ub_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LoadVectorByteZeroExtendToUInt16_u16_pu8_ru16(il2x_sve_neon_u16 a0, void* a1) { return il2x_sve_out_u16(svld1ub_u16(il2x_sve_mask_u16(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorByteZeroExtendToUInt32_u32_pu8_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svld1ub_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorByteZeroExtendToUInt64_u64_pu8_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svld1ub_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_LoadVectorFirstFaulting_u8_pu8_ru8(il2x_sve_neon_u8 a0, void* a1) { return il2x_sve_out_u8(svldff1(il2x_sve_mask_u8(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_LoadVectorFirstFaulting_f64_pf64_rf64(il2x_sve_neon_f64 a0, void* a1) { return il2x_sve_out_f64(svldff1(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_LoadVectorFirstFaulting_f32_pf32_rf32(il2x_sve_neon_f32 a0, void* a1) { return il2x_sve_out_f32(svldff1(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorFirstFaulting_s32_ps32_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svldff1(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorFirstFaulting_s64_ps64_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldff1(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_LoadVectorFirstFaulting_s8_ps8_rs8(il2x_sve_neon_s8 a0, void* a1) { return il2x_sve_out_s8(svldff1(il2x_sve_mask_s8(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_LoadVectorFirstFaulting_s16_ps16_rs16(il2x_sve_neon_s16 a0, void* a1) { return il2x_sve_out_s16(svldff1(il2x_sve_mask_s16(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorFirstFaulting_u32_pu32_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svldff1(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorFirstFaulting_u64_pu64_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldff1(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LoadVectorFirstFaulting_u16_pu16_ru16(il2x_sve_neon_u16 a0, void* a1) { return il2x_sve_out_u16(svldff1(il2x_sve_mask_u16(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorInt16NonFaultingSignExtendToInt32_s32_ps16_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svldnf1sh_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorInt16NonFaultingSignExtendToInt64_s64_ps16_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldnf1sh_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorInt16NonFaultingSignExtendToUInt32_u32_ps16_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svldnf1sh_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorInt16NonFaultingSignExtendToUInt64_u64_ps16_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldnf1sh_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorInt16SignExtendFirstFaulting_s32_ps16_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svldff1sh_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorInt16SignExtendFirstFaulting_s64_ps16_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldff1sh_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorInt16SignExtendFirstFaulting_u32_ps16_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svldff1sh_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorInt16SignExtendFirstFaulting_u64_ps16_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldff1sh_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorInt16SignExtendToInt32_s32_ps16_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svld1sh_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorInt16SignExtendToInt64_s64_ps16_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svld1sh_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorInt16SignExtendToUInt32_u32_ps16_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svld1sh_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorInt16SignExtendToUInt64_u64_ps16_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svld1sh_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorInt32NonFaultingSignExtendToInt64_s64_ps32_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldnf1sw_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorInt32NonFaultingSignExtendToUInt64_u64_ps32_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldnf1sw_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorInt32SignExtendFirstFaulting_s64_ps32_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldff1sw_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorInt32SignExtendFirstFaulting_u64_ps32_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldff1sw_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorInt32SignExtendToInt64_s64_ps32_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svld1sw_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorInt32SignExtendToUInt64_u64_ps32_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svld1sw_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_LoadVectorNonFaulting_u8_pu8_ru8(il2x_sve_neon_u8 a0, void* a1) { return il2x_sve_out_u8(svldnf1(il2x_sve_mask_u8(a0), (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_LoadVectorNonFaulting_f64_pf64_rf64(il2x_sve_neon_f64 a0, void* a1) { return il2x_sve_out_f64(svldnf1(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_LoadVectorNonFaulting_f32_pf32_rf32(il2x_sve_neon_f32 a0, void* a1) { return il2x_sve_out_f32(svldnf1(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorNonFaulting_s32_ps32_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svldnf1(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorNonFaulting_s64_ps64_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldnf1(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_LoadVectorNonFaulting_s8_ps8_rs8(il2x_sve_neon_s8 a0, void* a1) { return il2x_sve_out_s8(svldnf1(il2x_sve_mask_s8(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_LoadVectorNonFaulting_s16_ps16_rs16(il2x_sve_neon_s16 a0, void* a1) { return il2x_sve_out_s16(svldnf1(il2x_sve_mask_s16(a0), (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorNonFaulting_u32_pu32_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svldnf1(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorNonFaulting_u64_pu64_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldnf1(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LoadVectorNonFaulting_u16_pu16_ru16(il2x_sve_neon_u16 a0, void* a1) { return il2x_sve_out_u16(svldnf1(il2x_sve_mask_u16(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_LoadVectorSByteNonFaultingSignExtendToInt16_s16_ps8_rs16(il2x_sve_neon_s16 a0, void* a1) { return il2x_sve_out_s16(svldnf1sb_s16(il2x_sve_mask_s16(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorSByteNonFaultingSignExtendToInt32_s32_ps8_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svldnf1sb_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorSByteNonFaultingSignExtendToInt64_s64_ps8_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldnf1sb_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LoadVectorSByteNonFaultingSignExtendToUInt16_u16_ps8_ru16(il2x_sve_neon_u16 a0, void* a1) { return il2x_sve_out_u16(svldnf1sb_u16(il2x_sve_mask_u16(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorSByteNonFaultingSignExtendToUInt32_u32_ps8_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svldnf1sb_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorSByteNonFaultingSignExtendToUInt64_u64_ps8_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldnf1sb_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorSByteSignExtendFirstFaulting_s32_ps8_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svldff1sb_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorSByteSignExtendFirstFaulting_s64_ps8_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldff1sb_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_LoadVectorSByteSignExtendFirstFaulting_s16_ps8_rs16(il2x_sve_neon_s16 a0, void* a1) { return il2x_sve_out_s16(svldff1sb_s16(il2x_sve_mask_s16(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorSByteSignExtendFirstFaulting_u32_ps8_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svldff1sb_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorSByteSignExtendFirstFaulting_u64_ps8_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldff1sb_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LoadVectorSByteSignExtendFirstFaulting_u16_ps8_ru16(il2x_sve_neon_u16 a0, void* a1) { return il2x_sve_out_u16(svldff1sb_u16(il2x_sve_mask_u16(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_LoadVectorSByteSignExtendToInt16_s16_ps8_rs16(il2x_sve_neon_s16 a0, void* a1) { return il2x_sve_out_s16(svld1sb_s16(il2x_sve_mask_s16(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorSByteSignExtendToInt32_s32_ps8_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svld1sb_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorSByteSignExtendToInt64_s64_ps8_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svld1sb_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_LoadVectorSByteSignExtendToUInt16_u16_ps8_ru16(il2x_sve_neon_u16 a0, void* a1) { return il2x_sve_out_u16(svld1sb_u16(il2x_sve_mask_u16(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorSByteSignExtendToUInt32_u32_ps8_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svld1sb_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorSByteSignExtendToUInt64_u64_ps8_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svld1sb_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorUInt16NonFaultingZeroExtendToInt32_s32_pu16_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svldnf1uh_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorUInt16NonFaultingZeroExtendToInt64_s64_pu16_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldnf1uh_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorUInt16NonFaultingZeroExtendToUInt32_u32_pu16_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svldnf1uh_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorUInt16NonFaultingZeroExtendToUInt64_u64_pu16_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldnf1uh_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorUInt16ZeroExtendFirstFaulting_s32_pu16_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svldff1uh_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorUInt16ZeroExtendFirstFaulting_s64_pu16_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldff1uh_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorUInt16ZeroExtendFirstFaulting_u32_pu16_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svldff1uh_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorUInt16ZeroExtendFirstFaulting_u64_pu16_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldff1uh_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_LoadVectorUInt16ZeroExtendToInt32_s32_pu16_rs32(il2x_sve_neon_s32 a0, void* a1) { return il2x_sve_out_s32(svld1uh_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorUInt16ZeroExtendToInt64_s64_pu16_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svld1uh_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_LoadVectorUInt16ZeroExtendToUInt32_u32_pu16_ru32(il2x_sve_neon_u32 a0, void* a1) { return il2x_sve_out_u32(svld1uh_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorUInt16ZeroExtendToUInt64_u64_pu16_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svld1uh_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorUInt32NonFaultingZeroExtendToInt64_s64_pu32_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldnf1uw_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorUInt32NonFaultingZeroExtendToUInt64_u64_pu32_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldnf1uw_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorUInt32ZeroExtendFirstFaulting_s64_pu32_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svldff1uw_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorUInt32ZeroExtendFirstFaulting_u64_pu32_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svldff1uw_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_LoadVectorUInt32ZeroExtendToInt64_s64_pu32_rs64(il2x_sve_neon_s64 a0, void* a1) { return il2x_sve_out_s64(svld1uw_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_LoadVectorUInt32ZeroExtendToUInt64_u64_pu32_ru64(il2x_sve_neon_u64 a0, void* a1) { return il2x_sve_out_u64(svld1uw_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_MultiplyAddRotateComplex_f64_f64_f64_nu8_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_f64(svcmla_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2), 0)); case 1: return il2x_sve_out_f64(svcmla_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2), 90)); case 2: return il2x_sve_out_f64(svcmla_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2), 180)); default: return il2x_sve_out_f64(svcmla_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_MultiplyAddRotateComplex_f32_f32_f32_nu8_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_f32(svcmla_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 0)); case 1: return il2x_sve_out_f32(svcmla_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 90)); case 2: return il2x_sve_out_f32(svcmla_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 180)); default: return il2x_sve_out_f32(svcmla_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_MultiplyAddRotateComplexBySelectedScalar_f32_f32_f32_nu8_nu8_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2, int a3, int a4) { switch (a3 * 4 + a4) { case 0: return il2x_sve_out_f32(svcmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 0, 0)); case 1: return il2x_sve_out_f32(svcmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 0, 90)); case 2: return il2x_sve_out_f32(svcmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 0, 180)); case 3: return il2x_sve_out_f32(svcmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 0, 270)); case 4: return il2x_sve_out_f32(svcmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 1, 0)); case 5: return il2x_sve_out_f32(svcmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 1, 90)); case 6: return il2x_sve_out_f32(svcmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 1, 180)); default: return il2x_sve_out_f32(svcmla_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2), 1, 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_MultiplyBySelectedScalar_f64_f64_nu8_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_f64(svmul_lane(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 0)); default: return il2x_sve_out_f64(svmul_lane(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 1)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_MultiplyBySelectedScalar_f32_f32_nu8_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_f32(svmul_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 0)); case 1: return il2x_sve_out_f32(svmul_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 1)); case 2: return il2x_sve_out_f32(svmul_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 2)); default: return il2x_sve_out_f32(svmul_lane(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 3)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_MultiplyExtended_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svmulx_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_MultiplyExtended_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svmulx_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_PopCount_u8_ru8(il2x_sve_neon_u8 a0) { return il2x_sve_out_u8(svcnt_x(svptrue_b8(), il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_PopCount_f64_ru64(il2x_sve_neon_f64 a0) { return il2x_sve_out_u64(svcnt_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_PopCount_f32_ru32(il2x_sve_neon_f32 a0) { return il2x_sve_out_u32(svcnt_x(svptrue_b32(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_PopCount_s32_ru32(il2x_sve_neon_s32 a0) { return il2x_sve_out_u32(svcnt_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_PopCount_s64_ru64(il2x_sve_neon_s64 a0) { return il2x_sve_out_u64(svcnt_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_PopCount_s8_ru8(il2x_sve_neon_s8 a0) { return il2x_sve_out_u8(svcnt_x(svptrue_b8(), il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_PopCount_s16_ru16(il2x_sve_neon_s16 a0) { return il2x_sve_out_u16(svcnt_x(svptrue_b16(), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_PopCount_u32_ru32(il2x_sve_neon_u32 a0) { return il2x_sve_out_u32(svcnt_x(svptrue_b32(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_PopCount_u64_ru64(il2x_sve_neon_u64 a0) { return il2x_sve_out_u64(svcnt_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_PopCount_u16_ru16(il2x_sve_neon_u16 a0) { return il2x_sve_out_u16(svcnt_x(svptrue_b16(), il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE void il2x_svx_Prefetch16Bit_u16_pv_i_rv(il2x_sve_neon_u16 a0, void* a1, int a2) { switch (a2) { case 0: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PLDL1KEEP); break; case 1: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PLDL1STRM); break; case 2: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PLDL2KEEP); break; case 3: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PLDL2STRM); break; case 4: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PLDL3KEEP); break; case 5: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PLDL3STRM); break; case 8: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PSTL1KEEP); break; case 9: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PSTL1STRM); break; case 10: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PSTL2KEEP); break; case 11: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PSTL2STRM); break; case 12: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PSTL3KEEP); break; case 13: svprfh(il2x_sve_mask_u16(a0), (const void*)a1, SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_Prefetch32Bit_u32_pv_i_rv(il2x_sve_neon_u32 a0, void* a1, int a2) { switch (a2) { case 0: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PLDL1KEEP); break; case 1: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PLDL1STRM); break; case 2: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PLDL2KEEP); break; case 3: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PLDL2STRM); break; case 4: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PLDL3KEEP); break; case 5: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PLDL3STRM); break; case 8: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PSTL1KEEP); break; case 9: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PSTL1STRM); break; case 10: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PSTL2KEEP); break; case 11: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PSTL2STRM); break; case 12: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PSTL3KEEP); break; case 13: svprfw(il2x_sve_mask_u32(a0), (const void*)a1, SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_Prefetch64Bit_u64_pv_i_rv(il2x_sve_neon_u64 a0, void* a1, int a2) { switch (a2) { case 0: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PLDL1KEEP); break; case 1: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PLDL1STRM); break; case 2: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PLDL2KEEP); break; case 3: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PLDL2STRM); break; case 4: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PLDL3KEEP); break; case 5: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PLDL3STRM); break; case 8: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PSTL1KEEP); break; case 9: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PSTL1STRM); break; case 10: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PSTL2KEEP); break; case 11: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PSTL2STRM); break; case 12: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PSTL3KEEP); break; case 13: svprfd(il2x_sve_mask_u64(a0), (const void*)a1, SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE void il2x_svx_Prefetch8Bit_u8_pv_i_rv(il2x_sve_neon_u8 a0, void* a1, int a2) { switch (a2) { case 0: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PLDL1KEEP); break; case 1: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PLDL1STRM); break; case 2: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PLDL2KEEP); break; case 3: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PLDL2STRM); break; case 4: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PLDL3KEEP); break; case 5: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PLDL3STRM); break; case 8: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PSTL1KEEP); break; case 9: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PSTL1STRM); break; case 10: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PSTL2KEEP); break; case 11: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PSTL2STRM); break; case 12: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PSTL3KEEP); break; case 13: svprfb(il2x_sve_mask_u8(a0), (const void*)a1, SV_PSTL3STRM); break; default: break; } }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ReciprocalEstimate_f64_rf64(il2x_sve_neon_f64 a0) { return il2x_sve_out_f64(svrecpe(il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ReciprocalEstimate_f32_rf32(il2x_sve_neon_f32 a0) { return il2x_sve_out_f32(svrecpe(il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ReciprocalExponent_f64_rf64(il2x_sve_neon_f64 a0) { return il2x_sve_out_f64(svrecpx_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ReciprocalExponent_f32_rf32(il2x_sve_neon_f32 a0) { return il2x_sve_out_f32(svrecpx_x(svptrue_b32(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ReciprocalSqrtEstimate_f64_rf64(il2x_sve_neon_f64 a0) { return il2x_sve_out_f64(svrsqrte(il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ReciprocalSqrtEstimate_f32_rf32(il2x_sve_neon_f32 a0) { return il2x_sve_out_f32(svrsqrte(il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ReciprocalSqrtStep_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svrsqrts(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ReciprocalSqrtStep_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svrsqrts(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ReciprocalStep_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svrecps(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ReciprocalStep_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svrecps(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_ReverseBits_u8_ru8(il2x_sve_neon_u8 a0) { return il2x_sve_out_u8(svrbit_x(svptrue_b8(), il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ReverseBits_s32_rs32(il2x_sve_neon_s32 a0) { return il2x_sve_out_s32(svrbit_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ReverseBits_s64_rs64(il2x_sve_neon_s64 a0) { return il2x_sve_out_s64(svrbit_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ReverseBits_s8_rs8(il2x_sve_neon_s8 a0) { return il2x_sve_out_s8(svrbit_x(svptrue_b8(), il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ReverseBits_s16_rs16(il2x_sve_neon_s16 a0) { return il2x_sve_out_s16(svrbit_x(svptrue_b16(), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ReverseBits_u32_ru32(il2x_sve_neon_u32 a0) { return il2x_sve_out_u32(svrbit_x(svptrue_b32(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ReverseBits_u64_ru64(il2x_sve_neon_u64 a0) { return il2x_sve_out_u64(svrbit_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ReverseBits_u16_ru16(il2x_sve_neon_u16 a0) { return il2x_sve_out_u16(svrbit_x(svptrue_b16(), il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_ReverseElement_u8_ru8(il2x_sve_neon_u8 a0) { return il2x_sve_out_u8(svrev(il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ReverseElement_f64_rf64(il2x_sve_neon_f64 a0) { return il2x_sve_out_f64(svrev(il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ReverseElement_f32_rf32(il2x_sve_neon_f32 a0) { return il2x_sve_out_f32(svrev(il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ReverseElement_s32_rs32(il2x_sve_neon_s32 a0) { return il2x_sve_out_s32(svrev(il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ReverseElement_s64_rs64(il2x_sve_neon_s64 a0) { return il2x_sve_out_s64(svrev(il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ReverseElement_s8_rs8(il2x_sve_neon_s8 a0) { return il2x_sve_out_s8(svrev(il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ReverseElement_s16_rs16(il2x_sve_neon_s16 a0) { return il2x_sve_out_s16(svrev(il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ReverseElement_u32_ru32(il2x_sve_neon_u32 a0) { return il2x_sve_out_u32(svrev(il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ReverseElement_u64_ru64(il2x_sve_neon_u64 a0) { return il2x_sve_out_u64(svrev(il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ReverseElement_u16_ru16(il2x_sve_neon_u16 a0) { return il2x_sve_out_u16(svrev(il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ReverseElement16_s32_rs32(il2x_sve_neon_s32 a0) { return il2x_sve_out_s32(svrevh_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ReverseElement16_s64_rs64(il2x_sve_neon_s64 a0) { return il2x_sve_out_s64(svrevh_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ReverseElement16_u32_ru32(il2x_sve_neon_u32 a0) { return il2x_sve_out_u32(svrevh_x(svptrue_b32(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ReverseElement16_u64_ru64(il2x_sve_neon_u64 a0) { return il2x_sve_out_u64(svrevh_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ReverseElement32_s64_rs64(il2x_sve_neon_s64 a0) { return il2x_sve_out_s64(svrevw_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ReverseElement32_u64_ru64(il2x_sve_neon_u64 a0) { return il2x_sve_out_u64(svrevw_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ReverseElement8_s32_rs32(il2x_sve_neon_s32 a0) { return il2x_sve_out_s32(svrevb_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ReverseElement8_s64_rs64(il2x_sve_neon_s64 a0) { return il2x_sve_out_s64(svrevb_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ReverseElement8_s16_rs16(il2x_sve_neon_s16 a0) { return il2x_sve_out_s16(svrevb_x(svptrue_b16(), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ReverseElement8_u32_ru32(il2x_sve_neon_u32 a0) { return il2x_sve_out_u32(svrevb_x(svptrue_b32(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ReverseElement8_u64_ru64(il2x_sve_neon_u64 a0) { return il2x_sve_out_u64(svrevb_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ReverseElement8_u16_ru16(il2x_sve_neon_u16 a0) { return il2x_sve_out_u16(svrevb_x(svptrue_b16(), il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_RoundAwayFromZero_f64_rf64(il2x_sve_neon_f64 a0) { return il2x_sve_out_f64(svrinta_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_RoundAwayFromZero_f32_rf32(il2x_sve_neon_f32 a0) { return il2x_sve_out_f32(svrinta_x(svptrue_b32(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_RoundToNearest_f64_rf64(il2x_sve_neon_f64 a0) { return il2x_sve_out_f64(svrintn_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_RoundToNearest_f32_rf32(il2x_sve_neon_f32 a0) { return il2x_sve_out_f32(svrintn_x(svptrue_b32(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_RoundToNegativeInfinity_f64_rf64(il2x_sve_neon_f64 a0) { return il2x_sve_out_f64(svrintm_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_RoundToNegativeInfinity_f32_rf32(il2x_sve_neon_f32 a0) { return il2x_sve_out_f32(svrintm_x(svptrue_b32(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_RoundToPositiveInfinity_f64_rf64(il2x_sve_neon_f64 a0) { return il2x_sve_out_f64(svrintp_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_RoundToPositiveInfinity_f32_rf32(il2x_sve_neon_f32 a0) { return il2x_sve_out_f32(svrintp_x(svptrue_b32(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_RoundToZero_f64_rf64(il2x_sve_neon_f64 a0) { return il2x_sve_out_f64(svrintz_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_RoundToZero_f32_rf32(il2x_sve_neon_f32 a0) { return il2x_sve_out_f32(svrintz_x(svptrue_b32(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_SaturatingDecrementByActiveElementCount_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svqdecp(il2x_sve_in_s32(a0), il2x_sve_mask_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_SaturatingDecrementByActiveElementCount_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svqdecp(il2x_sve_in_s64(a0), il2x_sve_mask_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_SaturatingDecrementByActiveElementCount_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svqdecp(il2x_sve_in_s16(a0), il2x_sve_mask_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_SaturatingDecrementByActiveElementCount_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svqdecp(il2x_sve_in_u32(a0), il2x_sve_mask_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_SaturatingDecrementByActiveElementCount_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svqdecp(il2x_sve_in_u64(a0), il2x_sve_mask_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_SaturatingDecrementByActiveElementCount_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svqdecp(il2x_sve_in_u16(a0), il2x_sve_mask_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingDecrementByActiveElementCount_ns32_u8_rns64(il2x_sve_scalar_s32 a0, il2x_sve_neon_u8 a1) { return svqdecp_b8(a0, il2x_sve_mask_u8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingDecrementByActiveElementCount_ns32_u32_rns64(il2x_sve_scalar_s32 a0, il2x_sve_neon_u32 a1) { return svqdecp_b32(a0, il2x_sve_mask_u32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingDecrementByActiveElementCount_ns32_u64_rns64(il2x_sve_scalar_s32 a0, il2x_sve_neon_u64 a1) { return svqdecp_b64(a0, il2x_sve_mask_u64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingDecrementByActiveElementCount_ns32_u16_rns64(il2x_sve_scalar_s32 a0, il2x_sve_neon_u16 a1) { return svqdecp_b16(a0, il2x_sve_mask_u16(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingDecrementByActiveElementCount_ns64_u8_rns64(il2x_sve_scalar_s64 a0, il2x_sve_neon_u8 a1) { return svqdecp_b8(a0, il2x_sve_mask_u8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingDecrementByActiveElementCount_ns64_u32_rns64(il2x_sve_scalar_s64 a0, il2x_sve_neon_u32 a1) { return svqdecp_b32(a0, il2x_sve_mask_u32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingDecrementByActiveElementCount_ns64_u64_rns64(il2x_sve_scalar_s64 a0, il2x_sve_neon_u64 a1) { return svqdecp_b64(a0, il2x_sve_mask_u64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingDecrementByActiveElementCount_ns64_u16_rns64(il2x_sve_scalar_s64 a0, il2x_sve_neon_u16 a1) { return svqdecp_b16(a0, il2x_sve_mask_u16(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingDecrementByActiveElementCount_nu32_u8_rnu64(il2x_sve_scalar_u32 a0, il2x_sve_neon_u8 a1) { return svqdecp_b8(a0, il2x_sve_mask_u8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingDecrementByActiveElementCount_nu32_u32_rnu64(il2x_sve_scalar_u32 a0, il2x_sve_neon_u32 a1) { return svqdecp_b32(a0, il2x_sve_mask_u32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingDecrementByActiveElementCount_nu32_u64_rnu64(il2x_sve_scalar_u32 a0, il2x_sve_neon_u64 a1) { return svqdecp_b64(a0, il2x_sve_mask_u64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingDecrementByActiveElementCount_nu32_u16_rnu64(il2x_sve_scalar_u32 a0, il2x_sve_neon_u16 a1) { return svqdecp_b16(a0, il2x_sve_mask_u16(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingDecrementByActiveElementCount_nu64_u8_rnu64(il2x_sve_scalar_u64 a0, il2x_sve_neon_u8 a1) { return svqdecp_b8(a0, il2x_sve_mask_u8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingDecrementByActiveElementCount_nu64_u32_rnu64(il2x_sve_scalar_u64 a0, il2x_sve_neon_u32 a1) { return svqdecp_b32(a0, il2x_sve_mask_u32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingDecrementByActiveElementCount_nu64_u64_rnu64(il2x_sve_scalar_u64 a0, il2x_sve_neon_u64 a1) { return svqdecp_b64(a0, il2x_sve_mask_u64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingDecrementByActiveElementCount_nu64_u16_rnu64(il2x_sve_scalar_u64 a0, il2x_sve_neon_u16 a1) { return svqdecp_b16(a0, il2x_sve_mask_u16(a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_SaturatingIncrementByActiveElementCount_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svqincp(il2x_sve_in_s32(a0), il2x_sve_mask_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_SaturatingIncrementByActiveElementCount_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svqincp(il2x_sve_in_s64(a0), il2x_sve_mask_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_SaturatingIncrementByActiveElementCount_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svqincp(il2x_sve_in_s16(a0), il2x_sve_mask_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_SaturatingIncrementByActiveElementCount_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svqincp(il2x_sve_in_u32(a0), il2x_sve_mask_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_SaturatingIncrementByActiveElementCount_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svqincp(il2x_sve_in_u64(a0), il2x_sve_mask_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_SaturatingIncrementByActiveElementCount_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svqincp(il2x_sve_in_u16(a0), il2x_sve_mask_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingIncrementByActiveElementCount_ns32_u8_rns64(il2x_sve_scalar_s32 a0, il2x_sve_neon_u8 a1) { return svqincp_b8(a0, il2x_sve_mask_u8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingIncrementByActiveElementCount_ns32_u32_rns64(il2x_sve_scalar_s32 a0, il2x_sve_neon_u32 a1) { return svqincp_b32(a0, il2x_sve_mask_u32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingIncrementByActiveElementCount_ns32_u64_rns64(il2x_sve_scalar_s32 a0, il2x_sve_neon_u64 a1) { return svqincp_b64(a0, il2x_sve_mask_u64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingIncrementByActiveElementCount_ns32_u16_rns64(il2x_sve_scalar_s32 a0, il2x_sve_neon_u16 a1) { return svqincp_b16(a0, il2x_sve_mask_u16(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingIncrementByActiveElementCount_ns64_u8_rns64(il2x_sve_scalar_s64 a0, il2x_sve_neon_u8 a1) { return svqincp_b8(a0, il2x_sve_mask_u8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingIncrementByActiveElementCount_ns64_u32_rns64(il2x_sve_scalar_s64 a0, il2x_sve_neon_u32 a1) { return svqincp_b32(a0, il2x_sve_mask_u32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingIncrementByActiveElementCount_ns64_u64_rns64(il2x_sve_scalar_s64 a0, il2x_sve_neon_u64 a1) { return svqincp_b64(a0, il2x_sve_mask_u64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_s64 il2x_svx_SaturatingIncrementByActiveElementCount_ns64_u16_rns64(il2x_sve_scalar_s64 a0, il2x_sve_neon_u16 a1) { return svqincp_b16(a0, il2x_sve_mask_u16(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingIncrementByActiveElementCount_nu32_u8_rnu64(il2x_sve_scalar_u32 a0, il2x_sve_neon_u8 a1) { return svqincp_b8(a0, il2x_sve_mask_u8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingIncrementByActiveElementCount_nu32_u32_rnu64(il2x_sve_scalar_u32 a0, il2x_sve_neon_u32 a1) { return svqincp_b32(a0, il2x_sve_mask_u32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingIncrementByActiveElementCount_nu32_u64_rnu64(il2x_sve_scalar_u32 a0, il2x_sve_neon_u64 a1) { return svqincp_b64(a0, il2x_sve_mask_u64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingIncrementByActiveElementCount_nu32_u16_rnu64(il2x_sve_scalar_u32 a0, il2x_sve_neon_u16 a1) { return svqincp_b16(a0, il2x_sve_mask_u16(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingIncrementByActiveElementCount_nu64_u8_rnu64(il2x_sve_scalar_u64 a0, il2x_sve_neon_u8 a1) { return svqincp_b8(a0, il2x_sve_mask_u8(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingIncrementByActiveElementCount_nu64_u32_rnu64(il2x_sve_scalar_u64 a0, il2x_sve_neon_u32 a1) { return svqincp_b32(a0, il2x_sve_mask_u32(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingIncrementByActiveElementCount_nu64_u64_rnu64(il2x_sve_scalar_u64 a0, il2x_sve_neon_u64 a1) { return svqincp_b64(a0, il2x_sve_mask_u64(a1)); }
IL2X_SIMD_INLINE il2x_sve_scalar_u64 il2x_svx_SaturatingIncrementByActiveElementCount_nu64_u16_rnu64(il2x_sve_scalar_u64 a0, il2x_sve_neon_u16 a1) { return svqincp_b16(a0, il2x_sve_mask_u16(a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_Scale_f64_s64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_f64(svscale_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_Scale_f32_s32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_f32(svscale_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_f64_u64_f64_rv(il2x_sve_neon_f64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_f64 a2) { svst1_scatter(il2x_sve_mask_f64(a0), il2x_sve_in_u64(a1), il2x_sve_in_f64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_f64_pf64_s64_f64_rv(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_f64 a3) { svst1_scatter_index(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_f64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_f64_pf64_u64_f64_rv(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_f64 a3) { svst1_scatter_index(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_f64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_f32_pf32_s32_f32_rv(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_f32 a3) { svst1_scatter_index(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_s32(a2), il2x_sve_in_f32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_f32_pf32_u32_f32_rv(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_f32 a3) { svst1_scatter_index(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_u32(a2), il2x_sve_in_f32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_s32_ps32_s32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_s32 a3) { svst1_scatter_index(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_s32_ps32_u32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_s32 a3) { svst1_scatter_index(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_s64_u64_s64_rv(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_s64 a2) { svst1_scatter(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_s64_ps64_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svst1_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_s64_ps64_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svst1_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_u32_pu32_s32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_u32 a3) { svst1_scatter_index(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_u32_pu32_u32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_u32 a3) { svst1_scatter_index(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_u64_u64_u64_rv(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { svst1_scatter(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_u64_pu64_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svst1_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter_u64_pu64_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svst1_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitNarrowing_s32_ps16_s32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_s32 a3) { svst1h_scatter_index(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitNarrowing_s32_ps16_u32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_s32 a3) { svst1h_scatter_index(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitNarrowing_s64_u64_s64_rv(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_s64 a2) { svst1h_scatter(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitNarrowing_s64_ps16_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svst1h_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitNarrowing_s64_ps16_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svst1h_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitNarrowing_u32_pu16_s32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_u32 a3) { svst1h_scatter_index(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitNarrowing_u32_pu16_u32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_u32 a3) { svst1h_scatter_index(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitNarrowing_u64_u64_u64_rv(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { svst1h_scatter(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitNarrowing_u64_pu16_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svst1h_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitNarrowing_u64_pu16_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svst1h_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitWithByteOffsetsNarrowing_s32_ps16_s32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_s32 a3) { svst1h_scatter_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitWithByteOffsetsNarrowing_s32_ps16_u32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_s32 a3) { svst1h_scatter_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitWithByteOffsetsNarrowing_s64_ps16_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svst1h_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitWithByteOffsetsNarrowing_s64_ps16_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svst1h_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitWithByteOffsetsNarrowing_u32_pu16_s32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_u32 a3) { svst1h_scatter_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitWithByteOffsetsNarrowing_u32_pu16_u32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_u32 a3) { svst1h_scatter_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitWithByteOffsetsNarrowing_u64_pu16_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svst1h_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter16BitWithByteOffsetsNarrowing_u64_pu16_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svst1h_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter32BitNarrowing_s64_u64_s64_rv(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_s64 a2) { svst1w_scatter(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter32BitNarrowing_s64_ps32_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svst1w_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter32BitNarrowing_s64_ps32_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svst1w_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter32BitNarrowing_u64_u64_u64_rv(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { svst1w_scatter(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter32BitNarrowing_u64_pu32_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svst1w_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter32BitNarrowing_u64_pu32_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svst1w_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter32BitWithByteOffsetsNarrowing_s64_ps32_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svst1w_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter32BitWithByteOffsetsNarrowing_s64_ps32_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svst1w_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter32BitWithByteOffsetsNarrowing_u64_pu32_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svst1w_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter32BitWithByteOffsetsNarrowing_u64_pu32_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svst1w_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter8BitNarrowing_s64_u64_s64_rv(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_s64 a2) { svst1b_scatter(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter8BitNarrowing_u64_u64_u64_rv(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { svst1b_scatter(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter8BitWithByteOffsetsNarrowing_s32_ps8_s32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_s32 a3) { svst1b_scatter_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter8BitWithByteOffsetsNarrowing_s32_ps8_u32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_s32 a3) { svst1b_scatter_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter8BitWithByteOffsetsNarrowing_s64_ps8_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svst1b_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter8BitWithByteOffsetsNarrowing_s64_ps8_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svst1b_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter8BitWithByteOffsetsNarrowing_u32_pu8_s32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_u32 a3) { svst1b_scatter_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter8BitWithByteOffsetsNarrowing_u32_pu8_u32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_u32 a3) { svst1b_scatter_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter8BitWithByteOffsetsNarrowing_u64_pu8_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svst1b_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_Scatter8BitWithByteOffsetsNarrowing_u64_pu8_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svst1b_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_f64_pf64_s64_f64_rv(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_f64 a3) { svst1_scatter_offset(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_f64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_f64_pf64_u64_f64_rv(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_f64 a3) { svst1_scatter_offset(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_f64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_f32_pf32_s32_f32_rv(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_f32 a3) { svst1_scatter_offset(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_s32(a2), il2x_sve_in_f32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_f32_pf32_u32_f32_rv(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_f32 a3) { svst1_scatter_offset(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_u32(a2), il2x_sve_in_f32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_s32_ps32_s32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_s32 a3) { svst1_scatter_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_s32_ps32_u32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_s32 a3) { svst1_scatter_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_s64_ps64_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svst1_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_s64_ps64_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svst1_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_u32_pu32_s32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_s32 a2, il2x_sve_neon_u32 a3) { svst1_scatter_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_u32_pu32_u32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_u32 a3) { svst1_scatter_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_u64_pu64_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svst1_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_ScatterWithByteOffsets_u64_pu64_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svst1_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_svx_SetFfr_u8_rv(il2x_sve_neon_u8 a0) { svwrffr(il2x_sve_mask_u8(a0)); }
IL2X_SIMD_INLINE void il2x_svx_SetFfr_f64_rv(il2x_sve_neon_f64 a0) { svwrffr(il2x_sve_mask_f64(a0)); }
IL2X_SIMD_INLINE void il2x_svx_SetFfr_f32_rv(il2x_sve_neon_f32 a0) { svwrffr(il2x_sve_mask_f32(a0)); }
IL2X_SIMD_INLINE void il2x_svx_SetFfr_s32_rv(il2x_sve_neon_s32 a0) { svwrffr(il2x_sve_mask_s32(a0)); }
IL2X_SIMD_INLINE void il2x_svx_SetFfr_s64_rv(il2x_sve_neon_s64 a0) { svwrffr(il2x_sve_mask_s64(a0)); }
IL2X_SIMD_INLINE void il2x_svx_SetFfr_s8_rv(il2x_sve_neon_s8 a0) { svwrffr(il2x_sve_mask_s8(a0)); }
IL2X_SIMD_INLINE void il2x_svx_SetFfr_s16_rv(il2x_sve_neon_s16 a0) { svwrffr(il2x_sve_mask_s16(a0)); }
IL2X_SIMD_INLINE void il2x_svx_SetFfr_u32_rv(il2x_sve_neon_u32 a0) { svwrffr(il2x_sve_mask_u32(a0)); }
IL2X_SIMD_INLINE void il2x_svx_SetFfr_u64_rv(il2x_sve_neon_u64 a0) { svwrffr(il2x_sve_mask_u64(a0)); }
IL2X_SIMD_INLINE void il2x_svx_SetFfr_u16_rv(il2x_sve_neon_u16 a0) { svwrffr(il2x_sve_mask_u16(a0)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ShiftRightArithmeticForDivide_s32_nu8_rs32(il2x_sve_neon_s32 a0, int a1) { switch (a1) { case 1: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 1)); case 2: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 2)); case 3: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 3)); case 4: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 4)); case 5: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 5)); case 6: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 6)); case 7: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 7)); case 8: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 8)); case 9: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 9)); case 10: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 10)); case 11: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 11)); case 12: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 12)); case 13: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 13)); case 14: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 14)); case 15: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 15)); case 16: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 16)); case 17: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 17)); case 18: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 18)); case 19: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 19)); case 20: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 20)); case 21: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 21)); case 22: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 22)); case 23: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 23)); case 24: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 24)); case 25: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 25)); case 26: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 26)); case 27: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 27)); case 28: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 28)); case 29: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 29)); case 30: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 30)); case 31: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 31)); default: return il2x_sve_out_s32(svasrd_x(svptrue_b32(), il2x_sve_in_s32(a0), 32)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ShiftRightArithmeticForDivide_s64_nu8_rs64(il2x_sve_neon_s64 a0, int a1) { switch (a1) { case 1: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 1)); case 2: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 2)); case 3: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 3)); case 4: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 4)); case 5: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 5)); case 6: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 6)); case 7: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 7)); case 8: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 8)); case 9: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 9)); case 10: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 10)); case 11: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 11)); case 12: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 12)); case 13: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 13)); case 14: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 14)); case 15: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 15)); case 16: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 16)); case 17: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 17)); case 18: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 18)); case 19: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 19)); case 20: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 20)); case 21: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 21)); case 22: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 22)); case 23: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 23)); case 24: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 24)); case 25: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 25)); case 26: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 26)); case 27: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 27)); case 28: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 28)); case 29: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 29)); case 30: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 30)); case 31: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 31)); case 32: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 32)); case 33: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 33)); case 34: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 34)); case 35: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 35)); case 36: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 36)); case 37: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 37)); case 38: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 38)); case 39: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 39)); case 40: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 40)); case 41: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 41)); case 42: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 42)); case 43: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 43)); case 44: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 44)); case 45: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 45)); case 46: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 46)); case 47: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 47)); case 48: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 48)); case 49: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 49)); case 50: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 50)); case 51: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 51)); case 52: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 52)); case 53: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 53)); case 54: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 54)); case 55: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 55)); case 56: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 56)); case 57: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 57)); case 58: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 58)); case 59: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 59)); case 60: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 60)); case 61: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 61)); case 62: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 62)); case 63: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 63)); default: return il2x_sve_out_s64(svasrd_x(svptrue_b64(), il2x_sve_in_s64(a0), 64)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ShiftRightArithmeticForDivide_s8_nu8_rs8(il2x_sve_neon_s8 a0, int a1) { switch (a1) { case 1: return il2x_sve_out_s8(svasrd_x(svptrue_b8(), il2x_sve_in_s8(a0), 1)); case 2: return il2x_sve_out_s8(svasrd_x(svptrue_b8(), il2x_sve_in_s8(a0), 2)); case 3: return il2x_sve_out_s8(svasrd_x(svptrue_b8(), il2x_sve_in_s8(a0), 3)); case 4: return il2x_sve_out_s8(svasrd_x(svptrue_b8(), il2x_sve_in_s8(a0), 4)); case 5: return il2x_sve_out_s8(svasrd_x(svptrue_b8(), il2x_sve_in_s8(a0), 5)); case 6: return il2x_sve_out_s8(svasrd_x(svptrue_b8(), il2x_sve_in_s8(a0), 6)); case 7: return il2x_sve_out_s8(svasrd_x(svptrue_b8(), il2x_sve_in_s8(a0), 7)); default: return il2x_sve_out_s8(svasrd_x(svptrue_b8(), il2x_sve_in_s8(a0), 8)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ShiftRightArithmeticForDivide_s16_nu8_rs16(il2x_sve_neon_s16 a0, int a1) { switch (a1) { case 1: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 1)); case 2: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 2)); case 3: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 3)); case 4: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 4)); case 5: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 5)); case 6: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 6)); case 7: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 7)); case 8: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 8)); case 9: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 9)); case 10: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 10)); case 11: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 11)); case 12: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 12)); case 13: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 13)); case 14: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 14)); case 15: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 15)); default: return il2x_sve_out_s16(svasrd_x(svptrue_b16(), il2x_sve_in_s16(a0), 16)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_SignExtend16_s32_rs32(il2x_sve_neon_s32 a0) { return il2x_sve_out_s32(svexth_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_SignExtend16_s64_rs64(il2x_sve_neon_s64 a0) { return il2x_sve_out_s64(svexth_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_SignExtend32_s64_rs64(il2x_sve_neon_s64 a0) { return il2x_sve_out_s64(svextw_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_SignExtend8_s32_rs32(il2x_sve_neon_s32 a0) { return il2x_sve_out_s32(svextb_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_SignExtend8_s64_rs64(il2x_sve_neon_s64 a0) { return il2x_sve_out_s64(svextb_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_SignExtend8_s16_rs16(il2x_sve_neon_s16 a0) { return il2x_sve_out_s16(svextb_x(svptrue_b16(), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_SignExtendWideningLower_s32_rs64(il2x_sve_neon_s32 a0) { return il2x_sve_out_s64(svunpklo_s64(il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_SignExtendWideningLower_s8_rs16(il2x_sve_neon_s8 a0) { return il2x_sve_out_s16(svunpklo_s16(il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_SignExtendWideningLower_s16_rs32(il2x_sve_neon_s16 a0) { return il2x_sve_out_s32(svunpklo_s32(il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_SignExtendWideningUpper_s32_rs64(il2x_sve_neon_s32 a0) { return il2x_sve_out_s64(svunpkhi_s64(il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_SignExtendWideningUpper_s8_rs16(il2x_sve_neon_s8 a0) { return il2x_sve_out_s16(svunpkhi_s16(il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_SignExtendWideningUpper_s16_rs32(il2x_sve_neon_s16 a0) { return il2x_sve_out_s32(svunpkhi_s32(il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_Splice_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(svsplice(il2x_sve_mask_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_Splice_f64_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_f64 a2) { return il2x_sve_out_f64(svsplice(il2x_sve_mask_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_f64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_Splice_f32_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_f32 a2) { return il2x_sve_out_f32(svsplice(il2x_sve_mask_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_f32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_Splice_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svsplice(il2x_sve_mask_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_Splice_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svsplice(il2x_sve_mask_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_Splice_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(svsplice(il2x_sve_mask_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_Splice_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(svsplice(il2x_sve_mask_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_Splice_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svsplice(il2x_sve_mask_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_Splice_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svsplice(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_Splice_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(svsplice(il2x_sve_mask_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE void il2x_svx_st4_u8(il2x_sve_neon_u8 mask, void* at, il2x_sve_neon_u8 v0, il2x_sve_neon_u8 v1, il2x_sve_neon_u8 v2, il2x_sve_neon_u8 v3) { svst4(il2x_sve_mask_u8(mask), (il2x_sve_scalar_u8*)at, svcreate4_u8(il2x_sve_in_u8(v0), il2x_sve_in_u8(v1), il2x_sve_in_u8(v2), il2x_sve_in_u8(v3))); }
IL2X_SIMD_INLINE void il2x_svx_st3_u8(il2x_sve_neon_u8 mask, void* at, il2x_sve_neon_u8 v0, il2x_sve_neon_u8 v1, il2x_sve_neon_u8 v2) { svst3(il2x_sve_mask_u8(mask), (il2x_sve_scalar_u8*)at, svcreate3_u8(il2x_sve_in_u8(v0), il2x_sve_in_u8(v1), il2x_sve_in_u8(v2))); }
IL2X_SIMD_INLINE void il2x_svx_st2_u8(il2x_sve_neon_u8 mask, void* at, il2x_sve_neon_u8 v0, il2x_sve_neon_u8 v1) { svst2(il2x_sve_mask_u8(mask), (il2x_sve_scalar_u8*)at, svcreate2_u8(il2x_sve_in_u8(v0), il2x_sve_in_u8(v1))); }
IL2X_SIMD_INLINE void il2x_svx_st4_f64(il2x_sve_neon_f64 mask, void* at, il2x_sve_neon_f64 v0, il2x_sve_neon_f64 v1, il2x_sve_neon_f64 v2, il2x_sve_neon_f64 v3) { svst4(il2x_sve_mask_f64(mask), (il2x_sve_scalar_f64*)at, svcreate4_f64(il2x_sve_in_f64(v0), il2x_sve_in_f64(v1), il2x_sve_in_f64(v2), il2x_sve_in_f64(v3))); }
IL2X_SIMD_INLINE void il2x_svx_st3_f64(il2x_sve_neon_f64 mask, void* at, il2x_sve_neon_f64 v0, il2x_sve_neon_f64 v1, il2x_sve_neon_f64 v2) { svst3(il2x_sve_mask_f64(mask), (il2x_sve_scalar_f64*)at, svcreate3_f64(il2x_sve_in_f64(v0), il2x_sve_in_f64(v1), il2x_sve_in_f64(v2))); }
IL2X_SIMD_INLINE void il2x_svx_st2_f64(il2x_sve_neon_f64 mask, void* at, il2x_sve_neon_f64 v0, il2x_sve_neon_f64 v1) { svst2(il2x_sve_mask_f64(mask), (il2x_sve_scalar_f64*)at, svcreate2_f64(il2x_sve_in_f64(v0), il2x_sve_in_f64(v1))); }
IL2X_SIMD_INLINE void il2x_svx_st4_f32(il2x_sve_neon_f32 mask, void* at, il2x_sve_neon_f32 v0, il2x_sve_neon_f32 v1, il2x_sve_neon_f32 v2, il2x_sve_neon_f32 v3) { svst4(il2x_sve_mask_f32(mask), (il2x_sve_scalar_f32*)at, svcreate4_f32(il2x_sve_in_f32(v0), il2x_sve_in_f32(v1), il2x_sve_in_f32(v2), il2x_sve_in_f32(v3))); }
IL2X_SIMD_INLINE void il2x_svx_st3_f32(il2x_sve_neon_f32 mask, void* at, il2x_sve_neon_f32 v0, il2x_sve_neon_f32 v1, il2x_sve_neon_f32 v2) { svst3(il2x_sve_mask_f32(mask), (il2x_sve_scalar_f32*)at, svcreate3_f32(il2x_sve_in_f32(v0), il2x_sve_in_f32(v1), il2x_sve_in_f32(v2))); }
IL2X_SIMD_INLINE void il2x_svx_st2_f32(il2x_sve_neon_f32 mask, void* at, il2x_sve_neon_f32 v0, il2x_sve_neon_f32 v1) { svst2(il2x_sve_mask_f32(mask), (il2x_sve_scalar_f32*)at, svcreate2_f32(il2x_sve_in_f32(v0), il2x_sve_in_f32(v1))); }
IL2X_SIMD_INLINE void il2x_svx_st4_s32(il2x_sve_neon_s32 mask, void* at, il2x_sve_neon_s32 v0, il2x_sve_neon_s32 v1, il2x_sve_neon_s32 v2, il2x_sve_neon_s32 v3) { svst4(il2x_sve_mask_s32(mask), (il2x_sve_scalar_s32*)at, svcreate4_s32(il2x_sve_in_s32(v0), il2x_sve_in_s32(v1), il2x_sve_in_s32(v2), il2x_sve_in_s32(v3))); }
IL2X_SIMD_INLINE void il2x_svx_st3_s32(il2x_sve_neon_s32 mask, void* at, il2x_sve_neon_s32 v0, il2x_sve_neon_s32 v1, il2x_sve_neon_s32 v2) { svst3(il2x_sve_mask_s32(mask), (il2x_sve_scalar_s32*)at, svcreate3_s32(il2x_sve_in_s32(v0), il2x_sve_in_s32(v1), il2x_sve_in_s32(v2))); }
IL2X_SIMD_INLINE void il2x_svx_st2_s32(il2x_sve_neon_s32 mask, void* at, il2x_sve_neon_s32 v0, il2x_sve_neon_s32 v1) { svst2(il2x_sve_mask_s32(mask), (il2x_sve_scalar_s32*)at, svcreate2_s32(il2x_sve_in_s32(v0), il2x_sve_in_s32(v1))); }
IL2X_SIMD_INLINE void il2x_svx_st4_s64(il2x_sve_neon_s64 mask, void* at, il2x_sve_neon_s64 v0, il2x_sve_neon_s64 v1, il2x_sve_neon_s64 v2, il2x_sve_neon_s64 v3) { svst4(il2x_sve_mask_s64(mask), (il2x_sve_scalar_s64*)at, svcreate4_s64(il2x_sve_in_s64(v0), il2x_sve_in_s64(v1), il2x_sve_in_s64(v2), il2x_sve_in_s64(v3))); }
IL2X_SIMD_INLINE void il2x_svx_st3_s64(il2x_sve_neon_s64 mask, void* at, il2x_sve_neon_s64 v0, il2x_sve_neon_s64 v1, il2x_sve_neon_s64 v2) { svst3(il2x_sve_mask_s64(mask), (il2x_sve_scalar_s64*)at, svcreate3_s64(il2x_sve_in_s64(v0), il2x_sve_in_s64(v1), il2x_sve_in_s64(v2))); }
IL2X_SIMD_INLINE void il2x_svx_st2_s64(il2x_sve_neon_s64 mask, void* at, il2x_sve_neon_s64 v0, il2x_sve_neon_s64 v1) { svst2(il2x_sve_mask_s64(mask), (il2x_sve_scalar_s64*)at, svcreate2_s64(il2x_sve_in_s64(v0), il2x_sve_in_s64(v1))); }
IL2X_SIMD_INLINE void il2x_svx_st4_s8(il2x_sve_neon_s8 mask, void* at, il2x_sve_neon_s8 v0, il2x_sve_neon_s8 v1, il2x_sve_neon_s8 v2, il2x_sve_neon_s8 v3) { svst4(il2x_sve_mask_s8(mask), (il2x_sve_scalar_s8*)at, svcreate4_s8(il2x_sve_in_s8(v0), il2x_sve_in_s8(v1), il2x_sve_in_s8(v2), il2x_sve_in_s8(v3))); }
IL2X_SIMD_INLINE void il2x_svx_st3_s8(il2x_sve_neon_s8 mask, void* at, il2x_sve_neon_s8 v0, il2x_sve_neon_s8 v1, il2x_sve_neon_s8 v2) { svst3(il2x_sve_mask_s8(mask), (il2x_sve_scalar_s8*)at, svcreate3_s8(il2x_sve_in_s8(v0), il2x_sve_in_s8(v1), il2x_sve_in_s8(v2))); }
IL2X_SIMD_INLINE void il2x_svx_st2_s8(il2x_sve_neon_s8 mask, void* at, il2x_sve_neon_s8 v0, il2x_sve_neon_s8 v1) { svst2(il2x_sve_mask_s8(mask), (il2x_sve_scalar_s8*)at, svcreate2_s8(il2x_sve_in_s8(v0), il2x_sve_in_s8(v1))); }
IL2X_SIMD_INLINE void il2x_svx_st4_s16(il2x_sve_neon_s16 mask, void* at, il2x_sve_neon_s16 v0, il2x_sve_neon_s16 v1, il2x_sve_neon_s16 v2, il2x_sve_neon_s16 v3) { svst4(il2x_sve_mask_s16(mask), (il2x_sve_scalar_s16*)at, svcreate4_s16(il2x_sve_in_s16(v0), il2x_sve_in_s16(v1), il2x_sve_in_s16(v2), il2x_sve_in_s16(v3))); }
IL2X_SIMD_INLINE void il2x_svx_st3_s16(il2x_sve_neon_s16 mask, void* at, il2x_sve_neon_s16 v0, il2x_sve_neon_s16 v1, il2x_sve_neon_s16 v2) { svst3(il2x_sve_mask_s16(mask), (il2x_sve_scalar_s16*)at, svcreate3_s16(il2x_sve_in_s16(v0), il2x_sve_in_s16(v1), il2x_sve_in_s16(v2))); }
IL2X_SIMD_INLINE void il2x_svx_st2_s16(il2x_sve_neon_s16 mask, void* at, il2x_sve_neon_s16 v0, il2x_sve_neon_s16 v1) { svst2(il2x_sve_mask_s16(mask), (il2x_sve_scalar_s16*)at, svcreate2_s16(il2x_sve_in_s16(v0), il2x_sve_in_s16(v1))); }
IL2X_SIMD_INLINE void il2x_svx_st4_u32(il2x_sve_neon_u32 mask, void* at, il2x_sve_neon_u32 v0, il2x_sve_neon_u32 v1, il2x_sve_neon_u32 v2, il2x_sve_neon_u32 v3) { svst4(il2x_sve_mask_u32(mask), (il2x_sve_scalar_u32*)at, svcreate4_u32(il2x_sve_in_u32(v0), il2x_sve_in_u32(v1), il2x_sve_in_u32(v2), il2x_sve_in_u32(v3))); }
IL2X_SIMD_INLINE void il2x_svx_st3_u32(il2x_sve_neon_u32 mask, void* at, il2x_sve_neon_u32 v0, il2x_sve_neon_u32 v1, il2x_sve_neon_u32 v2) { svst3(il2x_sve_mask_u32(mask), (il2x_sve_scalar_u32*)at, svcreate3_u32(il2x_sve_in_u32(v0), il2x_sve_in_u32(v1), il2x_sve_in_u32(v2))); }
IL2X_SIMD_INLINE void il2x_svx_st2_u32(il2x_sve_neon_u32 mask, void* at, il2x_sve_neon_u32 v0, il2x_sve_neon_u32 v1) { svst2(il2x_sve_mask_u32(mask), (il2x_sve_scalar_u32*)at, svcreate2_u32(il2x_sve_in_u32(v0), il2x_sve_in_u32(v1))); }
IL2X_SIMD_INLINE void il2x_svx_st4_u64(il2x_sve_neon_u64 mask, void* at, il2x_sve_neon_u64 v0, il2x_sve_neon_u64 v1, il2x_sve_neon_u64 v2, il2x_sve_neon_u64 v3) { svst4(il2x_sve_mask_u64(mask), (il2x_sve_scalar_u64*)at, svcreate4_u64(il2x_sve_in_u64(v0), il2x_sve_in_u64(v1), il2x_sve_in_u64(v2), il2x_sve_in_u64(v3))); }
IL2X_SIMD_INLINE void il2x_svx_st3_u64(il2x_sve_neon_u64 mask, void* at, il2x_sve_neon_u64 v0, il2x_sve_neon_u64 v1, il2x_sve_neon_u64 v2) { svst3(il2x_sve_mask_u64(mask), (il2x_sve_scalar_u64*)at, svcreate3_u64(il2x_sve_in_u64(v0), il2x_sve_in_u64(v1), il2x_sve_in_u64(v2))); }
IL2X_SIMD_INLINE void il2x_svx_st2_u64(il2x_sve_neon_u64 mask, void* at, il2x_sve_neon_u64 v0, il2x_sve_neon_u64 v1) { svst2(il2x_sve_mask_u64(mask), (il2x_sve_scalar_u64*)at, svcreate2_u64(il2x_sve_in_u64(v0), il2x_sve_in_u64(v1))); }
IL2X_SIMD_INLINE void il2x_svx_st4_u16(il2x_sve_neon_u16 mask, void* at, il2x_sve_neon_u16 v0, il2x_sve_neon_u16 v1, il2x_sve_neon_u16 v2, il2x_sve_neon_u16 v3) { svst4(il2x_sve_mask_u16(mask), (il2x_sve_scalar_u16*)at, svcreate4_u16(il2x_sve_in_u16(v0), il2x_sve_in_u16(v1), il2x_sve_in_u16(v2), il2x_sve_in_u16(v3))); }
IL2X_SIMD_INLINE void il2x_svx_st3_u16(il2x_sve_neon_u16 mask, void* at, il2x_sve_neon_u16 v0, il2x_sve_neon_u16 v1, il2x_sve_neon_u16 v2) { svst3(il2x_sve_mask_u16(mask), (il2x_sve_scalar_u16*)at, svcreate3_u16(il2x_sve_in_u16(v0), il2x_sve_in_u16(v1), il2x_sve_in_u16(v2))); }
IL2X_SIMD_INLINE void il2x_svx_st2_u16(il2x_sve_neon_u16 mask, void* at, il2x_sve_neon_u16 v0, il2x_sve_neon_u16 v1) { svst2(il2x_sve_mask_u16(mask), (il2x_sve_scalar_u16*)at, svcreate2_u16(il2x_sve_in_u16(v0), il2x_sve_in_u16(v1))); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_s32_ps8_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { svst1b(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s32(a2)); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_s32_ps16_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_s32 a2) { svst1h(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s32(a2)); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_s64_ps32_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { svst1w(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_s64_ps8_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { svst1b(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_s64_ps16_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { svst1h(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_s16_ps8_s16_rv(il2x_sve_neon_s16 a0, void* a1, il2x_sve_neon_s16 a2) { svst1b(il2x_sve_mask_s16(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s16(a2)); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_u32_pu8_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { svst1b(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u32(a2)); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_u32_pu16_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { svst1h(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2)); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_u64_pu8_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { svst1b(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_u64_pu32_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { svst1w(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_u64_pu16_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { svst1h(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE void il2x_svx_StoreNarrowing_u16_pu8_u16_rv(il2x_sve_neon_u16 a0, void* a1, il2x_sve_neon_u16 a2) { svst1b(il2x_sve_mask_u16(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u16(a2)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_TransposeEven_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svtrn1(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_TransposeEven_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svtrn1(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_TransposeEven_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svtrn1(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_TransposeEven_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svtrn1(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_TransposeEven_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svtrn1(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_TransposeEven_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svtrn1(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_TransposeEven_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svtrn1(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_TransposeEven_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svtrn1(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_TransposeEven_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svtrn1(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_TransposeEven_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svtrn1(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_TransposeOdd_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svtrn2(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_TransposeOdd_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svtrn2(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_TransposeOdd_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svtrn2(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_TransposeOdd_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svtrn2(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_TransposeOdd_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svtrn2(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_TransposeOdd_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svtrn2(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_TransposeOdd_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svtrn2(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_TransposeOdd_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svtrn2(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_TransposeOdd_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svtrn2(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_TransposeOdd_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svtrn2(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_TrigonometricMultiplyAddCoefficient_f64_f64_nu8_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_f64(svtmad(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 0)); case 1: return il2x_sve_out_f64(svtmad(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 1)); case 2: return il2x_sve_out_f64(svtmad(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 2)); case 3: return il2x_sve_out_f64(svtmad(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 3)); case 4: return il2x_sve_out_f64(svtmad(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 4)); case 5: return il2x_sve_out_f64(svtmad(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 5)); case 6: return il2x_sve_out_f64(svtmad(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 6)); default: return il2x_sve_out_f64(svtmad(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), 7)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_TrigonometricMultiplyAddCoefficient_f32_f32_nu8_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_f32(svtmad(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 0)); case 1: return il2x_sve_out_f32(svtmad(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 1)); case 2: return il2x_sve_out_f32(svtmad(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 2)); case 3: return il2x_sve_out_f32(svtmad(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 3)); case 4: return il2x_sve_out_f32(svtmad(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 4)); case 5: return il2x_sve_out_f32(svtmad(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 5)); case 6: return il2x_sve_out_f32(svtmad(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 6)); default: return il2x_sve_out_f32(svtmad(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), 7)); } }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_TrigonometricSelectCoefficient_f64_u64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_f64(svtssel(il2x_sve_in_f64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_TrigonometricSelectCoefficient_f32_u32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_f32(svtssel(il2x_sve_in_f32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_TrigonometricStartingValue_f64_u64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_f64(svtsmul(il2x_sve_in_f64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_TrigonometricStartingValue_f32_u32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_f32(svtsmul(il2x_sve_in_f32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_UnzipEven_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svuzp1(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_UnzipEven_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svuzp1(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_UnzipEven_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svuzp1(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_UnzipEven_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svuzp1(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_UnzipEven_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svuzp1(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_UnzipEven_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svuzp1(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_UnzipEven_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svuzp1(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_UnzipEven_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svuzp1(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_UnzipEven_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svuzp1(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_UnzipEven_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svuzp1(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_UnzipOdd_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svuzp2(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_UnzipOdd_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svuzp2(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_UnzipOdd_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svuzp2(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_UnzipOdd_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svuzp2(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_UnzipOdd_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svuzp2(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_UnzipOdd_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svuzp2(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_UnzipOdd_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svuzp2(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_UnzipOdd_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svuzp2(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_UnzipOdd_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svuzp2(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_UnzipOdd_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svuzp2(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_VectorTableLookup_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svtbl(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_VectorTableLookup_f64_u64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_f64(svtbl(il2x_sve_in_f64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_VectorTableLookup_f32_u32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_f32(svtbl(il2x_sve_in_f32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_VectorTableLookup_s32_u32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_s32(svtbl(il2x_sve_in_s32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_VectorTableLookup_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svtbl(il2x_sve_in_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_VectorTableLookup_s8_u8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_s8(svtbl(il2x_sve_in_s8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_VectorTableLookup_s16_u16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_s16(svtbl(il2x_sve_in_s16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_VectorTableLookup_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svtbl(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_VectorTableLookup_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svtbl(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_VectorTableLookup_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svtbl(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ZeroExtend16_u32_ru32(il2x_sve_neon_u32 a0) { return il2x_sve_out_u32(svexth_x(svptrue_b32(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ZeroExtend16_u64_ru64(il2x_sve_neon_u64 a0) { return il2x_sve_out_u64(svexth_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ZeroExtend32_u64_ru64(il2x_sve_neon_u64 a0) { return il2x_sve_out_u64(svextw_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ZeroExtend8_u32_ru32(il2x_sve_neon_u32 a0) { return il2x_sve_out_u32(svextb_x(svptrue_b32(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ZeroExtend8_u64_ru64(il2x_sve_neon_u64 a0) { return il2x_sve_out_u64(svextb_x(svptrue_b64(), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ZeroExtend8_u16_ru16(il2x_sve_neon_u16 a0) { return il2x_sve_out_u16(svextb_x(svptrue_b16(), il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ZeroExtendWideningLower_u8_ru16(il2x_sve_neon_u8 a0) { return il2x_sve_out_u16(svunpklo_u16(il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ZeroExtendWideningLower_u32_ru64(il2x_sve_neon_u32 a0) { return il2x_sve_out_u64(svunpklo_u64(il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ZeroExtendWideningLower_u16_ru32(il2x_sve_neon_u16 a0) { return il2x_sve_out_u32(svunpklo_u32(il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ZeroExtendWideningUpper_u8_ru16(il2x_sve_neon_u8 a0) { return il2x_sve_out_u16(svunpkhi_u16(il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ZeroExtendWideningUpper_u32_ru64(il2x_sve_neon_u32 a0) { return il2x_sve_out_u64(svunpkhi_u64(il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ZeroExtendWideningUpper_u16_ru32(il2x_sve_neon_u16 a0) { return il2x_sve_out_u32(svunpkhi_u32(il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_ZipHigh_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svzip2(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ZipHigh_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svzip2(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ZipHigh_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svzip2(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ZipHigh_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svzip2(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ZipHigh_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svzip2(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ZipHigh_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svzip2(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ZipHigh_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svzip2(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ZipHigh_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svzip2(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ZipHigh_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svzip2(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ZipHigh_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svzip2(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svx_ZipLow_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svzip1(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_svx_ZipLow_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svzip1(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svx_ZipLow_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svzip1(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svx_ZipLow_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svzip1(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_svx_ZipLow_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svzip1(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_svx_ZipLow_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svzip1(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_svx_ZipLow_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svzip1(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svx_ZipLow_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svzip1(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svx_ZipLow_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svzip1(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svx_ZipLow_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svzip1(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
/* ---- end of generated: more of SVE ---- */

/*
 * SVE2 (--simd-extension sve2): the class Arm.Sve2, under the rules of the functions above. The functions are
 * written by a generator from the declarations of .NET 11, one for each method (il2x_sv2_<method>_<types>).
 */
#if defined(__ARM_FEATURE_SVE2)
/* ---- generated: SVE2 ---- */
/* the cases of an immediate operand that is every number of a range: F(n) is the expression for the number n */
#define IL2X_SV2_CASES_0_1(F) case 0: return F(0); default: return F(1);
#define IL2X_SV2_CASES_0_3(F) case 0: return F(0); case 1: return F(1); case 2: return F(2); default: return F(3);
#define IL2X_SV2_CASES_0_7(F) case 0: return F(0); case 1: return F(1); case 2: return F(2); case 3: return F(3); case 4: return F(4); case 5: return F(5); case 6: return F(6); default: return F(7);
#define IL2X_SV2_CASES_0_15(F) case 0: return F(0); case 1: return F(1); case 2: return F(2); case 3: return F(3); case 4: return F(4); case 5: return F(5); case 6: return F(6); case 7: return F(7); case 8: return F(8); case 9: return F(9); case 10: return F(10); case 11: return F(11); case 12: return F(12); case 13: return F(13); case 14: return F(14); default: return F(15);
#define IL2X_SV2_CASES_0_31(F) case 0: return F(0); case 1: return F(1); case 2: return F(2); case 3: return F(3); case 4: return F(4); case 5: return F(5); case 6: return F(6); case 7: return F(7); case 8: return F(8); case 9: return F(9); case 10: return F(10); case 11: return F(11); case 12: return F(12); case 13: return F(13); case 14: return F(14); case 15: return F(15); case 16: return F(16); case 17: return F(17); case 18: return F(18); case 19: return F(19); case 20: return F(20); case 21: return F(21); case 22: return F(22); case 23: return F(23); case 24: return F(24); case 25: return F(25); case 26: return F(26); case 27: return F(27); case 28: return F(28); case 29: return F(29); case 30: return F(30); default: return F(31);
#define IL2X_SV2_CASES_0_63(F) case 0: return F(0); case 1: return F(1); case 2: return F(2); case 3: return F(3); case 4: return F(4); case 5: return F(5); case 6: return F(6); case 7: return F(7); case 8: return F(8); case 9: return F(9); case 10: return F(10); case 11: return F(11); case 12: return F(12); case 13: return F(13); case 14: return F(14); case 15: return F(15); case 16: return F(16); case 17: return F(17); case 18: return F(18); case 19: return F(19); case 20: return F(20); case 21: return F(21); case 22: return F(22); case 23: return F(23); case 24: return F(24); case 25: return F(25); case 26: return F(26); case 27: return F(27); case 28: return F(28); case 29: return F(29); case 30: return F(30); case 31: return F(31); case 32: return F(32); case 33: return F(33); case 34: return F(34); case 35: return F(35); case 36: return F(36); case 37: return F(37); case 38: return F(38); case 39: return F(39); case 40: return F(40); case 41: return F(41); case 42: return F(42); case 43: return F(43); case 44: return F(44); case 45: return F(45); case 46: return F(46); case 47: return F(47); case 48: return F(48); case 49: return F(49); case 50: return F(50); case 51: return F(51); case 52: return F(52); case 53: return F(53); case 54: return F(54); case 55: return F(55); case 56: return F(56); case 57: return F(57); case 58: return F(58); case 59: return F(59); case 60: return F(60); case 61: return F(61); case 62: return F(62); default: return F(63);
#define IL2X_SV2_CASES_1_8(F) case 1: return F(1); case 2: return F(2); case 3: return F(3); case 4: return F(4); case 5: return F(5); case 6: return F(6); case 7: return F(7); default: return F(8);
#define IL2X_SV2_CASES_1_16(F) case 1: return F(1); case 2: return F(2); case 3: return F(3); case 4: return F(4); case 5: return F(5); case 6: return F(6); case 7: return F(7); case 8: return F(8); case 9: return F(9); case 10: return F(10); case 11: return F(11); case 12: return F(12); case 13: return F(13); case 14: return F(14); case 15: return F(15); default: return F(16);
#define IL2X_SV2_CASES_1_32(F) case 1: return F(1); case 2: return F(2); case 3: return F(3); case 4: return F(4); case 5: return F(5); case 6: return F(6); case 7: return F(7); case 8: return F(8); case 9: return F(9); case 10: return F(10); case 11: return F(11); case 12: return F(12); case 13: return F(13); case 14: return F(14); case 15: return F(15); case 16: return F(16); case 17: return F(17); case 18: return F(18); case 19: return F(19); case 20: return F(20); case 21: return F(21); case 22: return F(22); case 23: return F(23); case 24: return F(24); case 25: return F(25); case 26: return F(26); case 27: return F(27); case 28: return F(28); case 29: return F(29); case 30: return F(30); case 31: return F(31); default: return F(32);
#define IL2X_SV2_CASES_1_64(F) case 1: return F(1); case 2: return F(2); case 3: return F(3); case 4: return F(4); case 5: return F(5); case 6: return F(6); case 7: return F(7); case 8: return F(8); case 9: return F(9); case 10: return F(10); case 11: return F(11); case 12: return F(12); case 13: return F(13); case 14: return F(14); case 15: return F(15); case 16: return F(16); case 17: return F(17); case 18: return F(18); case 19: return F(19); case 20: return F(20); case 21: return F(21); case 22: return F(22); case 23: return F(23); case 24: return F(24); case 25: return F(25); case 26: return F(26); case 27: return F(27); case 28: return F(28); case 29: return F(29); case 30: return F(30); case 31: return F(31); case 32: return F(32); case 33: return F(33); case 34: return F(34); case 35: return F(35); case 36: return F(36); case 37: return F(37); case 38: return F(38); case 39: return F(39); case 40: return F(40); case 41: return F(41); case 42: return F(42); case 43: return F(43); case 44: return F(44); case 45: return F(45); case 46: return F(46); case 47: return F(47); case 48: return F(48); case 49: return F(49); case 50: return F(50); case 51: return F(51); case 52: return F(52); case 53: return F(53); case 54: return F(54); case 55: return F(55); case 56: return F(56); case 57: return F(57); case 58: return F(58); case 59: return F(59); case 60: return F(60); case 61: return F(61); case 62: return F(62); case 63: return F(63); default: return F(64);
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AbsSaturate_s32_rs32(il2x_sve_neon_s32 a0) { return il2x_sve_out_s32(svqabs_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AbsSaturate_s64_rs64(il2x_sve_neon_s64 a0) { return il2x_sve_out_s64(svqabs_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_AbsSaturate_s8_rs8(il2x_sve_neon_s8 a0) { return il2x_sve_out_s8(svqabs_x(svptrue_b8(), il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AbsSaturate_s16_rs16(il2x_sve_neon_s16 a0) { return il2x_sve_out_s16(svqabs_x(svptrue_b16(), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_AbsoluteDifferenceAdd_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(svaba(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AbsoluteDifferenceAdd_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svaba(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AbsoluteDifferenceAdd_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svaba(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_AbsoluteDifferenceAdd_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(svaba(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AbsoluteDifferenceAdd_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(svaba(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AbsoluteDifferenceAdd_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svaba(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AbsoluteDifferenceAdd_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svaba(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AbsoluteDifferenceAdd_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(svaba(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AbsoluteDifferenceWideningEven_u8_u8_ru16(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svabdlb(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AbsoluteDifferenceWideningEven_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svabdlb(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AbsoluteDifferenceWideningEven_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svabdlb(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AbsoluteDifferenceWideningEven_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svabdlb(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AbsoluteDifferenceWideningEven_u32_u32_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svabdlb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AbsoluteDifferenceWideningEven_u16_u16_ru32(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svabdlb(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svabalb(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svabalb(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svabalb(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_u32_u16_u16_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u32(svabalb(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_u64_u32_u32_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u64(svabalb(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddEven_u16_u8_u8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u16(svabalb(il2x_sve_in_u16(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svabalt(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svabalt(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svabalt(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_u32_u16_u16_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u32(svabalt(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_u64_u32_u32_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u64(svabalt(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AbsoluteDifferenceWideningLowerAndAddOdd_u16_u8_u8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u16(svabalt(il2x_sve_in_u16(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AbsoluteDifferenceWideningOdd_u8_u8_ru16(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svabdlt(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AbsoluteDifferenceWideningOdd_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svabdlt(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AbsoluteDifferenceWideningOdd_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svabdlt(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AbsoluteDifferenceWideningOdd_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svabdlt(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AbsoluteDifferenceWideningOdd_u32_u32_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svabdlt(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AbsoluteDifferenceWideningOdd_u16_u16_ru32(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svabdlt(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddCarryWideningEven_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svadclb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AddCarryWideningEven_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svadclb(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddCarryWideningOdd_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svadclt(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AddCarryWideningOdd_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svadclt(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddHighNarrowingEven_s32_s32_rs16(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s16(svaddhnb(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddHighNarrowingEven_s64_s64_rs32(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s32(svaddhnb(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_AddHighNarrowingEven_s16_s16_rs8(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s8(svaddhnb(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddHighNarrowingEven_u32_u32_ru16(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u16(svaddhnb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddHighNarrowingEven_u64_u64_ru32(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u32(svaddhnb(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_AddHighNarrowingEven_u16_u16_ru8(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u8(svaddhnb(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_AddHighNarrowingOdd_u8_u16_u16_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u8(svaddhnt(il2x_sve_in_u8(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddHighNarrowingOdd_s32_s64_s64_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s32(svaddhnt(il2x_sve_in_s32(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_AddHighNarrowingOdd_s8_s16_s16_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s8(svaddhnt(il2x_sve_in_s8(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddHighNarrowingOdd_s16_s32_s32_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s16(svaddhnt(il2x_sve_in_s16(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddHighNarrowingOdd_u32_u64_u64_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u32(svaddhnt(il2x_sve_in_u32(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddHighNarrowingOdd_u16_u32_u32_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u16(svaddhnt(il2x_sve_in_u16(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_AddPairwise_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svaddp_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_AddPairwise_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svaddp_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_AddPairwise_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svaddp_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddPairwise_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svaddp_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AddPairwise_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svaddp_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_AddPairwise_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svaddp_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddPairwise_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svaddp_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddPairwise_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svaddp_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AddPairwise_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svaddp_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddPairwise_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svaddp_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddPairwiseWideningAndAdd_s32_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svadalp_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AddPairwiseWideningAndAdd_s64_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svadalp_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddPairwiseWideningAndAdd_s16_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svadalp_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddPairwiseWideningAndAdd_u32_u16_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svadalp_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AddPairwiseWideningAndAdd_u64_u32_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svadalp_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddPairwiseWideningAndAdd_u16_u8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svadalp_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_AddRotateComplex_u8_u8_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_u8(svcadd(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 90)); default: return il2x_sve_out_u8(svcadd(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddRotateComplex_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s32(svcadd(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), 90)); default: return il2x_sve_out_s32(svcadd(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AddRotateComplex_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s64(svcadd(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), 90)); default: return il2x_sve_out_s64(svcadd(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_AddRotateComplex_s8_s8_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s8(svcadd(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 90)); default: return il2x_sve_out_s8(svcadd(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddRotateComplex_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s16(svcadd(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 90)); default: return il2x_sve_out_s16(svcadd(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddRotateComplex_u32_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_u32(svcadd(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), 90)); default: return il2x_sve_out_u32(svcadd(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AddRotateComplex_u64_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_u64(svcadd(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), 90)); default: return il2x_sve_out_u64(svcadd(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddRotateComplex_u16_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_u16(svcadd(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), 90)); default: return il2x_sve_out_u16(svcadd(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddRoundedHighNarrowingEven_s32_s32_rs16(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s16(svraddhnb(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddRoundedHighNarrowingEven_s64_s64_rs32(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s32(svraddhnb(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_AddRoundedHighNarrowingEven_s16_s16_rs8(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s8(svraddhnb(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddRoundedHighNarrowingEven_u32_u32_ru16(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u16(svraddhnb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddRoundedHighNarrowingEven_u64_u64_ru32(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u32(svraddhnb(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_AddRoundedHighNarrowingEven_u16_u16_ru8(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u8(svraddhnb(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_AddRoundedHighNarrowingOdd_u8_u16_u16_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u8(svraddhnt(il2x_sve_in_u8(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddRoundedHighNarrowingOdd_s32_s64_s64_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s32(svraddhnt(il2x_sve_in_s32(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_AddRoundedHighNarrowingOdd_s8_s16_s16_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s8(svraddhnt(il2x_sve_in_s8(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddRoundedHighNarrowingOdd_s16_s32_s32_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s16(svraddhnt(il2x_sve_in_s16(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddRoundedHighNarrowingOdd_u32_u64_u64_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u32(svraddhnt(il2x_sve_in_u32(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddRoundedHighNarrowingOdd_u16_u32_u32_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u16(svraddhnt(il2x_sve_in_u16(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_AddSaturate_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svqadd_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_AddSaturate_u8_s8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_u8(svsqadd_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddSaturate_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svqadd_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddSaturate_s32_u32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_s32(svuqadd_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AddSaturate_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svqadd_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AddSaturate_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svuqadd_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_AddSaturate_s8_u8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_s8(svuqadd_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_AddSaturate_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svqadd_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddSaturate_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svqadd_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddSaturate_s16_u16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_s16(svuqadd_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddSaturate_u32_s32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_u32(svsqadd_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddSaturate_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svqadd_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AddSaturate_u64_s64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_u64(svsqadd_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AddSaturate_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svqadd_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddSaturate_u16_s16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_u16(svsqadd_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddSaturate_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svqadd_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddSaturateRotateComplex_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s32(svqcadd(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), 90)); default: return il2x_sve_out_s32(svqcadd(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AddSaturateRotateComplex_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s64(svqcadd(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), 90)); default: return il2x_sve_out_s64(svqcadd(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_AddSaturateRotateComplex_s8_s8_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s8(svqcadd(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 90)); default: return il2x_sve_out_s8(svqcadd(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddSaturateRotateComplex_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { case 0: return il2x_sve_out_s16(svqcadd(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 90)); default: return il2x_sve_out_s16(svqcadd(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddWideningEven_u8_u8_ru16(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svaddlb(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AddWideningEven_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svaddlb(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddWideningEven_s32_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svaddwb(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AddWideningEven_s64_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svaddwb(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddWideningEven_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svaddlb(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddWideningEven_s16_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svaddwb(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddWideningEven_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svaddlb(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AddWideningEven_u32_u32_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svaddlb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddWideningEven_u32_u16_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svaddwb(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AddWideningEven_u64_u32_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svaddwb(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddWideningEven_u16_u8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svaddwb(il2x_sve_in_u16(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddWideningEven_u16_u16_ru32(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svaddlb(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AddWideningEvenOdd_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svaddlbt(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddWideningEvenOdd_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svaddlbt(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddWideningEvenOdd_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svaddlbt(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddWideningOdd_u8_u8_ru16(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svaddlt(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AddWideningOdd_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svaddlt(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddWideningOdd_s32_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svaddwt(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_AddWideningOdd_s64_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svaddwt(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddWideningOdd_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svaddlt(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_AddWideningOdd_s16_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svaddwt(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_AddWideningOdd_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svaddlt(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AddWideningOdd_u32_u32_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svaddlt(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddWideningOdd_u32_u16_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svaddwt(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_AddWideningOdd_u64_u32_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svaddwt(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_AddWideningOdd_u16_u8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svaddwt(il2x_sve_in_u16(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_AddWideningOdd_u16_u16_ru32(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svaddlt(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_BitwiseClearXor_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(svbcax(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_BitwiseClearXor_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svbcax(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_BitwiseClearXor_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svbcax(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_BitwiseClearXor_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(svbcax(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_BitwiseClearXor_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(svbcax(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_BitwiseClearXor_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svbcax(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_BitwiseClearXor_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svbcax(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_BitwiseClearXor_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(svbcax(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_BitwiseSelect_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(svbsl(il2x_sve_in_u8(a1), il2x_sve_in_u8(a2), il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_BitwiseSelect_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svbsl(il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_BitwiseSelect_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svbsl(il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_BitwiseSelect_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(svbsl(il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_BitwiseSelect_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(svbsl(il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_BitwiseSelect_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svbsl(il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_BitwiseSelect_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svbsl(il2x_sve_in_u64(a1), il2x_sve_in_u64(a2), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_BitwiseSelect_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(svbsl(il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_BitwiseSelectLeftInverted_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(svbsl1n(il2x_sve_in_u8(a1), il2x_sve_in_u8(a2), il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_BitwiseSelectLeftInverted_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svbsl1n(il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_BitwiseSelectLeftInverted_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svbsl1n(il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_BitwiseSelectLeftInverted_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(svbsl1n(il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_BitwiseSelectLeftInverted_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(svbsl1n(il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_BitwiseSelectLeftInverted_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svbsl1n(il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_BitwiseSelectLeftInverted_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svbsl1n(il2x_sve_in_u64(a1), il2x_sve_in_u64(a2), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_BitwiseSelectLeftInverted_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(svbsl1n(il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_BitwiseSelectRightInverted_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(svbsl2n(il2x_sve_in_u8(a1), il2x_sve_in_u8(a2), il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_BitwiseSelectRightInverted_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svbsl2n(il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_BitwiseSelectRightInverted_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svbsl2n(il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_BitwiseSelectRightInverted_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(svbsl2n(il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_BitwiseSelectRightInverted_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(svbsl2n(il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_BitwiseSelectRightInverted_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svbsl2n(il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_BitwiseSelectRightInverted_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svbsl2n(il2x_sve_in_u64(a1), il2x_sve_in_u64(a2), il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_BitwiseSelectRightInverted_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(svbsl2n(il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_ConvertToDoubleOdd_f32_rf64(il2x_sve_neon_f32 a0) { return il2x_sve_out_f64(svcvtlt_f64_x(svptrue_b64(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_ConvertToSingleEvenRoundToOdd_f64_rf32(il2x_sve_neon_f64 a0) { return il2x_sve_out_f32(svcvtx_f32_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_ConvertToSingleOdd_f32_f64_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f32(svcvtnt_f32_m(il2x_sve_in_f32(a0), svptrue_b64(), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_ConvertToSingleOddRoundToOdd_f32_f64_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f32(svcvtxnt_f32_m(il2x_sve_in_f32(a0), svptrue_b64(), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CountMatchingElements_s32_s32_s32_ru32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_u32(svhistcnt_z(il2x_sve_mask_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CountMatchingElements_s64_s64_s64_ru64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svhistcnt_z(il2x_sve_mask_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CountMatchingElements_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svhistcnt_z(il2x_sve_mask_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CountMatchingElements_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svhistcnt_z(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CountMatchingElementsIn128BitSegments_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svhistseg(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CountMatchingElementsIn128BitSegments_s8_s8_ru8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_u8(svhistseg(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CreateWhileGreaterThanMaskByte_ns32_ns32_ru8(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_u8(svwhilegt_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CreateWhileGreaterThanMaskByte_ns64_ns64_ru8(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_u8(svwhilegt_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CreateWhileGreaterThanMaskByte_nu32_nu32_ru8(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_u8(svwhilegt_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CreateWhileGreaterThanMaskByte_nu64_nu64_ru8(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_u8(svwhilegt_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_CreateWhileGreaterThanMaskDouble_ns32_ns32_rf64(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_f64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_CreateWhileGreaterThanMaskDouble_ns64_ns64_rf64(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_f64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_CreateWhileGreaterThanMaskDouble_nu32_nu32_rf64(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_f64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_CreateWhileGreaterThanMaskDouble_nu64_nu64_rf64(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_f64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_CreateWhileGreaterThanMaskInt16_ns32_ns32_rs16(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_s16(svwhilegt_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_CreateWhileGreaterThanMaskInt16_ns64_ns64_rs16(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_s16(svwhilegt_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_CreateWhileGreaterThanMaskInt16_nu32_nu32_rs16(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_s16(svwhilegt_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_CreateWhileGreaterThanMaskInt16_nu64_nu64_rs16(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_s16(svwhilegt_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_CreateWhileGreaterThanMaskInt32_ns32_ns32_rs32(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_s32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_CreateWhileGreaterThanMaskInt32_ns64_ns64_rs32(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_s32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_CreateWhileGreaterThanMaskInt32_nu32_nu32_rs32(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_s32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_CreateWhileGreaterThanMaskInt32_nu64_nu64_rs32(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_s32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_CreateWhileGreaterThanMaskInt64_ns32_ns32_rs64(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_s64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_CreateWhileGreaterThanMaskInt64_ns64_ns64_rs64(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_s64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_CreateWhileGreaterThanMaskInt64_nu32_nu32_rs64(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_s64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_CreateWhileGreaterThanMaskInt64_nu64_nu64_rs64(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_s64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_CreateWhileGreaterThanMaskSByte_ns32_ns32_rs8(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_s8(svwhilegt_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_CreateWhileGreaterThanMaskSByte_ns64_ns64_rs8(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_s8(svwhilegt_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_CreateWhileGreaterThanMaskSByte_nu32_nu32_rs8(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_s8(svwhilegt_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_CreateWhileGreaterThanMaskSByte_nu64_nu64_rs8(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_s8(svwhilegt_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_CreateWhileGreaterThanMaskSingle_ns32_ns32_rf32(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_f32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_CreateWhileGreaterThanMaskSingle_ns64_ns64_rf32(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_f32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_CreateWhileGreaterThanMaskSingle_nu32_nu32_rf32(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_f32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_CreateWhileGreaterThanMaskSingle_nu64_nu64_rf32(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_f32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_CreateWhileGreaterThanMaskUInt16_ns32_ns32_ru16(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_u16(svwhilegt_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_CreateWhileGreaterThanMaskUInt16_ns64_ns64_ru16(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_u16(svwhilegt_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_CreateWhileGreaterThanMaskUInt16_nu32_nu32_ru16(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_u16(svwhilegt_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_CreateWhileGreaterThanMaskUInt16_nu64_nu64_ru16(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_u16(svwhilegt_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CreateWhileGreaterThanMaskUInt32_ns32_ns32_ru32(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_u32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CreateWhileGreaterThanMaskUInt32_ns64_ns64_ru32(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_u32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CreateWhileGreaterThanMaskUInt32_nu32_nu32_ru32(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_u32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CreateWhileGreaterThanMaskUInt32_nu64_nu64_ru32(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_u32(svwhilegt_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CreateWhileGreaterThanMaskUInt64_ns32_ns32_ru64(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_u64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CreateWhileGreaterThanMaskUInt64_ns64_ns64_ru64(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_u64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CreateWhileGreaterThanMaskUInt64_nu32_nu32_ru64(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_u64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CreateWhileGreaterThanMaskUInt64_nu64_nu64_ru64(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_u64(svwhilegt_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CreateWhileGreaterThanOrEqualMaskByte_ns32_ns32_ru8(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_u8(svwhilege_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CreateWhileGreaterThanOrEqualMaskByte_ns64_ns64_ru8(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_u8(svwhilege_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CreateWhileGreaterThanOrEqualMaskByte_nu32_nu32_ru8(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_u8(svwhilege_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CreateWhileGreaterThanOrEqualMaskByte_nu64_nu64_ru8(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_u8(svwhilege_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskDouble_ns32_ns32_rf64(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_f64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskDouble_ns64_ns64_rf64(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_f64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskDouble_nu32_nu32_rf64(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_f64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskDouble_nu64_nu64_rf64(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_f64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt16_ns32_ns32_rs16(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_s16(svwhilege_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt16_ns64_ns64_rs16(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_s16(svwhilege_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt16_nu32_nu32_rs16(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_s16(svwhilege_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt16_nu64_nu64_rs16(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_s16(svwhilege_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt32_ns32_ns32_rs32(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_s32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt32_ns64_ns64_rs32(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_s32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt32_nu32_nu32_rs32(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_s32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt32_nu64_nu64_rs32(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_s32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt64_ns32_ns32_rs64(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_s64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt64_ns64_ns64_rs64(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_s64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt64_nu32_nu32_rs64(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_s64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskInt64_nu64_nu64_rs64(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_s64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_CreateWhileGreaterThanOrEqualMaskSByte_ns32_ns32_rs8(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_s8(svwhilege_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_CreateWhileGreaterThanOrEqualMaskSByte_ns64_ns64_rs8(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_s8(svwhilege_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_CreateWhileGreaterThanOrEqualMaskSByte_nu32_nu32_rs8(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_s8(svwhilege_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_CreateWhileGreaterThanOrEqualMaskSByte_nu64_nu64_rs8(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_s8(svwhilege_b8(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskSingle_ns32_ns32_rf32(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_f32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskSingle_ns64_ns64_rf32(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_f32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskSingle_nu32_nu32_rf32(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_f32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskSingle_nu64_nu64_rf32(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_f32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt16_ns32_ns32_ru16(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_u16(svwhilege_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt16_ns64_ns64_ru16(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_u16(svwhilege_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt16_nu32_nu32_ru16(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_u16(svwhilege_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt16_nu64_nu64_ru16(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_u16(svwhilege_b16(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt32_ns32_ns32_ru32(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_u32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt32_ns64_ns64_ru32(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_u32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt32_nu32_nu32_ru32(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_u32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt32_nu64_nu64_ru32(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_u32(svwhilege_b32(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt64_ns32_ns32_ru64(il2x_sve_scalar_s32 a0, il2x_sve_scalar_s32 a1) { return il2x_sve_unmask_u64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt64_ns64_ns64_ru64(il2x_sve_scalar_s64 a0, il2x_sve_scalar_s64 a1) { return il2x_sve_unmask_u64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt64_nu32_nu32_ru64(il2x_sve_scalar_u32 a0, il2x_sve_scalar_u32 a1) { return il2x_sve_unmask_u64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CreateWhileGreaterThanOrEqualMaskUInt64_nu64_nu64_ru64(il2x_sve_scalar_u64 a0, il2x_sve_scalar_u64 a1) { return il2x_sve_unmask_u64(svwhilege_b64(a0, a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CreateWhileReadAfterWriteMaskByte_pu8_pu8_ru8(void* a0, void* a1) { return il2x_sve_unmask_u8(svwhilerw((il2x_sve_scalar_u8*)a0, (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_CreateWhileReadAfterWriteMaskDouble_pf64_pf64_rf64(void* a0, void* a1) { return il2x_sve_unmask_f64(svwhilerw((il2x_sve_scalar_f64*)a0, (il2x_sve_scalar_f64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_CreateWhileReadAfterWriteMaskInt16_ps16_ps16_rs16(void* a0, void* a1) { return il2x_sve_unmask_s16(svwhilerw((il2x_sve_scalar_s16*)a0, (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_CreateWhileReadAfterWriteMaskInt32_ps32_ps32_rs32(void* a0, void* a1) { return il2x_sve_unmask_s32(svwhilerw((il2x_sve_scalar_s32*)a0, (il2x_sve_scalar_s32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_CreateWhileReadAfterWriteMaskInt64_ps64_ps64_rs64(void* a0, void* a1) { return il2x_sve_unmask_s64(svwhilerw((il2x_sve_scalar_s64*)a0, (il2x_sve_scalar_s64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_CreateWhileReadAfterWriteMaskSByte_ps8_ps8_rs8(void* a0, void* a1) { return il2x_sve_unmask_s8(svwhilerw((il2x_sve_scalar_s8*)a0, (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_CreateWhileReadAfterWriteMaskSingle_pf32_pf32_rf32(void* a0, void* a1) { return il2x_sve_unmask_f32(svwhilerw((il2x_sve_scalar_f32*)a0, (il2x_sve_scalar_f32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_CreateWhileReadAfterWriteMaskUInt16_pu16_pu16_ru16(void* a0, void* a1) { return il2x_sve_unmask_u16(svwhilerw((il2x_sve_scalar_u16*)a0, (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CreateWhileReadAfterWriteMaskUInt32_pu32_pu32_ru32(void* a0, void* a1) { return il2x_sve_unmask_u32(svwhilerw((il2x_sve_scalar_u32*)a0, (il2x_sve_scalar_u32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CreateWhileReadAfterWriteMaskUInt64_pu64_pu64_ru64(void* a0, void* a1) { return il2x_sve_unmask_u64(svwhilerw((il2x_sve_scalar_u64*)a0, (il2x_sve_scalar_u64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_CreateWhileWriteAfterReadMaskByte_pu8_pu8_ru8(void* a0, void* a1) { return il2x_sve_unmask_u8(svwhilewr((il2x_sve_scalar_u8*)a0, (il2x_sve_scalar_u8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_CreateWhileWriteAfterReadMaskDouble_pf64_pf64_rf64(void* a0, void* a1) { return il2x_sve_unmask_f64(svwhilewr((il2x_sve_scalar_f64*)a0, (il2x_sve_scalar_f64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_CreateWhileWriteAfterReadMaskInt16_ps16_ps16_rs16(void* a0, void* a1) { return il2x_sve_unmask_s16(svwhilewr((il2x_sve_scalar_s16*)a0, (il2x_sve_scalar_s16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_CreateWhileWriteAfterReadMaskInt32_ps32_ps32_rs32(void* a0, void* a1) { return il2x_sve_unmask_s32(svwhilewr((il2x_sve_scalar_s32*)a0, (il2x_sve_scalar_s32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_CreateWhileWriteAfterReadMaskInt64_ps64_ps64_rs64(void* a0, void* a1) { return il2x_sve_unmask_s64(svwhilewr((il2x_sve_scalar_s64*)a0, (il2x_sve_scalar_s64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_CreateWhileWriteAfterReadMaskSByte_ps8_ps8_rs8(void* a0, void* a1) { return il2x_sve_unmask_s8(svwhilewr((il2x_sve_scalar_s8*)a0, (il2x_sve_scalar_s8*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_CreateWhileWriteAfterReadMaskSingle_pf32_pf32_rf32(void* a0, void* a1) { return il2x_sve_unmask_f32(svwhilewr((il2x_sve_scalar_f32*)a0, (il2x_sve_scalar_f32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_CreateWhileWriteAfterReadMaskUInt16_pu16_pu16_ru16(void* a0, void* a1) { return il2x_sve_unmask_u16(svwhilewr((il2x_sve_scalar_u16*)a0, (il2x_sve_scalar_u16*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_CreateWhileWriteAfterReadMaskUInt32_pu32_pu32_ru32(void* a0, void* a1) { return il2x_sve_unmask_u32(svwhilewr((il2x_sve_scalar_u32*)a0, (il2x_sve_scalar_u32*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_CreateWhileWriteAfterReadMaskUInt64_pu64_pu64_ru64(void* a0, void* a1) { return il2x_sve_unmask_u64(svwhilewr((il2x_sve_scalar_u64*)a0, (il2x_sve_scalar_u64*)a1)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_DotProductRotateComplex_s32_s8_s8_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s32(svcdot(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 0)); case 1: return il2x_sve_out_s32(svcdot(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 90)); case 2: return il2x_sve_out_s32(svcdot(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 180)); default: return il2x_sve_out_s32(svcdot(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_DotProductRotateComplex_s64_s16_s16_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s64(svcdot(il2x_sve_in_s64(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0)); case 1: return il2x_sve_out_s64(svcdot(il2x_sve_in_s64(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 90)); case 2: return il2x_sve_out_s64(svcdot(il2x_sve_in_s64(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 180)); default: return il2x_sve_out_s64(svcdot(il2x_sve_in_s64(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_DotProductRotateComplexBySelectedIndex_s32_s8_s8_nu8_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2, int a3, int a4) { switch (a3 * 4 + a4) { case 0: return il2x_sve_out_s32(svcdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 0, 0)); case 1: return il2x_sve_out_s32(svcdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 0, 90)); case 2: return il2x_sve_out_s32(svcdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 0, 180)); case 3: return il2x_sve_out_s32(svcdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 0, 270)); case 4: return il2x_sve_out_s32(svcdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 1, 0)); case 5: return il2x_sve_out_s32(svcdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 1, 90)); case 6: return il2x_sve_out_s32(svcdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 1, 180)); default: return il2x_sve_out_s32(svcdot_lane(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 1, 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_DotProductRotateComplexBySelectedIndex_s64_s16_s16_nu8_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3, int a4) { switch (a3 * 4 + a4) { case 0: return il2x_sve_out_s64(svcdot_lane(il2x_sve_in_s64(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 0)); case 1: return il2x_sve_out_s64(svcdot_lane(il2x_sve_in_s64(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 90)); case 2: return il2x_sve_out_s64(svcdot_lane(il2x_sve_in_s64(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 180)); default: return il2x_sve_out_s64(svcdot_lane(il2x_sve_in_s64(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_FusedAddHalving_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svhadd_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_FusedAddHalving_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svhadd_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_FusedAddHalving_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svhadd_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_FusedAddHalving_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svhadd_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_FusedAddHalving_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svhadd_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_FusedAddHalving_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svhadd_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_FusedAddHalving_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svhadd_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_FusedAddHalving_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svhadd_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_FusedAddRoundedHalving_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svrhadd_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_FusedAddRoundedHalving_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svrhadd_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_FusedAddRoundedHalving_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svrhadd_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_FusedAddRoundedHalving_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svrhadd_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_FusedAddRoundedHalving_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svrhadd_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_FusedAddRoundedHalving_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svrhadd_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_FusedAddRoundedHalving_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svrhadd_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_FusedAddRoundedHalving_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svrhadd_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_FusedSubtractHalving_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svhsub_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_FusedSubtractHalving_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svhsub_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_FusedSubtractHalving_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svhsub_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_FusedSubtractHalving_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svhsub_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_FusedSubtractHalving_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svhsub_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_FusedSubtractHalving_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svhsub_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_FusedSubtractHalving_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svhsub_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_FusedSubtractHalving_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svhsub_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_GatherVectorByteZeroExtendNonTemporal_s32_pu8_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldnt1ub_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorByteZeroExtendNonTemporal_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldnt1ub_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorByteZeroExtendNonTemporal_s64_pu8_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1ub_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorByteZeroExtendNonTemporal_s64_pu8_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1ub_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_GatherVectorByteZeroExtendNonTemporal_u32_pu8_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldnt1ub_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorByteZeroExtendNonTemporal_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldnt1ub_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorByteZeroExtendNonTemporal_u64_pu8_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1ub_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorByteZeroExtendNonTemporal_u64_pu8_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1ub_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorInt16SignExtendNonTemporal_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldnt1sh_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorInt16SignExtendNonTemporal_s64_ps16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1sh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorInt16SignExtendNonTemporal_s64_ps16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1sh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorInt16SignExtendNonTemporal_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldnt1sh_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorInt16SignExtendNonTemporal_u64_ps16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1sh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorInt16SignExtendNonTemporal_u64_ps16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1sh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_s32_ps16_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldnt1sh_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_s64_ps16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1sh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_s64_ps16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1sh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_u32_ps16_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldnt1sh_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_u64_ps16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1sh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorInt16WithByteOffsetsSignExtendNonTemporal_u64_ps16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1sh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorInt32SignExtendNonTemporal_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldnt1sw_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorInt32SignExtendNonTemporal_s64_ps32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1sw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorInt32SignExtendNonTemporal_s64_ps32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1sw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorInt32SignExtendNonTemporal_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldnt1sw_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorInt32SignExtendNonTemporal_u64_ps32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1sw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorInt32SignExtendNonTemporal_u64_ps32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1sw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorInt32WithByteOffsetsSignExtendNonTemporal_s64_ps32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1sw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorInt32WithByteOffsetsSignExtendNonTemporal_s64_ps32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1sw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorInt32WithByteOffsetsSignExtendNonTemporal_u64_ps32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1sw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorInt32WithByteOffsetsSignExtendNonTemporal_u64_ps32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1sw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_GatherVectorNonTemporal_f64_u64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_f64(svldnt1_gather_f64(il2x_sve_mask_f64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_GatherVectorNonTemporal_f64_pf64_s64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_f64(svldnt1_gather_index(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_GatherVectorNonTemporal_f64_pf64_u64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_f64(svldnt1_gather_index(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorNonTemporal_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldnt1_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorNonTemporal_s64_ps64_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1_gather_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorNonTemporal_s64_ps64_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1_gather_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorNonTemporal_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldnt1_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorNonTemporal_u64_pu64_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1_gather_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorNonTemporal_u64_pu64_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1_gather_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_GatherVectorSByteSignExtendNonTemporal_s32_ps8_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldnt1sb_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorSByteSignExtendNonTemporal_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldnt1sb_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorSByteSignExtendNonTemporal_s64_ps8_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1sb_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorSByteSignExtendNonTemporal_s64_ps8_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1sb_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_GatherVectorSByteSignExtendNonTemporal_u32_ps8_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldnt1sb_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorSByteSignExtendNonTemporal_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldnt1sb_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorSByteSignExtendNonTemporal_u64_ps8_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1sb_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorSByteSignExtendNonTemporal_u64_ps8_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1sb_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_s32_pu16_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldnt1uh_gather_offset_s32(il2x_sve_mask_s32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_s64_pu16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1uh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_s64_pu16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1uh_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_u32_pu16_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldnt1uh_gather_offset_u32(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_u64_pu16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1uh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorUInt16WithByteOffsetsZeroExtendNonTemporal_u64_pu16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1uh_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldnt1uh_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_s64_pu16_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1uh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_s64_pu16_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1uh_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldnt1uh_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_u64_pu16_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1uh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorUInt16ZeroExtendNonTemporal_u64_pu16_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1uh_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal_s64_pu32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1uw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal_s64_pu32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1uw_gather_offset_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal_u64_pu32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1uw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorUInt32WithByteOffsetsZeroExtendNonTemporal_u64_pu32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1uw_gather_offset_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_s64(svldnt1uw_gather_s64(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_s64_pu32_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1uw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_s64_pu32_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1uw_gather_index_s64(il2x_sve_mask_s64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svldnt1uw_gather_u64(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_u64_pu32_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1uw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorUInt32ZeroExtendNonTemporal_u64_pu32_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1uw_gather_index_u64(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_f64_pf64_s64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_f64(svldnt1_gather_offset(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_f64_pf64_u64_rf64(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_f64(svldnt1_gather_offset(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_f32_pf32_u32_rf32(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_f32(svldnt1_gather_offset(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_s32_ps32_u32_rs32(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svldnt1_gather_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_s64_ps64_s64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svldnt1_gather_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_s64_ps64_u64_rs64(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svldnt1_gather_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_u32_pu32_u32_ru32(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svldnt1_gather_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_u64_pu64_s64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_u64(svldnt1_gather_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_GatherVectorWithByteOffsetsNonTemporal_u64_pu64_u64_ru64(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svldnt1_gather_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_InterleavingXorEvenOdd_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(sveorbt(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_InterleavingXorEvenOdd_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(sveorbt(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_InterleavingXorEvenOdd_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(sveorbt(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_InterleavingXorEvenOdd_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(sveorbt(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_InterleavingXorEvenOdd_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(sveorbt(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_InterleavingXorEvenOdd_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(sveorbt(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_InterleavingXorEvenOdd_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(sveorbt(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_InterleavingXorEvenOdd_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(sveorbt(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_InterleavingXorOddEven_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(sveortb(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_InterleavingXorOddEven_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(sveortb(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_InterleavingXorOddEven_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(sveortb(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_InterleavingXorOddEven_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(sveortb(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_InterleavingXorOddEven_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(sveortb(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_InterleavingXorOddEven_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(sveortb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_InterleavingXorOddEven_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(sveortb(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_InterleavingXorOddEven_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(sveortb(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_Log2_f64_rs64(il2x_sve_neon_f64 a0) { return il2x_sve_out_s64(svlogb_x(svptrue_b64(), il2x_sve_in_f64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_Log2_f32_rs32(il2x_sve_neon_f32 a0) { return il2x_sve_out_s32(svlogb_x(svptrue_b32(), il2x_sve_in_f32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_Match_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_unmask_u8(svmatch(il2x_sve_mask_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_Match_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_unmask_s8(svmatch(il2x_sve_mask_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_Match_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_unmask_s16(svmatch(il2x_sve_mask_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_Match_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_unmask_u16(svmatch(il2x_sve_mask_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_MaxNumberPairwise_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svmaxnmp_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_MaxNumberPairwise_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svmaxnmp_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_MaxPairwise_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svmaxp_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_MaxPairwise_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svmaxp_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_MaxPairwise_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svmaxp_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MaxPairwise_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svmaxp_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MaxPairwise_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svmaxp_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_MaxPairwise_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svmaxp_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MaxPairwise_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svmaxp_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MaxPairwise_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svmaxp_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MaxPairwise_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svmaxp_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MaxPairwise_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svmaxp_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_MinNumberPairwise_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svminnmp_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_MinNumberPairwise_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svminnmp_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_MinPairwise_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svminp_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_MinPairwise_f64_f64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1) { return il2x_sve_out_f64(svminp_x(svptrue_b64(), il2x_sve_in_f64(a0), il2x_sve_in_f64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_MinPairwise_f32_f32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_f32(svminp_x(svptrue_b32(), il2x_sve_in_f32(a0), il2x_sve_in_f32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MinPairwise_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svminp_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MinPairwise_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svminp_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_MinPairwise_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svminp_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MinPairwise_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svminp_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MinPairwise_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svminp_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MinPairwise_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svminp_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MinPairwise_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svminp_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svmla_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyAddBySelectedScalar_s32_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svmla_lane(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyAddBySelectedScalar_s64_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_1(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyAddBySelectedScalar_s16_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svmla_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyAddBySelectedScalar_u32_u32_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svmla_lane(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyAddBySelectedScalar_u64_u64_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_1(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MultiplyAddBySelectedScalar_u16_u16_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_MultiplyAddRotateComplex_u8_u8_u8_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_u8(svcmla(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2), 0)); case 1: return il2x_sve_out_u8(svcmla(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2), 90)); case 2: return il2x_sve_out_u8(svcmla(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2), 180)); default: return il2x_sve_out_u8(svcmla(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyAddRotateComplex_s32_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s32(svcmla(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 0)); case 1: return il2x_sve_out_s32(svcmla(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 90)); case 2: return il2x_sve_out_s32(svcmla(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 180)); default: return il2x_sve_out_s32(svcmla(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyAddRotateComplex_s64_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s64(svcmla(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), 0)); case 1: return il2x_sve_out_s64(svcmla(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), 90)); case 2: return il2x_sve_out_s64(svcmla(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), 180)); default: return il2x_sve_out_s64(svcmla(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_MultiplyAddRotateComplex_s8_s8_s8_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s8(svcmla(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 0)); case 1: return il2x_sve_out_s8(svcmla(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 90)); case 2: return il2x_sve_out_s8(svcmla(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 180)); default: return il2x_sve_out_s8(svcmla(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyAddRotateComplex_s16_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s16(svcmla(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0)); case 1: return il2x_sve_out_s16(svcmla(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 90)); case 2: return il2x_sve_out_s16(svcmla(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 180)); default: return il2x_sve_out_s16(svcmla(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyAddRotateComplex_u32_u32_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_u32(svcmla(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 0)); case 1: return il2x_sve_out_u32(svcmla(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 90)); case 2: return il2x_sve_out_u32(svcmla(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 180)); default: return il2x_sve_out_u32(svcmla(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyAddRotateComplex_u64_u64_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_u64(svcmla(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2), 0)); case 1: return il2x_sve_out_u64(svcmla(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2), 90)); case 2: return il2x_sve_out_u64(svcmla(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2), 180)); default: return il2x_sve_out_u64(svcmla(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MultiplyAddRotateComplex_u16_u16_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_u16(svcmla(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 0)); case 1: return il2x_sve_out_u16(svcmla(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 90)); case 2: return il2x_sve_out_u16(svcmla(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 180)); default: return il2x_sve_out_u16(svcmla(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyAddRotateComplexBySelectedScalar_s32_s32_s32_nu8_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3, int a4) { switch (a3 * 4 + a4) { case 0: return il2x_sve_out_s32(svcmla_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 0, 0)); case 1: return il2x_sve_out_s32(svcmla_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 0, 90)); case 2: return il2x_sve_out_s32(svcmla_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 0, 180)); case 3: return il2x_sve_out_s32(svcmla_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 0, 270)); case 4: return il2x_sve_out_s32(svcmla_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 1, 0)); case 5: return il2x_sve_out_s32(svcmla_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 1, 90)); case 6: return il2x_sve_out_s32(svcmla_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 1, 180)); default: return il2x_sve_out_s32(svcmla_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 1, 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyAddRotateComplexBySelectedScalar_s16_s16_s16_nu8_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3, int a4) { switch (a3 * 4 + a4) { case 0: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 0)); case 1: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 90)); case 2: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 180)); case 3: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 270)); case 4: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 1, 0)); case 5: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 1, 90)); case 6: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 1, 180)); case 7: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 1, 270)); case 8: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 2, 0)); case 9: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 2, 90)); case 10: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 2, 180)); case 11: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 2, 270)); case 12: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 3, 0)); case 13: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 3, 90)); case 14: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 3, 180)); default: return il2x_sve_out_s16(svcmla_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 3, 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyAddRotateComplexBySelectedScalar_u32_u32_u32_nu8_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2, int a3, int a4) { switch (a3 * 4 + a4) { case 0: return il2x_sve_out_u32(svcmla_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 0, 0)); case 1: return il2x_sve_out_u32(svcmla_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 0, 90)); case 2: return il2x_sve_out_u32(svcmla_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 0, 180)); case 3: return il2x_sve_out_u32(svcmla_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 0, 270)); case 4: return il2x_sve_out_u32(svcmla_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 1, 0)); case 5: return il2x_sve_out_u32(svcmla_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 1, 90)); case 6: return il2x_sve_out_u32(svcmla_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 1, 180)); default: return il2x_sve_out_u32(svcmla_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), 1, 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MultiplyAddRotateComplexBySelectedScalar_u16_u16_u16_nu8_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3, int a4) { switch (a3 * 4 + a4) { case 0: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 0, 0)); case 1: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 0, 90)); case 2: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 0, 180)); case 3: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 0, 270)); case 4: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 1, 0)); case 5: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 1, 90)); case 6: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 1, 180)); case 7: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 1, 270)); case 8: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 2, 0)); case 9: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 2, 90)); case 10: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 2, 180)); case 11: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 2, 270)); case 12: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 3, 0)); case 13: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 3, 90)); case 14: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 3, 180)); default: return il2x_sve_out_u16(svcmla_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), 3, 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplex_s32_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s32(svqrdcmlah(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 0)); case 1: return il2x_sve_out_s32(svqrdcmlah(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 90)); case 2: return il2x_sve_out_s32(svqrdcmlah(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 180)); default: return il2x_sve_out_s32(svqrdcmlah(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplex_s64_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s64(svqrdcmlah(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), 0)); case 1: return il2x_sve_out_s64(svqrdcmlah(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), 90)); case 2: return il2x_sve_out_s64(svqrdcmlah(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), 180)); default: return il2x_sve_out_s64(svqrdcmlah(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplex_s8_s8_s8_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s8(svqrdcmlah(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 0)); case 1: return il2x_sve_out_s8(svqrdcmlah(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 90)); case 2: return il2x_sve_out_s8(svqrdcmlah(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 180)); default: return il2x_sve_out_s8(svqrdcmlah(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplex_s16_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { case 0: return il2x_sve_out_s16(svqrdcmlah(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0)); case 1: return il2x_sve_out_s16(svqrdcmlah(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 90)); case 2: return il2x_sve_out_s16(svqrdcmlah(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 180)); default: return il2x_sve_out_s16(svqrdcmlah(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar_s32_s32_s32_nu8_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3, int a4) { switch (a3 * 4 + a4) { case 0: return il2x_sve_out_s32(svqrdcmlah_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 0, 0)); case 1: return il2x_sve_out_s32(svqrdcmlah_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 0, 90)); case 2: return il2x_sve_out_s32(svqrdcmlah_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 0, 180)); case 3: return il2x_sve_out_s32(svqrdcmlah_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 0, 270)); case 4: return il2x_sve_out_s32(svqrdcmlah_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 1, 0)); case 5: return il2x_sve_out_s32(svqrdcmlah_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 1, 90)); case 6: return il2x_sve_out_s32(svqrdcmlah_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 1, 180)); default: return il2x_sve_out_s32(svqrdcmlah_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), 1, 270)); } }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyAddRoundedDoublingSaturateHighRotateComplexBySelectedScalar_s16_s16_s16_nu8_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3, int a4) { switch (a3 * 4 + a4) { case 0: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 0)); case 1: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 90)); case 2: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 180)); case 3: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 0, 270)); case 4: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 1, 0)); case 5: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 1, 90)); case 6: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 1, 180)); case 7: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 1, 270)); case 8: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 2, 0)); case 9: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 2, 90)); case 10: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 2, 180)); case 11: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 2, 270)); case 12: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 3, 0)); case 13: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 3, 90)); case 14: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 3, 180)); default: return il2x_sve_out_s16(svqrdcmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), 3, 270)); } }
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svmul_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyBySelectedScalar_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svmul_lane(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyBySelectedScalar_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_1(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svmul_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyBySelectedScalar_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svmul_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyBySelectedScalar_u32_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svmul_lane(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyBySelectedScalar_u64_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_1(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svmul_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MultiplyBySelectedScalar_u16_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svmullb_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyBySelectedScalarWideningEven_s32_s32_nu8_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svmullb_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyBySelectedScalarWideningEven_s16_s16_nu8_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svmullb_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyBySelectedScalarWideningEven_u32_u32_nu8_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svmullb_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyBySelectedScalarWideningEven_u16_u16_nu8_ru32(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svmlalb_lane(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyBySelectedScalarWideningEvenAndAdd_s32_s16_s16_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svmlalb_lane(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyBySelectedScalarWideningEvenAndAdd_s64_s32_s32_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svmlalb_lane(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyBySelectedScalarWideningEvenAndAdd_u32_u16_u16_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svmlalb_lane(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyBySelectedScalarWideningEvenAndAdd_u64_u32_u32_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svmlslb_lane(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyBySelectedScalarWideningEvenAndSubtract_s32_s16_s16_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svmlslb_lane(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyBySelectedScalarWideningEvenAndSubtract_s64_s32_s32_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svmlslb_lane(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyBySelectedScalarWideningEvenAndSubtract_u32_u16_u16_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svmlslb_lane(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyBySelectedScalarWideningEvenAndSubtract_u64_u32_u32_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svmullt_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyBySelectedScalarWideningOdd_s32_s32_nu8_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svmullt_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyBySelectedScalarWideningOdd_s16_s16_nu8_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svmullt_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyBySelectedScalarWideningOdd_u32_u32_nu8_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svmullt_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyBySelectedScalarWideningOdd_u16_u16_nu8_ru32(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svmlalt_lane(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyBySelectedScalarWideningOddAndAdd_s32_s16_s16_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svmlalt_lane(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyBySelectedScalarWideningOddAndAdd_s64_s32_s32_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svmlalt_lane(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyBySelectedScalarWideningOddAndAdd_u32_u16_u16_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svmlalt_lane(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyBySelectedScalarWideningOddAndAdd_u64_u32_u32_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svmlslt_lane(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyBySelectedScalarWideningOddAndSubtract_s32_s16_s16_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svmlslt_lane(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyBySelectedScalarWideningOddAndSubtract_s64_s32_s32_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svmlslt_lane(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyBySelectedScalarWideningOddAndSubtract_u32_u16_u16_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svmlslt_lane(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyBySelectedScalarWideningOddAndSubtract_u64_u32_u32_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqdmulh_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingBySelectedScalarSaturateHigh_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svqdmulh_lane(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingBySelectedScalarSaturateHigh_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_1(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svqdmulh_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyDoublingBySelectedScalarSaturateHigh_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingSaturateHigh_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svqdmulh_s32(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingSaturateHigh_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svqdmulh_s64(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_MultiplyDoublingSaturateHigh_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svqdmulh_s8(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyDoublingSaturateHigh_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svqdmulh_s16(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningAndAddSaturateEven_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svqdmlalb(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningAndAddSaturateEven_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svqdmlalb(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyDoublingWideningAndAddSaturateEven_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svqdmlalb(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningAndAddSaturateEvenOdd_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svqdmlalbt(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningAndAddSaturateEvenOdd_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svqdmlalbt(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyDoublingWideningAndAddSaturateEvenOdd_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svqdmlalbt(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningAndAddSaturateOdd_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svqdmlalt(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningAndAddSaturateOdd_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svqdmlalt(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyDoublingWideningAndAddSaturateOdd_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svqdmlalt(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEven_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svqdmlslb(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEven_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svqdmlslb(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEven_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svqdmlslb(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEvenOdd_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svqdmlslbt(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEvenOdd_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svqdmlslbt(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateEvenOdd_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svqdmlslbt(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateOdd_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svqdmlslt(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateOdd_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svqdmlslt(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyDoublingWideningAndSubtractSaturateOdd_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svqdmlslt(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqdmlalb_lane(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven_s32_s16_s16_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svqdmlalb_lane(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndAddSaturateEven_s64_s32_s32_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqdmlalt_lane(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd_s32_s16_s16_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svqdmlalt_lane(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndAddSaturateOdd_s64_s32_s32_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqdmlslb_lane(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven_s32_s16_s16_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svqdmlslb_lane(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateEven_s64_s32_s32_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqdmlslt_lane(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd_s32_s16_s16_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svqdmlslt_lane(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningBySelectedScalarAndSubtractSaturateOdd_s64_s32_s32_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningSaturateEven_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svqdmullb(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyDoublingWideningSaturateEven_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svqdmullb(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningSaturateEven_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svqdmullb(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svqdmullb_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningSaturateEvenBySelectedScalar_s32_s32_nu8_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqdmullb_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningSaturateEvenBySelectedScalar_s16_s16_nu8_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningSaturateOdd_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svqdmullt(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyDoublingWideningSaturateOdd_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svqdmullt(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningSaturateOdd_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svqdmullt(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svqdmullt_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyDoublingWideningSaturateOddBySelectedScalar_s32_s32_nu8_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqdmullt_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyDoublingWideningSaturateOddBySelectedScalar_s16_s16_nu8_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqrdmulh_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyRoundedDoublingBySelectedScalarSaturateHigh_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svqrdmulh_lane(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyRoundedDoublingBySelectedScalarSaturateHigh_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_1(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svqrdmulh_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyRoundedDoublingBySelectedScalarSaturateHigh_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyRoundedDoublingSaturateAndAddHigh_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svqrdmlah(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyRoundedDoublingSaturateAndAddHigh_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svqrdmlah(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_MultiplyRoundedDoublingSaturateAndAddHigh_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(svqrdmlah(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyRoundedDoublingSaturateAndAddHigh_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(svqrdmlah(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyRoundedDoublingSaturateAndSubtractHigh_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(svqrdmlsh(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyRoundedDoublingSaturateAndSubtractHigh_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(svqrdmlsh(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_MultiplyRoundedDoublingSaturateAndSubtractHigh_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(svqrdmlsh(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyRoundedDoublingSaturateAndSubtractHigh_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(svqrdmlsh(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqrdmlah_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh_s32_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svqrdmlah_lane(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh_s64_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_1(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svqrdmlah_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndAddHigh_s16_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqrdmlsh_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh_s32_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svqrdmlsh_lane(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh_s64_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_1(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svqrdmlsh_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyRoundedDoublingSaturateBySelectedScalarAndSubtractHigh_s16_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyRoundedDoublingSaturateHigh_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svqrdmulh(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyRoundedDoublingSaturateHigh_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svqrdmulh(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_MultiplyRoundedDoublingSaturateHigh_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svqrdmulh(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyRoundedDoublingSaturateHigh_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svqrdmulh(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svmls_lane(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplySubtractBySelectedScalar_s32_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svmls_lane(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplySubtractBySelectedScalar_s64_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_1(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svmls_lane(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplySubtractBySelectedScalar_s16_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svmls_lane(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplySubtractBySelectedScalar_u32_u32_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_3(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svmls_lane(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplySubtractBySelectedScalar_u64_u64_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_1(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svmls_lane(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MultiplySubtractBySelectedScalar_u16_u16_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3) { switch (a3) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MultiplyWideningEven_u8_u8_ru16(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svmullb(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyWideningEven_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svmullb(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyWideningEven_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svmullb(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyWideningEven_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svmullb(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyWideningEven_u32_u32_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svmullb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyWideningEven_u16_u16_ru32(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svmullb(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyWideningEvenAndAdd_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svmlalb(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyWideningEvenAndAdd_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svmlalb(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyWideningEvenAndAdd_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svmlalb(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyWideningEvenAndAdd_u32_u16_u16_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u32(svmlalb(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyWideningEvenAndAdd_u64_u32_u32_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u64(svmlalb(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MultiplyWideningEvenAndAdd_u16_u8_u8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u16(svmlalb(il2x_sve_in_u16(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyWideningEvenAndSubtract_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svmlslb(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyWideningEvenAndSubtract_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svmlslb(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyWideningEvenAndSubtract_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svmlslb(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyWideningEvenAndSubtract_u32_u16_u16_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u32(svmlslb(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyWideningEvenAndSubtract_u64_u32_u32_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u64(svmlslb(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MultiplyWideningEvenAndSubtract_u16_u8_u8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u16(svmlslb(il2x_sve_in_u16(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MultiplyWideningOdd_u8_u8_ru16(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svmullt(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyWideningOdd_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svmullt(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyWideningOdd_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svmullt(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyWideningOdd_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svmullt(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyWideningOdd_u32_u32_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svmullt(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyWideningOdd_u16_u16_ru32(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svmullt(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyWideningOddAndAdd_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svmlalt(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyWideningOddAndAdd_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svmlalt(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyWideningOddAndAdd_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svmlalt(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyWideningOddAndAdd_u32_u16_u16_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u32(svmlalt(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyWideningOddAndAdd_u64_u32_u32_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u64(svmlalt(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MultiplyWideningOddAndAdd_u16_u8_u8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u16(svmlalt(il2x_sve_in_u16(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_MultiplyWideningOddAndSubtract_s32_s16_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s32(svmlslt(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_MultiplyWideningOddAndSubtract_s64_s32_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s64(svmlslt(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_MultiplyWideningOddAndSubtract_s16_s8_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s16(svmlslt(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_MultiplyWideningOddAndSubtract_u32_u16_u16_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u32(svmlslt(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_MultiplyWideningOddAndSubtract_u64_u32_u32_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u64(svmlslt(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_MultiplyWideningOddAndSubtract_u16_u8_u8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u16(svmlslt(il2x_sve_in_u16(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_NegateSaturate_s32_rs32(il2x_sve_neon_s32 a0) { return il2x_sve_out_s32(svqneg_x(svptrue_b32(), il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_NegateSaturate_s64_rs64(il2x_sve_neon_s64 a0) { return il2x_sve_out_s64(svqneg_x(svptrue_b64(), il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_NegateSaturate_s8_rs8(il2x_sve_neon_s8 a0) { return il2x_sve_out_s8(svqneg_x(svptrue_b8(), il2x_sve_in_s8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_NegateSaturate_s16_rs16(il2x_sve_neon_s16 a0) { return il2x_sve_out_s16(svqneg_x(svptrue_b16(), il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_NoMatch_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_unmask_u8(svnmatch(il2x_sve_mask_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_NoMatch_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_unmask_s8(svnmatch(il2x_sve_mask_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_NoMatch_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_unmask_s16(svnmatch(il2x_sve_mask_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_NoMatch_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_unmask_u16(svnmatch(il2x_sve_mask_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_PolynomialMultiply_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svpmul(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_PolynomialMultiply_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svreinterpret_s8_u8(svpmul_u8(svreinterpret_u8_s8(il2x_sve_in_s8(a0)), svreinterpret_u8_s8(il2x_sve_in_s8(a1))))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_PolynomialMultiplyWideningEven_u8_u8_ru16(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svpmullb(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_PolynomialMultiplyWideningEven_u32_u32_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svpmullb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_PolynomialMultiplyWideningOdd_u8_u8_ru16(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svpmullt(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_PolynomialMultiplyWideningOdd_u32_u32_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svpmullt(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ReciprocalEstimate_u32_ru32(il2x_sve_neon_u32 a0) { return il2x_sve_out_u32(svrecpe_x(svptrue_b32(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ReciprocalSqrtEstimate_u32_ru32(il2x_sve_neon_u32 a0) { return il2x_sve_out_u32(svrsqrte_x(svptrue_b32(), il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SaturatingExtractNarrowingLower_s32_rs16(il2x_sve_neon_s32 a0) { return il2x_sve_out_s16(svqxtnb(il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SaturatingExtractNarrowingLower_s64_rs32(il2x_sve_neon_s64 a0) { return il2x_sve_out_s32(svqxtnb(il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_SaturatingExtractNarrowingLower_s16_rs8(il2x_sve_neon_s16 a0) { return il2x_sve_out_s8(svqxtnb(il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SaturatingExtractNarrowingLower_u32_ru16(il2x_sve_neon_u32 a0) { return il2x_sve_out_u16(svqxtnb(il2x_sve_in_u32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SaturatingExtractNarrowingLower_u64_ru32(il2x_sve_neon_u64 a0) { return il2x_sve_out_u32(svqxtnb(il2x_sve_in_u64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_SaturatingExtractNarrowingLower_u16_ru8(il2x_sve_neon_u16 a0) { return il2x_sve_out_u8(svqxtnb(il2x_sve_in_u16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_SaturatingExtractNarrowingUpper_u8_u16_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u8(svqxtnt(il2x_sve_in_u8(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SaturatingExtractNarrowingUpper_s32_s64_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s32(svqxtnt(il2x_sve_in_s32(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_SaturatingExtractNarrowingUpper_s8_s16_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s8(svqxtnt(il2x_sve_in_s8(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SaturatingExtractNarrowingUpper_s16_s32_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s16(svqxtnt(il2x_sve_in_s16(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SaturatingExtractNarrowingUpper_u32_u64_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u32(svqxtnt(il2x_sve_in_u32(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SaturatingExtractNarrowingUpper_u16_u32_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u16(svqxtnt(il2x_sve_in_u16(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SaturatingExtractUnsignedNarrowingLower_s32_ru16(il2x_sve_neon_s32 a0) { return il2x_sve_out_u16(svqxtunb(il2x_sve_in_s32(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SaturatingExtractUnsignedNarrowingLower_s64_ru32(il2x_sve_neon_s64 a0) { return il2x_sve_out_u32(svqxtunb(il2x_sve_in_s64(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_SaturatingExtractUnsignedNarrowingLower_s16_ru8(il2x_sve_neon_s16 a0) { return il2x_sve_out_u8(svqxtunb(il2x_sve_in_s16(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_SaturatingExtractUnsignedNarrowingUpper_u8_s16_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_u8(svqxtunt(il2x_sve_in_u8(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SaturatingExtractUnsignedNarrowingUpper_u32_s64_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_u32(svqxtunt(il2x_sve_in_u32(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SaturatingExtractUnsignedNarrowingUpper_u16_s32_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_u16(svqxtunt(il2x_sve_in_u16(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitNarrowingNonTemporal_s64_u64_s64_rv(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_s64 a2) { svstnt1h_scatter(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitNarrowingNonTemporal_s64_ps16_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svstnt1h_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitNarrowingNonTemporal_s64_ps16_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svstnt1h_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitNarrowingNonTemporal_u64_u64_u64_rv(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { svstnt1h_scatter(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitNarrowingNonTemporal_u64_pu16_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svstnt1h_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitNarrowingNonTemporal_u64_pu16_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svstnt1h_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_s32_ps16_u32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_s32 a3) { svstnt1h_scatter_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_s64_ps16_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svstnt1h_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_s64_ps16_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svstnt1h_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s16*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_u32_pu16_u32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_u32 a3) { svstnt1h_scatter_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_u64_pu16_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svstnt1h_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter16BitWithByteOffsetsNarrowingNonTemporal_u64_pu16_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svstnt1h_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u16*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter32BitNarrowingNonTemporal_s64_u64_s64_rv(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_s64 a2) { svstnt1w_scatter(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter32BitNarrowingNonTemporal_s64_ps32_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svstnt1w_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter32BitNarrowingNonTemporal_s64_ps32_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svstnt1w_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter32BitNarrowingNonTemporal_u64_u64_u64_rv(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { svstnt1w_scatter(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter32BitNarrowingNonTemporal_u64_pu32_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svstnt1w_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter32BitNarrowingNonTemporal_u64_pu32_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svstnt1w_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter32BitWithByteOffsetsNarrowingNonTemporal_s64_ps32_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svstnt1w_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter32BitWithByteOffsetsNarrowingNonTemporal_s64_ps32_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svstnt1w_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter32BitWithByteOffsetsNarrowingNonTemporal_u64_pu32_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svstnt1w_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter32BitWithByteOffsetsNarrowingNonTemporal_u64_pu32_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svstnt1w_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter8BitNarrowingNonTemporal_s64_u64_s64_rv(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_s64 a2) { svstnt1b_scatter(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter8BitNarrowingNonTemporal_u64_u64_u64_rv(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { svstnt1b_scatter(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_s32_ps8_u32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_s32 a3) { svstnt1b_scatter_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_s64_ps8_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svstnt1b_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_s64_ps8_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svstnt1b_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s8*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_u32_pu8_u32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_u32 a3) { svstnt1b_scatter_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_u64_pu8_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svstnt1b_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_Scatter8BitWithByteOffsetsNarrowingNonTemporal_u64_pu8_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svstnt1b_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u8*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterNonTemporal_f64_u64_f64_rv(il2x_sve_neon_f64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_f64 a2) { svstnt1_scatter(il2x_sve_mask_f64(a0), il2x_sve_in_u64(a1), il2x_sve_in_f64(a2)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterNonTemporal_f64_pf64_s64_f64_rv(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_f64 a3) { svstnt1_scatter_index(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_f64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterNonTemporal_f64_pf64_u64_f64_rv(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_f64 a3) { svstnt1_scatter_index(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_f64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterNonTemporal_s64_u64_s64_rv(il2x_sve_neon_s64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_s64 a2) { svstnt1_scatter(il2x_sve_mask_s64(a0), il2x_sve_in_u64(a1), il2x_sve_in_s64(a2)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterNonTemporal_s64_ps64_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svstnt1_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterNonTemporal_s64_ps64_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svstnt1_scatter_index(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterNonTemporal_u64_u64_u64_rv(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { svstnt1_scatter(il2x_sve_mask_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterNonTemporal_u64_pu64_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svstnt1_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterNonTemporal_u64_pu64_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svstnt1_scatter_index(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterWithByteOffsetsNonTemporal_f64_pf64_s64_f64_rv(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_f64 a3) { svstnt1_scatter_offset(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_f64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterWithByteOffsetsNonTemporal_f64_pf64_u64_f64_rv(il2x_sve_neon_f64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_f64 a3) { svstnt1_scatter_offset(il2x_sve_mask_f64(a0), (il2x_sve_scalar_f64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_f64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterWithByteOffsetsNonTemporal_f32_pf32_u32_f32_rv(il2x_sve_neon_f32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_f32 a3) { svstnt1_scatter_offset(il2x_sve_mask_f32(a0), (il2x_sve_scalar_f32*)a1, il2x_sve_in_u32(a2), il2x_sve_in_f32(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterWithByteOffsetsNonTemporal_s32_ps32_u32_s32_rv(il2x_sve_neon_s32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_s32 a3) { svstnt1_scatter_offset(il2x_sve_mask_s32(a0), (il2x_sve_scalar_s32*)a1, il2x_sve_in_u32(a2), il2x_sve_in_s32(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterWithByteOffsetsNonTemporal_s64_ps64_s64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_s64 a3) { svstnt1_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterWithByteOffsetsNonTemporal_s64_ps64_u64_s64_rv(il2x_sve_neon_s64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_s64 a3) { svstnt1_scatter_offset(il2x_sve_mask_s64(a0), (il2x_sve_scalar_s64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_s64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterWithByteOffsetsNonTemporal_u32_pu32_u32_u32_rv(il2x_sve_neon_u32 a0, void* a1, il2x_sve_neon_u32 a2, il2x_sve_neon_u32 a3) { svstnt1_scatter_offset(il2x_sve_mask_u32(a0), (il2x_sve_scalar_u32*)a1, il2x_sve_in_u32(a2), il2x_sve_in_u32(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterWithByteOffsetsNonTemporal_u64_pu64_s64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_s64 a2, il2x_sve_neon_u64 a3) { svstnt1_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_s64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE void il2x_sv2_ScatterWithByteOffsetsNonTemporal_u64_pu64_u64_u64_rv(il2x_sve_neon_u64 a0, void* a1, il2x_sve_neon_u64 a2, il2x_sve_neon_u64 a3) { svstnt1_scatter_offset(il2x_sve_mask_u64(a0), (il2x_sve_scalar_u64*)a1, il2x_sve_in_u64(a2), il2x_sve_in_u64(a3)); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftArithmeticRounded_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svrshl_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_ShiftArithmeticRounded_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svrshl_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftArithmeticRounded_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svrshl_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftArithmeticRounded_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svrshl_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftArithmeticRoundedSaturate_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svqrshl_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_ShiftArithmeticRoundedSaturate_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svqrshl_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftArithmeticRoundedSaturate_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svqrshl_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftArithmeticRoundedSaturate_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svqrshl_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftArithmeticSaturate_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svqshl_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_ShiftArithmeticSaturate_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svqshl_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftArithmeticSaturate_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svqshl_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftArithmeticSaturate_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svqshl_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svsli(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftLeftAndInsert_u8_u8_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svsli(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftLeftAndInsert_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_31(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svsli(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_ShiftLeftAndInsert_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_63(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svsli(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftLeftAndInsert_s8_s8_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svsli(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftLeftAndInsert_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_15(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svsli(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftLeftAndInsert_u32_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_31(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svsli(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_ShiftLeftAndInsert_u64_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_63(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svsli(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftLeftAndInsert_u16_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_0_15(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftLeftLogicalSaturate_u8_s8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_u8(svqshl_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftLeftLogicalSaturate_u32_s32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_u32(svqshl_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_ShiftLeftLogicalSaturate_u64_s64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_u64(svqshl_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftLeftLogicalSaturate_u16_s16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_u16(svqshl_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_s16(a1))); }
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svqshlu_x(svptrue_b32(), il2x_sve_in_s32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftLeftLogicalSaturateUnsigned_s32_nu8_ru32(il2x_sve_neon_s32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_31(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svqshlu_x(svptrue_b64(), il2x_sve_in_s64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_ShiftLeftLogicalSaturateUnsigned_s64_nu8_ru64(il2x_sve_neon_s64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_63(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svqshlu_x(svptrue_b8(), il2x_sve_in_s8(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftLeftLogicalSaturateUnsigned_s8_nu8_ru8(il2x_sve_neon_s8 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svqshlu_x(svptrue_b16(), il2x_sve_in_s16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftLeftLogicalSaturateUnsigned_s16_nu8_ru16(il2x_sve_neon_s16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_15(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svshllb(il2x_sve_in_u8(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftLeftLogicalWideningEven_u8_nu8_ru16(il2x_sve_neon_u8 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svshllb(il2x_sve_in_s32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_ShiftLeftLogicalWideningEven_s32_nu8_rs64(il2x_sve_neon_s32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_31(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svshllb(il2x_sve_in_s8(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftLeftLogicalWideningEven_s8_nu8_rs16(il2x_sve_neon_s8 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svshllb(il2x_sve_in_s16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftLeftLogicalWideningEven_s16_nu8_rs32(il2x_sve_neon_s16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_15(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svshllb(il2x_sve_in_u32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_ShiftLeftLogicalWideningEven_u32_nu8_ru64(il2x_sve_neon_u32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_31(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svshllb(il2x_sve_in_u16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftLeftLogicalWideningEven_u16_nu8_ru32(il2x_sve_neon_u16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_15(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svshllt(il2x_sve_in_u8(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftLeftLogicalWideningOdd_u8_nu8_ru16(il2x_sve_neon_u8 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svshllt(il2x_sve_in_s32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_ShiftLeftLogicalWideningOdd_s32_nu8_rs64(il2x_sve_neon_s32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_31(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svshllt(il2x_sve_in_s8(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftLeftLogicalWideningOdd_s8_nu8_rs16(il2x_sve_neon_s8 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_7(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svshllt(il2x_sve_in_s16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftLeftLogicalWideningOdd_s16_nu8_rs32(il2x_sve_neon_s16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_15(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svshllt(il2x_sve_in_u32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_ShiftLeftLogicalWideningOdd_u32_nu8_ru64(il2x_sve_neon_u32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_31(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svshllt(il2x_sve_in_u16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftLeftLogicalWideningOdd_u16_nu8_ru32(il2x_sve_neon_u16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_0_15(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftLogicalRounded_u8_s8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_u8(svrshl_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftLogicalRounded_u32_s32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_u32(svrshl_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_ShiftLogicalRounded_u64_s64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_u64(svrshl_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftLogicalRounded_u16_s16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_u16(svrshl_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftLogicalRoundedSaturate_u8_s8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_u8(svqrshl_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftLogicalRoundedSaturate_u32_s32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_u32(svqrshl_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_ShiftLogicalRoundedSaturate_u64_s64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_u64(svqrshl_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftLogicalRoundedSaturate_u16_s16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_u16(svqrshl_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_s16(a1))); }
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svsri(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightAndInsert_u8_u8_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svsri(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightAndInsert_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svsri(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_ShiftRightAndInsert_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_64(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svsri(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightAndInsert_s8_s8_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svsri(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightAndInsert_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svsri(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightAndInsert_u32_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svsri(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_ShiftRightAndInsert_u64_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_64(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svsri(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightAndInsert_u16_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svsra(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightArithmeticAdd_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svsra(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_ShiftRightArithmeticAdd_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_64(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svsra(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightArithmeticAdd_s8_s8_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svsra(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightArithmeticAdd_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svqshrnb(il2x_sve_in_s32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightArithmeticNarrowingSaturateEven_s32_nu8_rs16(il2x_sve_neon_s32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqshrnb(il2x_sve_in_s64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightArithmeticNarrowingSaturateEven_s64_nu8_rs32(il2x_sve_neon_s64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svqshrnb(il2x_sve_in_s16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightArithmeticNarrowingSaturateEven_s16_nu8_rs8(il2x_sve_neon_s16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqshrnt(il2x_sve_in_s32(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightArithmeticNarrowingSaturateOdd_s32_s64_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svqshrnt(il2x_sve_in_s8(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightArithmeticNarrowingSaturateOdd_s8_s16_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svqshrnt(il2x_sve_in_s16(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightArithmeticNarrowingSaturateOdd_s16_s32_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svqshrunb(il2x_sve_in_s32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedEven_s32_nu8_ru16(il2x_sve_neon_s32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svqshrunb(il2x_sve_in_s64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedEven_s64_nu8_ru32(il2x_sve_neon_s64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svqshrunb(il2x_sve_in_s16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedEven_s16_nu8_ru8(il2x_sve_neon_s16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svqshrunt(il2x_sve_in_u8(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedOdd_u8_s16_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svqshrunt(il2x_sve_in_u32(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedOdd_u32_s64_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svqshrunt(il2x_sve_in_u16(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightArithmeticNarrowingSaturateUnsignedOdd_u16_s32_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svrshr_x(svptrue_b32(), il2x_sve_in_s32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightArithmeticRounded_s32_nu8_rs32(il2x_sve_neon_s32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svrshr_x(svptrue_b64(), il2x_sve_in_s64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_ShiftRightArithmeticRounded_s64_nu8_rs64(il2x_sve_neon_s64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_64(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svrshr_x(svptrue_b8(), il2x_sve_in_s8(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightArithmeticRounded_s8_nu8_rs8(il2x_sve_neon_s8 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svrshr_x(svptrue_b16(), il2x_sve_in_s16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightArithmeticRounded_s16_nu8_rs16(il2x_sve_neon_s16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svrsra(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightArithmeticRoundedAdd_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svrsra(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_ShiftRightArithmeticRoundedAdd_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_64(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svrsra(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightArithmeticRoundedAdd_s8_s8_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svrsra(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightArithmeticRoundedAdd_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svqrshrnb(il2x_sve_in_s32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateEven_s32_nu8_rs16(il2x_sve_neon_s32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqrshrnb(il2x_sve_in_s64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateEven_s64_nu8_rs32(il2x_sve_neon_s64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svqrshrnb(il2x_sve_in_s16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateEven_s16_nu8_rs8(il2x_sve_neon_s16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svqrshrnt(il2x_sve_in_s32(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateOdd_s32_s64_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svqrshrnt(il2x_sve_in_s8(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateOdd_s8_s16_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svqrshrnt(il2x_sve_in_s16(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateOdd_s16_s32_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svqrshrunb(il2x_sve_in_s32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven_s32_nu8_ru16(il2x_sve_neon_s32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svqrshrunb(il2x_sve_in_s64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven_s64_nu8_ru32(il2x_sve_neon_s64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svqrshrunb(il2x_sve_in_s16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedEven_s16_nu8_ru8(il2x_sve_neon_s16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svqrshrunt(il2x_sve_in_u8(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd_u8_s16_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svqrshrunt(il2x_sve_in_u32(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd_u32_s64_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svqrshrunt(il2x_sve_in_u16(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightArithmeticRoundedNarrowingSaturateUnsignedOdd_u16_s32_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svsra(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightLogicalAdd_u8_u8_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svsra(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightLogicalAdd_u32_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svsra(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_ShiftRightLogicalAdd_u64_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_64(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svsra(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightLogicalAdd_u16_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svshrnb(il2x_sve_in_s32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightLogicalNarrowingEven_s32_nu8_rs16(il2x_sve_neon_s32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svshrnb(il2x_sve_in_s64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightLogicalNarrowingEven_s64_nu8_rs32(il2x_sve_neon_s64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svshrnb(il2x_sve_in_s16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightLogicalNarrowingEven_s16_nu8_rs8(il2x_sve_neon_s16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svshrnb(il2x_sve_in_u32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightLogicalNarrowingEven_u32_nu8_ru16(il2x_sve_neon_u32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svshrnb(il2x_sve_in_u64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightLogicalNarrowingEven_u64_nu8_ru32(il2x_sve_neon_u64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svshrnb(il2x_sve_in_u16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightLogicalNarrowingEven_u16_nu8_ru8(il2x_sve_neon_u16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svshrnt(il2x_sve_in_u8(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightLogicalNarrowingOdd_u8_u16_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svshrnt(il2x_sve_in_s32(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightLogicalNarrowingOdd_s32_s64_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svshrnt(il2x_sve_in_s8(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightLogicalNarrowingOdd_s8_s16_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svshrnt(il2x_sve_in_s16(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightLogicalNarrowingOdd_s16_s32_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svshrnt(il2x_sve_in_u32(a0), il2x_sve_in_u64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightLogicalNarrowingOdd_u32_u64_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svshrnt(il2x_sve_in_u16(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightLogicalNarrowingOdd_u16_u32_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svqshrnb(il2x_sve_in_u32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightLogicalNarrowingSaturateEven_u32_nu8_ru16(il2x_sve_neon_u32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svqshrnb(il2x_sve_in_u64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightLogicalNarrowingSaturateEven_u64_nu8_ru32(il2x_sve_neon_u64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svqshrnb(il2x_sve_in_u16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightLogicalNarrowingSaturateEven_u16_nu8_ru8(il2x_sve_neon_u16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svqshrnt(il2x_sve_in_u8(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightLogicalNarrowingSaturateOdd_u8_u16_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svqshrnt(il2x_sve_in_u32(a0), il2x_sve_in_u64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightLogicalNarrowingSaturateOdd_u32_u64_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svqshrnt(il2x_sve_in_u16(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightLogicalNarrowingSaturateOdd_u16_u32_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svrshr_x(svptrue_b8(), il2x_sve_in_u8(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightLogicalRounded_u8_nu8_ru8(il2x_sve_neon_u8 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svrshr_x(svptrue_b32(), il2x_sve_in_u32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightLogicalRounded_u32_nu8_ru32(il2x_sve_neon_u32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svrshr_x(svptrue_b64(), il2x_sve_in_u64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_ShiftRightLogicalRounded_u64_nu8_ru64(il2x_sve_neon_u64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_64(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svrshr_x(svptrue_b16(), il2x_sve_in_u16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightLogicalRounded_u16_nu8_ru16(il2x_sve_neon_u16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svrsra(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightLogicalRoundedAdd_u8_u8_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svrsra(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightLogicalRoundedAdd_u32_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svrsra(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_ShiftRightLogicalRoundedAdd_u64_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_64(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svrsra(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightLogicalRoundedAdd_u16_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svrshrnb(il2x_sve_in_s32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_s32_nu8_rs16(il2x_sve_neon_s32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svrshrnb(il2x_sve_in_s64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_s64_nu8_rs32(il2x_sve_neon_s64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svrshrnb(il2x_sve_in_s16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_s16_nu8_rs8(il2x_sve_neon_s16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svrshrnb(il2x_sve_in_u32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_u32_nu8_ru16(il2x_sve_neon_u32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svrshrnb(il2x_sve_in_u64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_u64_nu8_ru32(il2x_sve_neon_u64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svrshrnb(il2x_sve_in_u16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightLogicalRoundedNarrowingEven_u16_nu8_ru8(il2x_sve_neon_u16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svrshrnt(il2x_sve_in_u8(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_u8_u16_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svrshrnt(il2x_sve_in_s32(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_s32_s64_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svrshrnt(il2x_sve_in_s8(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_s8_s16_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svrshrnt(il2x_sve_in_s16(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_s16_s32_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svrshrnt(il2x_sve_in_u32(a0), il2x_sve_in_u64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_u32_u64_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svrshrnt(il2x_sve_in_u16(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightLogicalRoundedNarrowingOdd_u16_u32_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svqrshrnb(il2x_sve_in_u32(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateEven_u32_nu8_ru16(il2x_sve_neon_u32 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svqrshrnb(il2x_sve_in_u64(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateEven_u64_nu8_ru32(il2x_sve_neon_u64 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svqrshrnb(il2x_sve_in_u16(a0), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateEven_u16_nu8_ru8(il2x_sve_neon_u16 a0, int a1) { switch (a1) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svqrshrnt(il2x_sve_in_u8(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateOdd_u8_u16_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svqrshrnt(il2x_sve_in_u32(a0), il2x_sve_in_u64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateOdd_u32_u64_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svqrshrnt(il2x_sve_in_u16(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_ShiftRightLogicalRoundedNarrowingSaturateOdd_u16_u32_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SubtractBorrowWideningEven_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svsbclb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_SubtractBorrowWideningEven_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svsbclb(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SubtractBorrowWideningOdd_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svsbclt(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_SubtractBorrowWideningOdd_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svsbclt(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SubtractHighNarrowingEven_s32_s32_rs16(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s16(svsubhnb(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SubtractHighNarrowingEven_s64_s64_rs32(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s32(svsubhnb(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_SubtractHighNarrowingEven_s16_s16_rs8(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s8(svsubhnb(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SubtractHighNarrowingEven_u32_u32_ru16(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u16(svsubhnb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SubtractHighNarrowingEven_u64_u64_ru32(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u32(svsubhnb(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_SubtractHighNarrowingEven_u16_u16_ru8(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u8(svsubhnb(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_SubtractHighNarrowingOdd_u8_u16_u16_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u8(svsubhnt(il2x_sve_in_u8(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SubtractHighNarrowingOdd_s32_s64_s64_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s32(svsubhnt(il2x_sve_in_s32(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_SubtractHighNarrowingOdd_s8_s16_s16_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s8(svsubhnt(il2x_sve_in_s8(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SubtractHighNarrowingOdd_s16_s32_s32_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s16(svsubhnt(il2x_sve_in_s16(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SubtractHighNarrowingOdd_u32_u64_u64_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u32(svsubhnt(il2x_sve_in_u32(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SubtractHighNarrowingOdd_u16_u32_u32_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u16(svsubhnt(il2x_sve_in_u16(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SubtractRoundedHighNarrowingEven_s32_s32_rs16(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s16(svrsubhnb(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SubtractRoundedHighNarrowingEven_s64_s64_rs32(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s32(svrsubhnb(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_SubtractRoundedHighNarrowingEven_s16_s16_rs8(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s8(svrsubhnb(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SubtractRoundedHighNarrowingEven_u32_u32_ru16(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u16(svrsubhnb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SubtractRoundedHighNarrowingEven_u64_u64_ru32(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u32(svrsubhnb(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_SubtractRoundedHighNarrowingEven_u16_u16_ru8(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u8(svrsubhnb(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_SubtractRoundedHighNarrowingOdd_u8_u16_u16_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u8(svrsubhnt(il2x_sve_in_u8(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SubtractRoundedHighNarrowingOdd_s32_s64_s64_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s32(svrsubhnt(il2x_sve_in_s32(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_SubtractRoundedHighNarrowingOdd_s8_s16_s16_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s8(svrsubhnt(il2x_sve_in_s8(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SubtractRoundedHighNarrowingOdd_s16_s32_s32_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s16(svrsubhnt(il2x_sve_in_s16(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SubtractRoundedHighNarrowingOdd_u32_u64_u64_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u32(svrsubhnt(il2x_sve_in_u32(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SubtractRoundedHighNarrowingOdd_u16_u32_u32_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u16(svrsubhnt(il2x_sve_in_u16(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_SubtractSaturate_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svqsub_x(svptrue_b8(), il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SubtractSaturate_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s32(svqsub_x(svptrue_b32(), il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_SubtractSaturate_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svqsub_x(svptrue_b64(), il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_SubtractSaturate_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s8(svqsub_x(svptrue_b8(), il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SubtractSaturate_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s16(svqsub_x(svptrue_b16(), il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SubtractSaturate_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svqsub_x(svptrue_b32(), il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_SubtractSaturate_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svqsub_x(svptrue_b64(), il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SubtractSaturate_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u16(svqsub_x(svptrue_b16(), il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SubtractWideningEven_u8_u8_ru16(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svsublb(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_SubtractWideningEven_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svsublb(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SubtractWideningEven_s32_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svsubwb(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_SubtractWideningEven_s64_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svsubwb(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SubtractWideningEven_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svsublb(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SubtractWideningEven_s16_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svsubwb(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SubtractWideningEven_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svsublb(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_SubtractWideningEven_u32_u32_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svsublb(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SubtractWideningEven_u32_u16_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svsubwb(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_SubtractWideningEven_u64_u32_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svsubwb(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SubtractWideningEven_u16_u8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svsubwb(il2x_sve_in_u16(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SubtractWideningEven_u16_u16_ru32(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svsublb(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_SubtractWideningEvenOdd_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svsublbt(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SubtractWideningEvenOdd_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svsublbt(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SubtractWideningEvenOdd_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svsublbt(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SubtractWideningOdd_u8_u8_ru16(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svsublt(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_SubtractWideningOdd_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svsublt(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SubtractWideningOdd_s32_s16_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svsubwt(il2x_sve_in_s32(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_SubtractWideningOdd_s64_s32_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svsubwt(il2x_sve_in_s64(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SubtractWideningOdd_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svsublt(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SubtractWideningOdd_s16_s8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svsubwt(il2x_sve_in_s16(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SubtractWideningOdd_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svsublt(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_SubtractWideningOdd_u32_u32_ru64(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svsublt(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SubtractWideningOdd_u32_u16_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svsubwt(il2x_sve_in_u32(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_SubtractWideningOdd_u64_u32_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u64(svsubwt(il2x_sve_in_u64(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_SubtractWideningOdd_u16_u8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u16(svsubwt(il2x_sve_in_u16(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_SubtractWideningOdd_u16_u16_ru32(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1) { return il2x_sve_out_u32(svsublt(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_SubtractWideningOddEven_s32_s32_rs64(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1) { return il2x_sve_out_s64(svsubltb(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_SubtractWideningOddEven_s8_s8_rs16(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1) { return il2x_sve_out_s16(svsubltb(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_SubtractWideningOddEven_s16_s16_rs32(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1) { return il2x_sve_out_s32(svsubltb(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_tbl2_u8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(svtbl2_u8(svcreate2_u8(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1)), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_tbl2_f64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_f64(svtbl2_f64(svcreate2_f64(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1)), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_tbl2_f32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_f32(svtbl2_f32(svcreate2_f32(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1)), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_tbl2_s32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svtbl2_s32(svcreate2_s32(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1)), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_tbl2_s64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svtbl2_s64(svcreate2_s64(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1)), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_tbl2_s8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_s8(svtbl2_s8(svcreate2_s8(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1)), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_tbl2_s16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_s16(svtbl2_s16(svcreate2_s16(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1)), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_tbl2_u32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svtbl2_u32(svcreate2_u32(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1)), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_tbl2_u64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svtbl2_u64(svcreate2_u64(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1)), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_tbl2_u16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(svtbl2_u16(svcreate2_u16(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1)), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_VectorTableLookupExtension_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(svtbx(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f64 il2x_sv2_VectorTableLookupExtension_f64_f64_u64_rf64(il2x_sve_neon_f64 a0, il2x_sve_neon_f64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_f64(svtbx(il2x_sve_in_f64(a0), il2x_sve_in_f64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_sv2_VectorTableLookupExtension_f32_f32_u32_rf32(il2x_sve_neon_f32 a0, il2x_sve_neon_f32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_f32(svtbx(il2x_sve_in_f32(a0), il2x_sve_in_f32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_VectorTableLookupExtension_s32_s32_u32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_s32(svtbx(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_VectorTableLookupExtension_s64_s64_u64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_s64(svtbx(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_VectorTableLookupExtension_s8_s8_u8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_s8(svtbx(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_VectorTableLookupExtension_s16_s16_u16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_s16(svtbx(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_VectorTableLookupExtension_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(svtbx(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_VectorTableLookupExtension_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(svtbx(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_VectorTableLookupExtension_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(svtbx(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_Xor_u8_u8_u8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u8(sveor3(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_Xor_s32_s32_s32_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, il2x_sve_neon_s32 a2) { return il2x_sve_out_s32(sveor3(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), il2x_sve_in_s32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_Xor_s64_s64_s64_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, il2x_sve_neon_s64 a2) { return il2x_sve_out_s64(sveor3(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), il2x_sve_in_s64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_Xor_s8_s8_s8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s8(sveor3(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_Xor_s16_s16_s16_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, il2x_sve_neon_s16 a2) { return il2x_sve_out_s16(sveor3(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), il2x_sve_in_s16(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_Xor_u32_u32_u32_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, il2x_sve_neon_u32 a2) { return il2x_sve_out_u32(sveor3(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), il2x_sve_in_u32(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_Xor_u64_u64_u64_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, il2x_sve_neon_u64 a2) { return il2x_sve_out_u64(sveor3(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), il2x_sve_in_u64(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_Xor_u16_u16_u16_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_u16(sveor3(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), il2x_sve_in_u16(a2))); }
#define IL2X_SV2_OF(n_) il2x_sve_out_u8(svxar(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_sv2_XorRotateRight_u8_u8_nu8_ru8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s32(svxar(il2x_sve_in_s32(a0), il2x_sve_in_s32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_sv2_XorRotateRight_s32_s32_nu8_rs32(il2x_sve_neon_s32 a0, il2x_sve_neon_s32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s64(svxar(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_XorRotateRight_s64_s64_nu8_rs64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_64(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s8(svxar(il2x_sve_in_s8(a0), il2x_sve_in_s8(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s8 il2x_sv2_XorRotateRight_s8_s8_nu8_rs8(il2x_sve_neon_s8 a0, il2x_sve_neon_s8 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_8(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_s16(svxar(il2x_sve_in_s16(a0), il2x_sve_in_s16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s16 il2x_sv2_XorRotateRight_s16_s16_nu8_rs16(il2x_sve_neon_s16 a0, il2x_sve_neon_s16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u32(svxar(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_XorRotateRight_u32_u32_nu8_ru32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_32(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u64(svxar(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_XorRotateRight_u64_u64_nu8_ru64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_64(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
#define IL2X_SV2_OF(n_) il2x_sve_out_u16(svxar(il2x_sve_in_u16(a0), il2x_sve_in_u16(a1), n_))
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_sv2_XorRotateRight_u16_u16_nu8_ru16(il2x_sve_neon_u16 a0, il2x_sve_neon_u16 a1, int a2) { switch (a2) { IL2X_SV2_CASES_1_16(IL2X_SV2_OF) } }
#undef IL2X_SV2_OF
/* ---- end of generated: SVE2 ---- */

/* the two options of SVE2 that .NET has classes for: SveSha3 (RAX1) and SveSm4 */
#if defined(__ARM_FEATURE_SVE2_SHA3)
IL2X_SIMD_INLINE il2x_sve_neon_s64 il2x_sv2_rax1_s64(il2x_sve_neon_s64 a0, il2x_sve_neon_s64 a1) { return il2x_sve_out_s64(svrax1_s64(il2x_sve_in_s64(a0), il2x_sve_in_s64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_sv2_rax1_u64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svrax1_u64(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
#endif
#if defined(__ARM_FEATURE_SVE2_SM4)
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_sm4e_u32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svsm4e_u32(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_sv2_sm4ekey_u32(il2x_sve_neon_u32 a0, il2x_sve_neon_u32 a1) { return il2x_sve_out_u32(svsm4ekey_u32(il2x_sve_in_u32(a0), il2x_sve_in_u32(a1))); }
#endif

/*
 * The options of SVE2 that .NET has no class for (System.Runtime.Intrinsics.Extensions.Arm): the AES instructions with the
 * product of polynomials of 64 bits (SveAes, SvePmull128: one option of the compilers) and the bit
 * permutations (SveBitperm).
 */
#if defined(__ARM_FEATURE_SVE2_AES)
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svo_aesd_u8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svaesd_u8(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svo_aese_u8(il2x_sve_neon_u8 a0, il2x_sve_neon_u8 a1) { return il2x_sve_out_u8(svaese_u8(il2x_sve_in_u8(a0), il2x_sve_in_u8(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svo_aesimc_u8(il2x_sve_neon_u8 a0) { return il2x_sve_out_u8(svaesimc_u8(il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u8 il2x_svo_aesmc_u8(il2x_sve_neon_u8 a0) { return il2x_sve_out_u8(svaesmc_u8(il2x_sve_in_u8(a0))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svo_pmullb_pair_u64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svpmullb_pair_u64(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
IL2X_SIMD_INLINE il2x_sve_neon_u64 il2x_svo_pmullt_pair_u64(il2x_sve_neon_u64 a0, il2x_sve_neon_u64 a1) { return il2x_sve_out_u64(svpmullt_pair_u64(il2x_sve_in_u64(a0), il2x_sve_in_u64(a1))); }
#endif
#if defined(__ARM_FEATURE_SVE2_BITPERM)
#define IL2X_SVO_BITS(s) \
IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_svo_bdep_##s(il2x_sve_neon_##s a0, il2x_sve_neon_##s a1) { return il2x_sve_out_##s(svbdep_##s(il2x_sve_in_##s(a0), il2x_sve_in_##s(a1))); } \
IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_svo_bext_##s(il2x_sve_neon_##s a0, il2x_sve_neon_##s a1) { return il2x_sve_out_##s(svbext_##s(il2x_sve_in_##s(a0), il2x_sve_in_##s(a1))); } \
IL2X_SIMD_INLINE il2x_sve_neon_##s il2x_svo_bgrp_##s(il2x_sve_neon_##s a0, il2x_sve_neon_##s a1) { return il2x_sve_out_##s(svbgrp_##s(il2x_sve_in_##s(a0), il2x_sve_in_##s(a1))); }
IL2X_SVO_BITS(u8)
IL2X_SVO_BITS(u16)
IL2X_SVO_BITS(u32)
IL2X_SVO_BITS(u64)
#endif
#endif

/*
 * The options of SVE that .NET has no class for (System.Runtime.Intrinsics.Extensions.Arm): the products of bytes of mixed signs
 * (SveI8mm) and BFloat16 (SveBf16), which need SVE and not SVE2. A BFloat16 number is 16 bits in a vector of
 * ushort to a method. GCC 12 has the BFloat16 functions and does not define __ARM_FEATURE_SVE_BF16, so the
 * macros of SVE and of BFloat16 are asked for. An index is one case for each value, as in the generated
 * blocks. The sum with the signed bytes on the left is written as the instruction it is, USDOT with its
 * operands exchanged: GCC 12.2 exchanges nothing for svsudot_s32 and so multiplies the wrong way round.
 */
#define IL2X_SVO_CASES_0_3(F) case 0: return F(0); case 1: return F(1); case 2: return F(2); default: return F(3);
#define IL2X_SVO_CASES_0_7(F) case 0: return F(0); case 1: return F(1); case 2: return F(2); case 3: return F(3); case 4: return F(4); case 5: return F(5); case 6: return F(6); default: return F(7);
#if defined(__ARM_FEATURE_SVE_MATMUL_INT8)
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svo_usdot_s32(il2x_sve_neon_s32 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s32(svusdot_s32(il2x_sve_in_s32(a0), il2x_sve_in_u8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svo_sudot_s32(il2x_sve_neon_s32 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_s32(svusdot_s32(il2x_sve_in_s32(a0), il2x_sve_in_u8(a2), il2x_sve_in_s8(a1))); }
#define IL2X_SVO_OF(n_) il2x_sve_out_s32(svusdot_lane_s32(il2x_sve_in_s32(a0), il2x_sve_in_u8(a1), il2x_sve_in_s8(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svo_usdot_lane_s32(il2x_sve_neon_s32 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_s8 a2, int a3) { switch (a3) { IL2X_SVO_CASES_0_3(IL2X_SVO_OF) } }
#undef IL2X_SVO_OF
#define IL2X_SVO_OF(n_) il2x_sve_out_s32(svsudot_lane_s32(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_u8(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svo_sudot_lane_s32(il2x_sve_neon_s32 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_u8 a2, int a3) { switch (a3) { IL2X_SVO_CASES_0_3(IL2X_SVO_OF) } }
#undef IL2X_SVO_OF
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svo_mmla_s32(il2x_sve_neon_s32 a0, il2x_sve_neon_s8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s32(svmmla_s32(il2x_sve_in_s32(a0), il2x_sve_in_s8(a1), il2x_sve_in_s8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_u32 il2x_svo_mmla_u32(il2x_sve_neon_u32 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_u8 a2) { return il2x_sve_out_u32(svmmla_u32(il2x_sve_in_u32(a0), il2x_sve_in_u8(a1), il2x_sve_in_u8(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_s32 il2x_svo_usmmla_s32(il2x_sve_neon_s32 a0, il2x_sve_neon_u8 a1, il2x_sve_neon_s8 a2) { return il2x_sve_out_s32(svusmmla_s32(il2x_sve_in_s32(a0), il2x_sve_in_u8(a1), il2x_sve_in_s8(a2))); }
#endif
#if defined(__ARM_FEATURE_BF16_VECTOR_ARITHMETIC)
#define IL2X_SVO_BF(value) svreinterpret_bf16_u16(il2x_sve_in_u16(value))
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svo_bfdot_f32(il2x_sve_neon_f32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_f32(svbfdot_f32(il2x_sve_in_f32(a0), IL2X_SVO_BF(a1), IL2X_SVO_BF(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svo_bfmmla_f32(il2x_sve_neon_f32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_f32(svbfmmla_f32(il2x_sve_in_f32(a0), IL2X_SVO_BF(a1), IL2X_SVO_BF(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svo_bfmlalb_f32(il2x_sve_neon_f32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_f32(svbfmlalb_f32(il2x_sve_in_f32(a0), IL2X_SVO_BF(a1), IL2X_SVO_BF(a2))); }
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svo_bfmlalt_f32(il2x_sve_neon_f32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2) { return il2x_sve_out_f32(svbfmlalt_f32(il2x_sve_in_f32(a0), IL2X_SVO_BF(a1), IL2X_SVO_BF(a2))); }
#define IL2X_SVO_OF(n_) il2x_sve_out_f32(svbfdot_lane_f32(il2x_sve_in_f32(a0), IL2X_SVO_BF(a1), IL2X_SVO_BF(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svo_bfdot_lane_f32(il2x_sve_neon_f32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3) { switch (a3) { IL2X_SVO_CASES_0_3(IL2X_SVO_OF) } }
#undef IL2X_SVO_OF
#define IL2X_SVO_OF(n_) il2x_sve_out_f32(svbfmlalb_lane_f32(il2x_sve_in_f32(a0), IL2X_SVO_BF(a1), IL2X_SVO_BF(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svo_bfmlalb_lane_f32(il2x_sve_neon_f32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3) { switch (a3) { IL2X_SVO_CASES_0_7(IL2X_SVO_OF) } }
#undef IL2X_SVO_OF
#define IL2X_SVO_OF(n_) il2x_sve_out_f32(svbfmlalt_lane_f32(il2x_sve_in_f32(a0), IL2X_SVO_BF(a1), IL2X_SVO_BF(a2), n_))
IL2X_SIMD_INLINE il2x_sve_neon_f32 il2x_svo_bfmlalt_lane_f32(il2x_sve_neon_f32 a0, il2x_sve_neon_u16 a1, il2x_sve_neon_u16 a2, int a3) { switch (a3) { IL2X_SVO_CASES_0_7(IL2X_SVO_OF) } }
#undef IL2X_SVO_OF
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svo_cvt_bf16_f32(il2x_sve_neon_f32 a0) { return il2x_sve_out_u16(svreinterpret_u16_bf16(svcvt_bf16_f32_z(svptrue_b32(), il2x_sve_in_f32(a0)))); }
IL2X_SIMD_INLINE il2x_sve_neon_u16 il2x_svo_cvtnt_bf16_f32(il2x_sve_neon_u16 a0, il2x_sve_neon_f32 a1) { return il2x_sve_out_u16(svreinterpret_u16_bf16(svcvtnt_bf16_f32_m(IL2X_SVO_BF(a0), svptrue_b32(), il2x_sve_in_f32(a1)))); }
#endif
#endif

#elif defined(IL2X_SIMD_RISCV)

/*
 * The vector extension of RISC-V (V 1.0). .NET has no intrinsics classes for it, so these are the functions of
 * the internal class IL2X.Runtime.RiscVVector, which Vector128 runs on in a build for rv64gcv.
 *
 * A vector is a vector type of the C compiler with 16 bytes ('vector_size' of Clang and GCC), one for each
 * element type, and an operation is an operator or a builtin function on it. The compilers turn that into
 * instructions of the vector extension with a length of 16 bytes, which is right on a CPU with registers of any
 * width from 128 bits up. The intrinsics of riscv_vector.h are not used: their types have no size the compiler
 * knows, so a vector that is stored into a struct and read again would go through memory every time.
 */
typedef il2x_i8 il2x_rvv_s8 __attribute__((__vector_size__(16)));
typedef il2x_u8 il2x_rvv_u8 __attribute__((__vector_size__(16)));
typedef il2x_i16 il2x_rvv_s16 __attribute__((__vector_size__(16)));
typedef il2x_u16 il2x_rvv_u16 __attribute__((__vector_size__(16)));
typedef il2x_i32 il2x_rvv_s32 __attribute__((__vector_size__(16)));
typedef il2x_u32 il2x_rvv_u32 __attribute__((__vector_size__(16)));
typedef il2x_i64 il2x_rvv_s64 __attribute__((__vector_size__(16)));
typedef il2x_u64 il2x_rvv_u64 __attribute__((__vector_size__(16)));
typedef il2x_f32 il2x_rvv_f32 __attribute__((__vector_size__(16)));
typedef il2x_f64 il2x_rvv_f64 __attribute__((__vector_size__(16)));

#define IL2X_SIMD_VECTOR_RVV(TYPE, NATIVE) IL2X_SIMD_VECTOR(TYPE, NATIVE, \
	(__extension__ ({ NATIVE il2x_rvv_loaded; __builtin_memcpy(&il2x_rvv_loaded, at, 16); il2x_rvv_loaded; })), \
	__builtin_memcpy(at, &native, 16))
#define IL2X_SIMD_VECTOR_S8X16(TYPE) IL2X_SIMD_VECTOR_RVV(TYPE, il2x_rvv_s8)
#define IL2X_SIMD_VECTOR_U8X16(TYPE) IL2X_SIMD_VECTOR_RVV(TYPE, il2x_rvv_u8)
#define IL2X_SIMD_VECTOR_S16X8(TYPE) IL2X_SIMD_VECTOR_RVV(TYPE, il2x_rvv_s16)
#define IL2X_SIMD_VECTOR_U16X8(TYPE) IL2X_SIMD_VECTOR_RVV(TYPE, il2x_rvv_u16)
#define IL2X_SIMD_VECTOR_S32X4(TYPE) IL2X_SIMD_VECTOR_RVV(TYPE, il2x_rvv_s32)
#define IL2X_SIMD_VECTOR_U32X4(TYPE) IL2X_SIMD_VECTOR_RVV(TYPE, il2x_rvv_u32)
#define IL2X_SIMD_VECTOR_S64X2(TYPE) IL2X_SIMD_VECTOR_RVV(TYPE, il2x_rvv_s64)
#define IL2X_SIMD_VECTOR_U64X2(TYPE) IL2X_SIMD_VECTOR_RVV(TYPE, il2x_rvv_u64)
#define IL2X_SIMD_VECTOR_F32X4(TYPE) IL2X_SIMD_VECTOR_RVV(TYPE, il2x_rvv_f32)
#define IL2X_SIMD_VECTOR_F64X2(TYPE) IL2X_SIMD_VECTOR_RVV(TYPE, il2x_rvv_f64)

/*
 * 16 bytes at any address. A vector of bytes is read and written with one instruction wherever it lies; two
 * numbers of 64 bits at an address that is no multiple of 8 are read byte by byte, because not every CPU has
 * such a read and the compilers assume none has.
 */
IL2X_SIMD_INLINE il2x_rvv_u8 il2x_rvv_load_u8(const void* address) { il2x_rvv_u8 value; __builtin_memcpy(&value, address, 16); return value; }
IL2X_SIMD_INLINE void il2x_rvv_store_u8(void* address, il2x_rvv_u8 value) { __builtin_memcpy(address, &value, 16); }

/* every element the same value */
IL2X_SIMD_INLINE il2x_rvv_s8 il2x_rvv_dup_s8(il2x_i8 value) { return __extension__ (il2x_rvv_s8){ value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv_u8 il2x_rvv_dup_u8(il2x_u8 value) { return __extension__ (il2x_rvv_u8){ value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv_s16 il2x_rvv_dup_s16(il2x_i16 value) { return __extension__ (il2x_rvv_s16){ value, value, value, value, value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv_u16 il2x_rvv_dup_u16(il2x_u16 value) { return __extension__ (il2x_rvv_u16){ value, value, value, value, value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv_s32 il2x_rvv_dup_s32(il2x_i32 value) { return __extension__ (il2x_rvv_s32){ value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv_u32 il2x_rvv_dup_u32(il2x_u32 value) { return __extension__ (il2x_rvv_u32){ value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv_s64 il2x_rvv_dup_s64(il2x_i64 value) { return __extension__ (il2x_rvv_s64){ value, value }; }
IL2X_SIMD_INLINE il2x_rvv_u64 il2x_rvv_dup_u64(il2x_u64 value) { return __extension__ (il2x_rvv_u64){ value, value }; }
IL2X_SIMD_INLINE il2x_rvv_f32 il2x_rvv_dup_f32(il2x_f32 value) { return __extension__ (il2x_rvv_f32){ value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv_f64 il2x_rvv_dup_f64(il2x_f64 value) { return __extension__ (il2x_rvv_f64){ value, value }; }

/* arithmetic: integers wrap around, which only the unsigned types do in C */
#define il2x_rvv_add_u8(left, right) ((left) + (right))
#define il2x_rvv_add_u16(left, right) ((left) + (right))
#define il2x_rvv_add_u32(left, right) ((left) + (right))
#define il2x_rvv_add_u64(left, right) ((left) + (right))
#define il2x_rvv_add_f32(left, right) ((left) + (right))
#define il2x_rvv_add_f64(left, right) ((left) + (right))
#define il2x_rvv_sub_u8(left, right) ((left) - (right))
#define il2x_rvv_sub_u16(left, right) ((left) - (right))
#define il2x_rvv_sub_u32(left, right) ((left) - (right))
#define il2x_rvv_sub_u64(left, right) ((left) - (right))
#define il2x_rvv_sub_f32(left, right) ((left) - (right))
#define il2x_rvv_sub_f64(left, right) ((left) - (right))
#define il2x_rvv_mul_u8(left, right) ((left) * (right))
#define il2x_rvv_mul_u16(left, right) ((left) * (right))
#define il2x_rvv_mul_u32(left, right) ((left) * (right))
#define il2x_rvv_mul_u64(left, right) ((left) * (right))
#define il2x_rvv_mul_f32(left, right) ((left) * (right))
#define il2x_rvv_mul_f64(left, right) ((left) * (right))
#define il2x_rvv_div_f32(left, right) ((left) / (right))
#define il2x_rvv_div_f64(left, right) ((left) / (right))
#define il2x_rvv_neg_f32(value) (-(value))
#define il2x_rvv_neg_f64(value) (-(value))

/* the absolute value; the smallest value of a signed type stays what it is */
IL2X_SIMD_INLINE il2x_rvv_s8 il2x_rvv_abs_s8(il2x_rvv_s8 value) { il2x_rvv_u8 sign = (il2x_rvv_u8)(value >> 7); return (il2x_rvv_s8)((((il2x_rvv_u8)value) ^ sign) - sign); }
IL2X_SIMD_INLINE il2x_rvv_s16 il2x_rvv_abs_s16(il2x_rvv_s16 value) { il2x_rvv_u16 sign = (il2x_rvv_u16)(value >> 15); return (il2x_rvv_s16)((((il2x_rvv_u16)value) ^ sign) - sign); }
IL2X_SIMD_INLINE il2x_rvv_s32 il2x_rvv_abs_s32(il2x_rvv_s32 value) { il2x_rvv_u32 sign = (il2x_rvv_u32)(value >> 31); return (il2x_rvv_s32)((((il2x_rvv_u32)value) ^ sign) - sign); }
IL2X_SIMD_INLINE il2x_rvv_s64 il2x_rvv_abs_s64(il2x_rvv_s64 value) { il2x_rvv_u64 sign = (il2x_rvv_u64)(value >> 63); return (il2x_rvv_s64)((((il2x_rvv_u64)value) ^ sign) - sign); }
#define il2x_rvv_abs_f32(value) ((il2x_rvv_f32)((il2x_rvv_u32)(value) & 0x7fffffffu))
#define il2x_rvv_abs_f64(value) ((il2x_rvv_f64)((il2x_rvv_u64)(value) & (il2x_u64)0x7fffffffffffffff))

/* the square root: Clang has a function for a whole vector, GCC makes one instruction of the loop where it can */
#if defined(__clang__)
#define il2x_rvv_sqrt_f32(value) __builtin_elementwise_sqrt(value)
#define il2x_rvv_sqrt_f64(value) __builtin_elementwise_sqrt(value)
#else
IL2X_SIMD_INLINE il2x_rvv_f32 il2x_rvv_sqrt_f32(il2x_rvv_f32 value) { int i; for (i = 0; i < 4; i++) value[i] = __builtin_sqrtf(value[i]); return value; }
IL2X_SIMD_INLINE il2x_rvv_f64 il2x_rvv_sqrt_f64(il2x_rvv_f64 value) { int i; for (i = 0; i < 2; i++) value[i] = __builtin_sqrt(value[i]); return value; }
#endif

/*
 * The smaller and the larger elements of integers. C has no conditional operator for these vector types, so
 * the two are picked with the mask of the comparison; the compilers make the minimum and maximum instructions
 * of it.
 */
IL2X_SIMD_INLINE il2x_rvv_s8 il2x_rvv_min_s8(il2x_rvv_s8 left, il2x_rvv_s8 right) { il2x_rvv_s8 mask = (il2x_rvv_s8)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_u8 il2x_rvv_min_u8(il2x_rvv_u8 left, il2x_rvv_u8 right) { il2x_rvv_u8 mask = (il2x_rvv_u8)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_s16 il2x_rvv_min_s16(il2x_rvv_s16 left, il2x_rvv_s16 right) { il2x_rvv_s16 mask = (il2x_rvv_s16)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_u16 il2x_rvv_min_u16(il2x_rvv_u16 left, il2x_rvv_u16 right) { il2x_rvv_u16 mask = (il2x_rvv_u16)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_s32 il2x_rvv_min_s32(il2x_rvv_s32 left, il2x_rvv_s32 right) { il2x_rvv_s32 mask = (il2x_rvv_s32)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_u32 il2x_rvv_min_u32(il2x_rvv_u32 left, il2x_rvv_u32 right) { il2x_rvv_u32 mask = (il2x_rvv_u32)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_s64 il2x_rvv_min_s64(il2x_rvv_s64 left, il2x_rvv_s64 right) { il2x_rvv_s64 mask = (il2x_rvv_s64)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_u64 il2x_rvv_min_u64(il2x_rvv_u64 left, il2x_rvv_u64 right) { il2x_rvv_u64 mask = (il2x_rvv_u64)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_s8 il2x_rvv_max_s8(il2x_rvv_s8 left, il2x_rvv_s8 right) { il2x_rvv_s8 mask = (il2x_rvv_s8)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_u8 il2x_rvv_max_u8(il2x_rvv_u8 left, il2x_rvv_u8 right) { il2x_rvv_u8 mask = (il2x_rvv_u8)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_s16 il2x_rvv_max_s16(il2x_rvv_s16 left, il2x_rvv_s16 right) { il2x_rvv_s16 mask = (il2x_rvv_s16)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_u16 il2x_rvv_max_u16(il2x_rvv_u16 left, il2x_rvv_u16 right) { il2x_rvv_u16 mask = (il2x_rvv_u16)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_s32 il2x_rvv_max_s32(il2x_rvv_s32 left, il2x_rvv_s32 right) { il2x_rvv_s32 mask = (il2x_rvv_s32)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_u32 il2x_rvv_max_u32(il2x_rvv_u32 left, il2x_rvv_u32 right) { il2x_rvv_u32 mask = (il2x_rvv_u32)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_s64 il2x_rvv_max_s64(il2x_rvv_s64 left, il2x_rvv_s64 right) { il2x_rvv_s64 mask = (il2x_rvv_s64)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv_u64 il2x_rvv_max_u64(il2x_rvv_u64 left, il2x_rvv_u64 right) { il2x_rvv_u64 mask = (il2x_rvv_u64)(left > right); return (left & mask) | (right & ~mask); }

/*
 * The smaller and the larger elements of floating point numbers, as Math.Min and Math.Max of .NET have them
 * (the minimum and maximum of IEEE 754-2019): NaN wins, and -0 is smaller than +0. The instruction of RISC-V
 * gives the number where one of the two is NaN. Clang from 20 on has the right function; otherwise the element
 * of the left is picked where it is smaller, where it is NaN, and where the two are equal and it is the
 * negative one (for the maximum: the right one is).
 */
#if defined(__clang__) && defined(__has_builtin)
#if __has_builtin(__builtin_elementwise_minimum)
#define IL2X_RVV_HAS_MINIMUM 1
#endif
#endif
#if defined(IL2X_RVV_HAS_MINIMUM)
#define il2x_rvv_min_f32(left, right) __builtin_elementwise_minimum(left, right)
#define il2x_rvv_min_f64(left, right) __builtin_elementwise_minimum(left, right)
#define il2x_rvv_max_f32(left, right) __builtin_elementwise_maximum(left, right)
#define il2x_rvv_max_f64(left, right) __builtin_elementwise_maximum(left, right)
#else
IL2X_SIMD_INLINE il2x_rvv_f32 il2x_rvv_min_f32(il2x_rvv_f32 left, il2x_rvv_f32 right)
{
	il2x_rvv_s32 pick = (il2x_rvv_s32)(left < right) | (il2x_rvv_s32)(left != left) | ((il2x_rvv_s32)(left == right) & (il2x_rvv_s32)((il2x_rvv_s32)left < 0));
	return (il2x_rvv_f32)(((il2x_rvv_s32)left & pick) | ((il2x_rvv_s32)right & ~pick));
}
IL2X_SIMD_INLINE il2x_rvv_f64 il2x_rvv_min_f64(il2x_rvv_f64 left, il2x_rvv_f64 right)
{
	il2x_rvv_s64 pick = (il2x_rvv_s64)(left < right) | (il2x_rvv_s64)(left != left) | ((il2x_rvv_s64)(left == right) & (il2x_rvv_s64)((il2x_rvv_s64)left < 0));
	return (il2x_rvv_f64)(((il2x_rvv_s64)left & pick) | ((il2x_rvv_s64)right & ~pick));
}
IL2X_SIMD_INLINE il2x_rvv_f32 il2x_rvv_max_f32(il2x_rvv_f32 left, il2x_rvv_f32 right)
{
	il2x_rvv_s32 pick = (il2x_rvv_s32)(right < left) | (il2x_rvv_s32)(left != left) | ((il2x_rvv_s32)(left == right) & (il2x_rvv_s32)((il2x_rvv_s32)right < 0));
	return (il2x_rvv_f32)(((il2x_rvv_s32)left & pick) | ((il2x_rvv_s32)right & ~pick));
}
IL2X_SIMD_INLINE il2x_rvv_f64 il2x_rvv_max_f64(il2x_rvv_f64 left, il2x_rvv_f64 right)
{
	il2x_rvv_s64 pick = (il2x_rvv_s64)(right < left) | (il2x_rvv_s64)(left != left) | ((il2x_rvv_s64)(left == right) & (il2x_rvv_s64)((il2x_rvv_s64)right < 0));
	return (il2x_rvv_f64)(((il2x_rvv_s64)left & pick) | ((il2x_rvv_s64)right & ~pick));
}
#endif

/* bits */
#define il2x_rvv_and_u64(left, right) ((left) & (right))
#define il2x_rvv_or_u64(left, right) ((left) | (right))
#define il2x_rvv_xor_u64(left, right) ((left) ^ (right))
#define il2x_rvv_andnot_u64(left, right) ((left) & ~(right))
#define il2x_rvv_not_u64(value) (~(value))
IL2X_SIMD_INLINE il2x_rvv_u64 il2x_rvv_select_u64(il2x_rvv_u64 mask, il2x_rvv_u64 left, il2x_rvv_u64 right) { return (left & mask) | (right & ~mask); }

/* shifts of every element by the same count, which is below the width of an element */
#define il2x_rvv_shl_u8(value, count) ((value) << (count))
#define il2x_rvv_shl_u16(value, count) ((value) << (count))
#define il2x_rvv_shl_u32(value, count) ((value) << (count))
#define il2x_rvv_shl_u64(value, count) ((value) << (count))
#define il2x_rvv_shr_u8(value, count) ((value) >> (count))
#define il2x_rvv_shr_u16(value, count) ((value) >> (count))
#define il2x_rvv_shr_u32(value, count) ((value) >> (count))
#define il2x_rvv_shr_u64(value, count) ((value) >> (count))
#define il2x_rvv_shr_s8(value, count) ((value) >> (count))
#define il2x_rvv_shr_s16(value, count) ((value) >> (count))
#define il2x_rvv_shr_s32(value, count) ((value) >> (count))
#define il2x_rvv_shr_s64(value, count) ((value) >> (count))

/* comparisons: all bits of an element are set where the comparison holds */
#define il2x_rvv_eq_u8(left, right) ((il2x_rvv_u8)((left) == (right)))
#define il2x_rvv_eq_u16(left, right) ((il2x_rvv_u16)((left) == (right)))
#define il2x_rvv_eq_u32(left, right) ((il2x_rvv_u32)((left) == (right)))
#define il2x_rvv_eq_u64(left, right) ((il2x_rvv_u64)((left) == (right)))
#define il2x_rvv_eq_f32(left, right) ((il2x_rvv_f32)((left) == (right)))
#define il2x_rvv_eq_f64(left, right) ((il2x_rvv_f64)((left) == (right)))
#define il2x_rvv_gt_s8(left, right) ((il2x_rvv_s8)((left) > (right)))
#define il2x_rvv_gt_u8(left, right) ((il2x_rvv_u8)((left) > (right)))
#define il2x_rvv_gt_s16(left, right) ((il2x_rvv_s16)((left) > (right)))
#define il2x_rvv_gt_u16(left, right) ((il2x_rvv_u16)((left) > (right)))
#define il2x_rvv_gt_s32(left, right) ((il2x_rvv_s32)((left) > (right)))
#define il2x_rvv_gt_u32(left, right) ((il2x_rvv_u32)((left) > (right)))
#define il2x_rvv_gt_s64(left, right) ((il2x_rvv_s64)((left) > (right)))
#define il2x_rvv_gt_u64(left, right) ((il2x_rvv_u64)((left) > (right)))
#define il2x_rvv_gt_f32(left, right) ((il2x_rvv_f32)((left) > (right)))
#define il2x_rvv_gt_f64(left, right) ((il2x_rvv_f64)((left) > (right)))
#define il2x_rvv_ge_s8(left, right) ((il2x_rvv_s8)((left) >= (right)))
#define il2x_rvv_ge_u8(left, right) ((il2x_rvv_u8)((left) >= (right)))
#define il2x_rvv_ge_s16(left, right) ((il2x_rvv_s16)((left) >= (right)))
#define il2x_rvv_ge_u16(left, right) ((il2x_rvv_u16)((left) >= (right)))
#define il2x_rvv_ge_s32(left, right) ((il2x_rvv_s32)((left) >= (right)))
#define il2x_rvv_ge_u32(left, right) ((il2x_rvv_u32)((left) >= (right)))
#define il2x_rvv_ge_s64(left, right) ((il2x_rvv_s64)((left) >= (right)))
#define il2x_rvv_ge_u64(left, right) ((il2x_rvv_u64)((left) >= (right)))
#define il2x_rvv_ge_f32(left, right) ((il2x_rvv_f32)((left) >= (right)))
#define il2x_rvv_ge_f64(left, right) ((il2x_rvv_f64)((left) >= (right)))

/*
 * Conversions of floating point numbers to integers, like a cast in .NET: a value out of range becomes the
 * closest value of the type and NaN becomes 0. The conversion of C has no result for either, so only values
 * in range are converted (0 stands in for the others) and the ends of the range are put in afterwards.
 */
IL2X_SIMD_INLINE il2x_rvv_s32 il2x_rvv_f32_to_s32(il2x_rvv_f32 value)
{
	il2x_rvv_s32 high = (il2x_rvv_s32)(value >= 2147483648.0f), low = (il2x_rvv_s32)(value < -2147483648.0f);
	il2x_rvv_s32 inRange = (il2x_rvv_s32)(value >= -2147483648.0f) & ~high;
	il2x_rvv_s32 result = __builtin_convertvector((il2x_rvv_f32)((il2x_rvv_s32)value & inRange), il2x_rvv_s32);
	return result | (high & 0x7fffffff) | (low & (-0x7fffffff - 1));
}
IL2X_SIMD_INLINE il2x_rvv_u32 il2x_rvv_f32_to_u32(il2x_rvv_f32 value)
{
	il2x_rvv_s32 high = (il2x_rvv_s32)(value >= 4294967296.0f);
	il2x_rvv_s32 inRange = (il2x_rvv_s32)(value >= 0.0f) & ~high;
	il2x_rvv_u32 result = __builtin_convertvector((il2x_rvv_f32)((il2x_rvv_s32)value & inRange), il2x_rvv_u32);
	return result | (il2x_rvv_u32)high;
}
IL2X_SIMD_INLINE il2x_rvv_s64 il2x_rvv_f64_to_s64(il2x_rvv_f64 value)
{
	il2x_rvv_s64 high = (il2x_rvv_s64)(value >= 9223372036854775808.0), low = (il2x_rvv_s64)(value < -9223372036854775808.0);
	il2x_rvv_s64 inRange = (il2x_rvv_s64)(value >= -9223372036854775808.0) & ~high;
	il2x_rvv_s64 result = __builtin_convertvector((il2x_rvv_f64)((il2x_rvv_s64)value & inRange), il2x_rvv_s64);
	return result | (high & (il2x_i64)0x7fffffffffffffff) | (low & (-(il2x_i64)0x7fffffffffffffff - 1));
}
IL2X_SIMD_INLINE il2x_rvv_u64 il2x_rvv_f64_to_u64(il2x_rvv_f64 value)
{
	il2x_rvv_s64 high = (il2x_rvv_s64)(value >= 18446744073709551616.0);
	il2x_rvv_s64 inRange = (il2x_rvv_s64)(value >= 0.0) & ~high;
	il2x_rvv_u64 result = __builtin_convertvector((il2x_rvv_f64)((il2x_rvv_s64)value & inRange), il2x_rvv_u64);
	return result | (il2x_rvv_u64)high;
}
#define il2x_rvv_s32_to_f32(value) __builtin_convertvector(value, il2x_rvv_f32)
#define il2x_rvv_u32_to_f32(value) __builtin_convertvector(value, il2x_rvv_f32)
#define il2x_rvv_s64_to_f64(value) __builtin_convertvector(value, il2x_rvv_f64)
#define il2x_rvv_u64_to_f64(value) __builtin_convertvector(value, il2x_rvv_f64)

/*
 * The same on vectors of 32 bytes, in a build for a CPU whose registers have at least 256 bits
 * (--simd-extension zvl256b): the functions of the internal class IL2X.Runtime.RiscVVector256, which Vector256
 * and Vector<T> run on there. The compilers make instructions on one register of them, with a length of 32
 * bytes. On a CPU with narrower registers that length is cut to what a register holds without a word, so the
 * program asks the CPU at its start (il2x_require_rvv_width in il2x_runtime.c). Everything else is as above.
 */
#if defined(__riscv_zvl256b)
typedef il2x_i8 il2x_rvv256_s8 __attribute__((__vector_size__(32)));
typedef il2x_u8 il2x_rvv256_u8 __attribute__((__vector_size__(32)));
typedef il2x_i16 il2x_rvv256_s16 __attribute__((__vector_size__(32)));
typedef il2x_u16 il2x_rvv256_u16 __attribute__((__vector_size__(32)));
typedef il2x_i32 il2x_rvv256_s32 __attribute__((__vector_size__(32)));
typedef il2x_u32 il2x_rvv256_u32 __attribute__((__vector_size__(32)));
typedef il2x_i64 il2x_rvv256_s64 __attribute__((__vector_size__(32)));
typedef il2x_u64 il2x_rvv256_u64 __attribute__((__vector_size__(32)));
typedef il2x_f32 il2x_rvv256_f32 __attribute__((__vector_size__(32)));
typedef il2x_f64 il2x_rvv256_f64 __attribute__((__vector_size__(32)));
#define IL2X_SIMD_VECTOR_RVV256(TYPE, NATIVE) IL2X_SIMD_VECTOR(TYPE, NATIVE, \
	(__extension__ ({ NATIVE il2x_rvv256_loaded; __builtin_memcpy(&il2x_rvv256_loaded, at, 32); il2x_rvv256_loaded; })), \
	__builtin_memcpy(at, &native, 32))
#define IL2X_SIMD_VECTOR_S8X32(TYPE) IL2X_SIMD_VECTOR_RVV256(TYPE, il2x_rvv256_s8)
#define IL2X_SIMD_VECTOR_U8X32(TYPE) IL2X_SIMD_VECTOR_RVV256(TYPE, il2x_rvv256_u8)
#define IL2X_SIMD_VECTOR_S16X16(TYPE) IL2X_SIMD_VECTOR_RVV256(TYPE, il2x_rvv256_s16)
#define IL2X_SIMD_VECTOR_U16X16(TYPE) IL2X_SIMD_VECTOR_RVV256(TYPE, il2x_rvv256_u16)
#define IL2X_SIMD_VECTOR_S32X8(TYPE) IL2X_SIMD_VECTOR_RVV256(TYPE, il2x_rvv256_s32)
#define IL2X_SIMD_VECTOR_U32X8(TYPE) IL2X_SIMD_VECTOR_RVV256(TYPE, il2x_rvv256_u32)
#define IL2X_SIMD_VECTOR_S64X4(TYPE) IL2X_SIMD_VECTOR_RVV256(TYPE, il2x_rvv256_s64)
#define IL2X_SIMD_VECTOR_U64X4(TYPE) IL2X_SIMD_VECTOR_RVV256(TYPE, il2x_rvv256_u64)
#define IL2X_SIMD_VECTOR_F32X8(TYPE) IL2X_SIMD_VECTOR_RVV256(TYPE, il2x_rvv256_f32)
#define IL2X_SIMD_VECTOR_F64X4(TYPE) IL2X_SIMD_VECTOR_RVV256(TYPE, il2x_rvv256_f64)
IL2X_SIMD_INLINE il2x_rvv256_u8 il2x_rvv256_load_u8(const void* address) { il2x_rvv256_u8 value; __builtin_memcpy(&value, address, 32); return value; }
IL2X_SIMD_INLINE void il2x_rvv256_store_u8(void* address, il2x_rvv256_u8 value) { __builtin_memcpy(address, &value, 32); }
IL2X_SIMD_INLINE il2x_rvv256_s8 il2x_rvv256_dup_s8(il2x_i8 value) { return __extension__ (il2x_rvv256_s8){ value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv256_u8 il2x_rvv256_dup_u8(il2x_u8 value) { return __extension__ (il2x_rvv256_u8){ value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv256_s16 il2x_rvv256_dup_s16(il2x_i16 value) { return __extension__ (il2x_rvv256_s16){ value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv256_u16 il2x_rvv256_dup_u16(il2x_u16 value) { return __extension__ (il2x_rvv256_u16){ value, value, value, value, value, value, value, value, value, value, value, value, value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv256_s32 il2x_rvv256_dup_s32(il2x_i32 value) { return __extension__ (il2x_rvv256_s32){ value, value, value, value, value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv256_u32 il2x_rvv256_dup_u32(il2x_u32 value) { return __extension__ (il2x_rvv256_u32){ value, value, value, value, value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv256_s64 il2x_rvv256_dup_s64(il2x_i64 value) { return __extension__ (il2x_rvv256_s64){ value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv256_u64 il2x_rvv256_dup_u64(il2x_u64 value) { return __extension__ (il2x_rvv256_u64){ value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv256_f32 il2x_rvv256_dup_f32(il2x_f32 value) { return __extension__ (il2x_rvv256_f32){ value, value, value, value, value, value, value, value }; }
IL2X_SIMD_INLINE il2x_rvv256_f64 il2x_rvv256_dup_f64(il2x_f64 value) { return __extension__ (il2x_rvv256_f64){ value, value, value, value }; }
#define il2x_rvv256_add_u8(left, right) ((left) + (right))
#define il2x_rvv256_add_u16(left, right) ((left) + (right))
#define il2x_rvv256_add_u32(left, right) ((left) + (right))
#define il2x_rvv256_add_u64(left, right) ((left) + (right))
#define il2x_rvv256_add_f32(left, right) ((left) + (right))
#define il2x_rvv256_add_f64(left, right) ((left) + (right))
#define il2x_rvv256_sub_u8(left, right) ((left) - (right))
#define il2x_rvv256_sub_u16(left, right) ((left) - (right))
#define il2x_rvv256_sub_u32(left, right) ((left) - (right))
#define il2x_rvv256_sub_u64(left, right) ((left) - (right))
#define il2x_rvv256_sub_f32(left, right) ((left) - (right))
#define il2x_rvv256_sub_f64(left, right) ((left) - (right))
#define il2x_rvv256_mul_u8(left, right) ((left) * (right))
#define il2x_rvv256_mul_u16(left, right) ((left) * (right))
#define il2x_rvv256_mul_u32(left, right) ((left) * (right))
#define il2x_rvv256_mul_u64(left, right) ((left) * (right))
#define il2x_rvv256_mul_f32(left, right) ((left) * (right))
#define il2x_rvv256_mul_f64(left, right) ((left) * (right))
#define il2x_rvv256_div_f32(left, right) ((left) / (right))
#define il2x_rvv256_div_f64(left, right) ((left) / (right))
#define il2x_rvv256_neg_f32(value) (-(value))
#define il2x_rvv256_neg_f64(value) (-(value))
IL2X_SIMD_INLINE il2x_rvv256_s8 il2x_rvv256_abs_s8(il2x_rvv256_s8 value) { il2x_rvv256_u8 sign = (il2x_rvv256_u8)(value >> 7); return (il2x_rvv256_s8)((((il2x_rvv256_u8)value) ^ sign) - sign); }
IL2X_SIMD_INLINE il2x_rvv256_s16 il2x_rvv256_abs_s16(il2x_rvv256_s16 value) { il2x_rvv256_u16 sign = (il2x_rvv256_u16)(value >> 15); return (il2x_rvv256_s16)((((il2x_rvv256_u16)value) ^ sign) - sign); }
IL2X_SIMD_INLINE il2x_rvv256_s32 il2x_rvv256_abs_s32(il2x_rvv256_s32 value) { il2x_rvv256_u32 sign = (il2x_rvv256_u32)(value >> 31); return (il2x_rvv256_s32)((((il2x_rvv256_u32)value) ^ sign) - sign); }
IL2X_SIMD_INLINE il2x_rvv256_s64 il2x_rvv256_abs_s64(il2x_rvv256_s64 value) { il2x_rvv256_u64 sign = (il2x_rvv256_u64)(value >> 63); return (il2x_rvv256_s64)((((il2x_rvv256_u64)value) ^ sign) - sign); }
#define il2x_rvv256_abs_f32(value) ((il2x_rvv256_f32)((il2x_rvv256_u32)(value) & 0x7fffffffu))
#define il2x_rvv256_abs_f64(value) ((il2x_rvv256_f64)((il2x_rvv256_u64)(value) & (il2x_u64)0x7fffffffffffffff))
#if defined(__clang__)
#define il2x_rvv256_sqrt_f32(value) __builtin_elementwise_sqrt(value)
#define il2x_rvv256_sqrt_f64(value) __builtin_elementwise_sqrt(value)
#else
IL2X_SIMD_INLINE il2x_rvv256_f32 il2x_rvv256_sqrt_f32(il2x_rvv256_f32 value) { int i; for (i = 0; i < 8; i++) value[i] = __builtin_sqrtf(value[i]); return value; }
IL2X_SIMD_INLINE il2x_rvv256_f64 il2x_rvv256_sqrt_f64(il2x_rvv256_f64 value) { int i; for (i = 0; i < 4; i++) value[i] = __builtin_sqrt(value[i]); return value; }
#endif
IL2X_SIMD_INLINE il2x_rvv256_s8 il2x_rvv256_min_s8(il2x_rvv256_s8 left, il2x_rvv256_s8 right) { il2x_rvv256_s8 mask = (il2x_rvv256_s8)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_u8 il2x_rvv256_min_u8(il2x_rvv256_u8 left, il2x_rvv256_u8 right) { il2x_rvv256_u8 mask = (il2x_rvv256_u8)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_s16 il2x_rvv256_min_s16(il2x_rvv256_s16 left, il2x_rvv256_s16 right) { il2x_rvv256_s16 mask = (il2x_rvv256_s16)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_u16 il2x_rvv256_min_u16(il2x_rvv256_u16 left, il2x_rvv256_u16 right) { il2x_rvv256_u16 mask = (il2x_rvv256_u16)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_s32 il2x_rvv256_min_s32(il2x_rvv256_s32 left, il2x_rvv256_s32 right) { il2x_rvv256_s32 mask = (il2x_rvv256_s32)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_u32 il2x_rvv256_min_u32(il2x_rvv256_u32 left, il2x_rvv256_u32 right) { il2x_rvv256_u32 mask = (il2x_rvv256_u32)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_s64 il2x_rvv256_min_s64(il2x_rvv256_s64 left, il2x_rvv256_s64 right) { il2x_rvv256_s64 mask = (il2x_rvv256_s64)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_u64 il2x_rvv256_min_u64(il2x_rvv256_u64 left, il2x_rvv256_u64 right) { il2x_rvv256_u64 mask = (il2x_rvv256_u64)(left < right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_s8 il2x_rvv256_max_s8(il2x_rvv256_s8 left, il2x_rvv256_s8 right) { il2x_rvv256_s8 mask = (il2x_rvv256_s8)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_u8 il2x_rvv256_max_u8(il2x_rvv256_u8 left, il2x_rvv256_u8 right) { il2x_rvv256_u8 mask = (il2x_rvv256_u8)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_s16 il2x_rvv256_max_s16(il2x_rvv256_s16 left, il2x_rvv256_s16 right) { il2x_rvv256_s16 mask = (il2x_rvv256_s16)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_u16 il2x_rvv256_max_u16(il2x_rvv256_u16 left, il2x_rvv256_u16 right) { il2x_rvv256_u16 mask = (il2x_rvv256_u16)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_s32 il2x_rvv256_max_s32(il2x_rvv256_s32 left, il2x_rvv256_s32 right) { il2x_rvv256_s32 mask = (il2x_rvv256_s32)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_u32 il2x_rvv256_max_u32(il2x_rvv256_u32 left, il2x_rvv256_u32 right) { il2x_rvv256_u32 mask = (il2x_rvv256_u32)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_s64 il2x_rvv256_max_s64(il2x_rvv256_s64 left, il2x_rvv256_s64 right) { il2x_rvv256_s64 mask = (il2x_rvv256_s64)(left > right); return (left & mask) | (right & ~mask); }
IL2X_SIMD_INLINE il2x_rvv256_u64 il2x_rvv256_max_u64(il2x_rvv256_u64 left, il2x_rvv256_u64 right) { il2x_rvv256_u64 mask = (il2x_rvv256_u64)(left > right); return (left & mask) | (right & ~mask); }
#if defined(IL2X_RVV_HAS_MINIMUM)
#define il2x_rvv256_min_f32(left, right) __builtin_elementwise_minimum(left, right)
#define il2x_rvv256_min_f64(left, right) __builtin_elementwise_minimum(left, right)
#define il2x_rvv256_max_f32(left, right) __builtin_elementwise_maximum(left, right)
#define il2x_rvv256_max_f64(left, right) __builtin_elementwise_maximum(left, right)
#else
IL2X_SIMD_INLINE il2x_rvv256_f32 il2x_rvv256_min_f32(il2x_rvv256_f32 left, il2x_rvv256_f32 right)
{
	il2x_rvv256_s32 pick = (il2x_rvv256_s32)(left < right) | (il2x_rvv256_s32)(left != left) | ((il2x_rvv256_s32)(left == right) & (il2x_rvv256_s32)((il2x_rvv256_s32)left < 0));
	return (il2x_rvv256_f32)(((il2x_rvv256_s32)left & pick) | ((il2x_rvv256_s32)right & ~pick));
}
IL2X_SIMD_INLINE il2x_rvv256_f64 il2x_rvv256_min_f64(il2x_rvv256_f64 left, il2x_rvv256_f64 right)
{
	il2x_rvv256_s64 pick = (il2x_rvv256_s64)(left < right) | (il2x_rvv256_s64)(left != left) | ((il2x_rvv256_s64)(left == right) & (il2x_rvv256_s64)((il2x_rvv256_s64)left < 0));
	return (il2x_rvv256_f64)(((il2x_rvv256_s64)left & pick) | ((il2x_rvv256_s64)right & ~pick));
}
IL2X_SIMD_INLINE il2x_rvv256_f32 il2x_rvv256_max_f32(il2x_rvv256_f32 left, il2x_rvv256_f32 right)
{
	il2x_rvv256_s32 pick = (il2x_rvv256_s32)(right < left) | (il2x_rvv256_s32)(left != left) | ((il2x_rvv256_s32)(left == right) & (il2x_rvv256_s32)((il2x_rvv256_s32)right < 0));
	return (il2x_rvv256_f32)(((il2x_rvv256_s32)left & pick) | ((il2x_rvv256_s32)right & ~pick));
}
IL2X_SIMD_INLINE il2x_rvv256_f64 il2x_rvv256_max_f64(il2x_rvv256_f64 left, il2x_rvv256_f64 right)
{
	il2x_rvv256_s64 pick = (il2x_rvv256_s64)(right < left) | (il2x_rvv256_s64)(left != left) | ((il2x_rvv256_s64)(left == right) & (il2x_rvv256_s64)((il2x_rvv256_s64)right < 0));
	return (il2x_rvv256_f64)(((il2x_rvv256_s64)left & pick) | ((il2x_rvv256_s64)right & ~pick));
}
#endif
#define il2x_rvv256_and_u64(left, right) ((left) & (right))
#define il2x_rvv256_or_u64(left, right) ((left) | (right))
#define il2x_rvv256_xor_u64(left, right) ((left) ^ (right))
#define il2x_rvv256_andnot_u64(left, right) ((left) & ~(right))
#define il2x_rvv256_not_u64(value) (~(value))
IL2X_SIMD_INLINE il2x_rvv256_u64 il2x_rvv256_select_u64(il2x_rvv256_u64 mask, il2x_rvv256_u64 left, il2x_rvv256_u64 right) { return (left & mask) | (right & ~mask); }
#define il2x_rvv256_shl_u8(value, count) ((value) << (count))
#define il2x_rvv256_shl_u16(value, count) ((value) << (count))
#define il2x_rvv256_shl_u32(value, count) ((value) << (count))
#define il2x_rvv256_shl_u64(value, count) ((value) << (count))
#define il2x_rvv256_shr_u8(value, count) ((value) >> (count))
#define il2x_rvv256_shr_u16(value, count) ((value) >> (count))
#define il2x_rvv256_shr_u32(value, count) ((value) >> (count))
#define il2x_rvv256_shr_u64(value, count) ((value) >> (count))
#define il2x_rvv256_shr_s8(value, count) ((value) >> (count))
#define il2x_rvv256_shr_s16(value, count) ((value) >> (count))
#define il2x_rvv256_shr_s32(value, count) ((value) >> (count))
#define il2x_rvv256_shr_s64(value, count) ((value) >> (count))
#define il2x_rvv256_eq_u8(left, right) ((il2x_rvv256_u8)((left) == (right)))
#define il2x_rvv256_eq_u16(left, right) ((il2x_rvv256_u16)((left) == (right)))
#define il2x_rvv256_eq_u32(left, right) ((il2x_rvv256_u32)((left) == (right)))
#define il2x_rvv256_eq_u64(left, right) ((il2x_rvv256_u64)((left) == (right)))
#define il2x_rvv256_eq_f32(left, right) ((il2x_rvv256_f32)((left) == (right)))
#define il2x_rvv256_eq_f64(left, right) ((il2x_rvv256_f64)((left) == (right)))
#define il2x_rvv256_gt_s8(left, right) ((il2x_rvv256_s8)((left) > (right)))
#define il2x_rvv256_gt_u8(left, right) ((il2x_rvv256_u8)((left) > (right)))
#define il2x_rvv256_gt_s16(left, right) ((il2x_rvv256_s16)((left) > (right)))
#define il2x_rvv256_gt_u16(left, right) ((il2x_rvv256_u16)((left) > (right)))
#define il2x_rvv256_gt_s32(left, right) ((il2x_rvv256_s32)((left) > (right)))
#define il2x_rvv256_gt_u32(left, right) ((il2x_rvv256_u32)((left) > (right)))
#define il2x_rvv256_gt_s64(left, right) ((il2x_rvv256_s64)((left) > (right)))
#define il2x_rvv256_gt_u64(left, right) ((il2x_rvv256_u64)((left) > (right)))
#define il2x_rvv256_gt_f32(left, right) ((il2x_rvv256_f32)((left) > (right)))
#define il2x_rvv256_gt_f64(left, right) ((il2x_rvv256_f64)((left) > (right)))
#define il2x_rvv256_ge_s8(left, right) ((il2x_rvv256_s8)((left) >= (right)))
#define il2x_rvv256_ge_u8(left, right) ((il2x_rvv256_u8)((left) >= (right)))
#define il2x_rvv256_ge_s16(left, right) ((il2x_rvv256_s16)((left) >= (right)))
#define il2x_rvv256_ge_u16(left, right) ((il2x_rvv256_u16)((left) >= (right)))
#define il2x_rvv256_ge_s32(left, right) ((il2x_rvv256_s32)((left) >= (right)))
#define il2x_rvv256_ge_u32(left, right) ((il2x_rvv256_u32)((left) >= (right)))
#define il2x_rvv256_ge_s64(left, right) ((il2x_rvv256_s64)((left) >= (right)))
#define il2x_rvv256_ge_u64(left, right) ((il2x_rvv256_u64)((left) >= (right)))
#define il2x_rvv256_ge_f32(left, right) ((il2x_rvv256_f32)((left) >= (right)))
#define il2x_rvv256_ge_f64(left, right) ((il2x_rvv256_f64)((left) >= (right)))
IL2X_SIMD_INLINE il2x_rvv256_s32 il2x_rvv256_f32_to_s32(il2x_rvv256_f32 value)
{
	il2x_rvv256_s32 high = (il2x_rvv256_s32)(value >= 2147483648.0f), low = (il2x_rvv256_s32)(value < -2147483648.0f);
	il2x_rvv256_s32 inRange = (il2x_rvv256_s32)(value >= -2147483648.0f) & ~high;
	il2x_rvv256_s32 result = __builtin_convertvector((il2x_rvv256_f32)((il2x_rvv256_s32)value & inRange), il2x_rvv256_s32);
	return result | (high & 0x7fffffff) | (low & (-0x7fffffff - 1));
}
IL2X_SIMD_INLINE il2x_rvv256_u32 il2x_rvv256_f32_to_u32(il2x_rvv256_f32 value)
{
	il2x_rvv256_s32 high = (il2x_rvv256_s32)(value >= 4294967296.0f);
	il2x_rvv256_s32 inRange = (il2x_rvv256_s32)(value >= 0.0f) & ~high;
	il2x_rvv256_u32 result = __builtin_convertvector((il2x_rvv256_f32)((il2x_rvv256_s32)value & inRange), il2x_rvv256_u32);
	return result | (il2x_rvv256_u32)high;
}
IL2X_SIMD_INLINE il2x_rvv256_s64 il2x_rvv256_f64_to_s64(il2x_rvv256_f64 value)
{
	il2x_rvv256_s64 high = (il2x_rvv256_s64)(value >= 9223372036854775808.0), low = (il2x_rvv256_s64)(value < -9223372036854775808.0);
	il2x_rvv256_s64 inRange = (il2x_rvv256_s64)(value >= -9223372036854775808.0) & ~high;
	il2x_rvv256_s64 result = __builtin_convertvector((il2x_rvv256_f64)((il2x_rvv256_s64)value & inRange), il2x_rvv256_s64);
	return result | (high & (il2x_i64)0x7fffffffffffffff) | (low & (-(il2x_i64)0x7fffffffffffffff - 1));
}
IL2X_SIMD_INLINE il2x_rvv256_u64 il2x_rvv256_f64_to_u64(il2x_rvv256_f64 value)
{
	il2x_rvv256_s64 high = (il2x_rvv256_s64)(value >= 18446744073709551616.0);
	il2x_rvv256_s64 inRange = (il2x_rvv256_s64)(value >= 0.0) & ~high;
	il2x_rvv256_u64 result = __builtin_convertvector((il2x_rvv256_f64)((il2x_rvv256_s64)value & inRange), il2x_rvv256_u64);
	return result | (il2x_rvv256_u64)high;
}
#define il2x_rvv256_s32_to_f32(value) __builtin_convertvector(value, il2x_rvv256_f32)
#define il2x_rvv256_u32_to_f32(value) __builtin_convertvector(value, il2x_rvv256_f32)
#define il2x_rvv256_s64_to_f64(value) __builtin_convertvector(value, il2x_rvv256_f64)
#define il2x_rvv256_u64_to_f64(value) __builtin_convertvector(value, il2x_rvv256_f64)
#endif

#endif

/*
 * The bit manipulation extensions of RISC-V: Zba, Zbb, Zbc and Zbs (--simd-extension; the classes of
 * System.Runtime.Intrinsics.Extensions.RiscV). They work on the integer registers, and a method there is
 * one instruction. Most have no function in a header: each is the expression of C that Clang and GCC make
 * the instruction of in a build that has the extension (tried with GCC 16 and Clang 23: every function here
 * is its one instruction, but for 'bclr', which GCC writes as 'bset' and 'andn'). The three products of Zbc
 * and 'orc.b' are the functions of riscv_bitmanip.h (GCC 14, Clang 18). A count is taken modulo the width
 * of the register, as the instructions take it.
 */
#if defined(__riscv) && defined(IL2X_GNU_EXTENSIONS) && (defined(__riscv_zba) || defined(__riscv_zbb) || defined(__riscv_zbc) || defined(__riscv_zbs))
#include <riscv_bitmanip.h>

/* Zba */
IL2X_SIMD_INLINE il2x_u64 il2x_rv_sh1add(il2x_u64 value, il2x_u64 addend) { return addend + (value << 1); }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_sh2add(il2x_u64 value, il2x_u64 addend) { return addend + (value << 2); }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_sh3add(il2x_u64 value, il2x_u64 addend) { return addend + (value << 3); }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_add_uw(il2x_u32 value, il2x_u64 addend) { return addend + (il2x_u64)value; }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_sh1add_uw(il2x_u32 value, il2x_u64 addend) { return addend + ((il2x_u64)value << 1); }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_sh2add_uw(il2x_u32 value, il2x_u64 addend) { return addend + ((il2x_u64)value << 2); }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_sh3add_uw(il2x_u32 value, il2x_u64 addend) { return addend + ((il2x_u64)value << 3); }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_slli_uw(il2x_u32 value, il2x_i32 count) { return (il2x_u64)value << (count & 63); }

/* Zbb */
IL2X_SIMD_INLINE il2x_u64 il2x_rv_andn(il2x_u64 value, il2x_u64 mask) { return value & ~mask; }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_orn(il2x_u64 value, il2x_u64 mask) { return value | ~mask; }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_xnor(il2x_u64 left, il2x_u64 right) { return ~(left ^ right); }
IL2X_SIMD_INLINE il2x_i32 il2x_rv_clz(il2x_u64 value) { return value ? __builtin_clzll(value) : 64; }
IL2X_SIMD_INLINE il2x_i32 il2x_rv_clzw(il2x_u32 value) { return value ? __builtin_clz(value) : 32; }
IL2X_SIMD_INLINE il2x_i32 il2x_rv_ctz(il2x_u64 value) { return value ? __builtin_ctzll(value) : 64; }
IL2X_SIMD_INLINE il2x_i32 il2x_rv_ctzw(il2x_u32 value) { return value ? __builtin_ctz(value) : 32; }
IL2X_SIMD_INLINE il2x_i32 il2x_rv_cpop(il2x_u64 value) { return __builtin_popcountll(value); }
IL2X_SIMD_INLINE il2x_i32 il2x_rv_cpopw(il2x_u32 value) { return __builtin_popcount(value); }
IL2X_SIMD_INLINE il2x_i64 il2x_rv_max(il2x_i64 left, il2x_i64 right) { return left > right ? left : right; }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_maxu(il2x_u64 left, il2x_u64 right) { return left > right ? left : right; }
IL2X_SIMD_INLINE il2x_i64 il2x_rv_min(il2x_i64 left, il2x_i64 right) { return left < right ? left : right; }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_minu(il2x_u64 left, il2x_u64 right) { return left < right ? left : right; }
IL2X_SIMD_INLINE il2x_i64 il2x_rv_sext_b(il2x_u64 value) { return (signed char)value; }
IL2X_SIMD_INLINE il2x_i64 il2x_rv_sext_h(il2x_u64 value) { return (short)value; }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_zext_h(il2x_u64 value) { return (unsigned short)value; }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_rol(il2x_u64 value, il2x_i32 count) { return (value << (count & 63)) | (value >> (-count & 63)); }
IL2X_SIMD_INLINE il2x_u32 il2x_rv_rolw(il2x_u32 value, il2x_i32 count) { return (value << (count & 31)) | (value >> (-count & 31)); }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_ror(il2x_u64 value, il2x_i32 count) { return (value >> (count & 63)) | (value << (-count & 63)); }
IL2X_SIMD_INLINE il2x_u32 il2x_rv_rorw(il2x_u32 value, il2x_i32 count) { return (value >> (count & 31)) | (value << (-count & 31)); }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_rev8(il2x_u64 value) { return __builtin_bswap64(value); }
#if defined(__riscv_zbb)
#define il2x_rv_orc_b(value) ((il2x_u64)__riscv_orc_b_64(value))
#endif

/* Zbc */
#if defined(__riscv_zbc)
#define il2x_rv_clmul(left, right) ((il2x_u64)__riscv_clmul_64(left, right))
#define il2x_rv_clmulh(left, right) ((il2x_u64)__riscv_clmulh_64(left, right))
#define il2x_rv_clmulr(left, right) ((il2x_u64)__riscv_clmulr_64(left, right))
#endif

/* Zbs */
IL2X_SIMD_INLINE il2x_u64 il2x_rv_bclr(il2x_u64 value, il2x_i32 index) { return value & ~((il2x_u64)1 << (index & 63)); }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_bext(il2x_u64 value, il2x_i32 index) { return (value >> (index & 63)) & 1; }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_binv(il2x_u64 value, il2x_i32 index) { return value ^ ((il2x_u64)1 << (index & 63)); }
IL2X_SIMD_INLINE il2x_u64 il2x_rv_bset(il2x_u64 value, il2x_i32 index) { return value | ((il2x_u64)1 << (index & 63)); }
#endif

#endif
