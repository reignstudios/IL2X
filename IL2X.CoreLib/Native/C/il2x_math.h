/*
 * IL2X single precision math (System.MathF).
 *
 * C89 only has the double precision functions; sinf and friends came with C99. .NET computes MathF with the
 * single precision functions of the C library, and their results are not always what rounding the double
 * precision result gives. Programs that depend on every bit (hashes, noise functions, ...) only behave the
 * same when the same functions are called, so they are used wherever the compiler is known to have them:
 *
 *   GCC and Clang   the builtins, which need no declaration and call the functions of the C library
 *   Visual C++      <math.h> declares them in every language mode
 *   C99 and later   <math.h>
 *   anything else   the double precision function, rounded to single precision. Exact for the square root,
 *                   floor, ceiling and absolute value; the others can differ from .NET in the last bit.
 *
 * Define IL2X_NO_FLOAT_MATH to force the last variant, for C libraries without the single precision functions.
 */
#ifndef IL2X_MATH_H
#define IL2X_MATH_H

#include "il2x_platform.h"

#include <math.h>

#if defined(IL2X_NO_FLOAT_MATH)
#define IL2X_FLOAT_MATH_DOUBLE 1
#elif defined(IL2X_GNU_EXTENSIONS)
#define il2x_f32_abs(x) __builtin_fabsf(x)
#define il2x_f32_sqrt(x) __builtin_sqrtf(x)
#define il2x_f32_floor(x) __builtin_floorf(x)
#define il2x_f32_ceil(x) __builtin_ceilf(x)
#define il2x_f32_sin(x) __builtin_sinf(x)
#define il2x_f32_cos(x) __builtin_cosf(x)
#define il2x_f32_tan(x) __builtin_tanf(x)
#define il2x_f32_atan2(y, x) __builtin_atan2f(y, x)
#define il2x_f32_pow(x, y) __builtin_powf(x, y)
#define il2x_f32_exp(x) __builtin_expf(x)
#define il2x_f32_log(x) __builtin_logf(x)
#elif defined(IL2X_COMPILER_MSVC) || (defined(__STDC_VERSION__) && __STDC_VERSION__ >= 199901L)
#define il2x_f32_abs(x) fabsf(x)
#define il2x_f32_sqrt(x) sqrtf(x)
#define il2x_f32_floor(x) floorf(x)
#define il2x_f32_ceil(x) ceilf(x)
#define il2x_f32_sin(x) sinf(x)
#define il2x_f32_cos(x) cosf(x)
#define il2x_f32_tan(x) tanf(x)
#define il2x_f32_atan2(y, x) atan2f(y, x)
#define il2x_f32_pow(x, y) powf(x, y)
#define il2x_f32_exp(x) expf(x)
#define il2x_f32_log(x) logf(x)
#else
#define IL2X_FLOAT_MATH_DOUBLE 1
#endif

#if defined(IL2X_FLOAT_MATH_DOUBLE)
#define il2x_f32_abs(x) ((il2x_f32)fabs((double)(x)))
#define il2x_f32_sqrt(x) ((il2x_f32)sqrt((double)(x)))
#define il2x_f32_floor(x) ((il2x_f32)floor((double)(x)))
#define il2x_f32_ceil(x) ((il2x_f32)ceil((double)(x)))
#define il2x_f32_sin(x) ((il2x_f32)sin((double)(x)))
#define il2x_f32_cos(x) ((il2x_f32)cos((double)(x)))
#define il2x_f32_tan(x) ((il2x_f32)tan((double)(x)))
#define il2x_f32_atan2(y, x) ((il2x_f32)atan2((double)(y), (double)(x)))
#define il2x_f32_pow(x, y) ((il2x_f32)pow((double)(x), (double)(y)))
#define il2x_f32_exp(x) ((il2x_f32)exp((double)(x)))
#define il2x_f32_log(x) ((il2x_f32)log((double)(x)))
#endif

#endif
