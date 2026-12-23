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
 */
#if defined(IL2X_GNU_EXTENSIONS) && defined(IL2X_SIMD_ARM)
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
#endif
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

#endif

#endif
