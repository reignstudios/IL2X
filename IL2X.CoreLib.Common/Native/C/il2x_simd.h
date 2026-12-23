/*
 * IL2X SIMD support: the vector types and intrinsics of the C compiler.
 *
 * This header is only part of programs published for a SIMD level with hardware intrinsics. Such code
 * is specific to a CPU family by design; programs published with '--simd none' never include it and stay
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
#error "IL2X: this program was generated with hardware intrinsics, which are not known for this compiler or CPU. Publish it with '--simd none' for portable code."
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
#endif

#elif defined(IL2X_SIMD_RISCV)

/*
 * The vector extension of RISC-V (V 1.0). .NET has no intrinsics classes for it, so these are the functions of
 * the internal class IL2X.Runtime.RiscVVector, which Vector128 runs on in a build for riscv64-v1.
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

#endif

#endif
