/*
 * IL2X math functions that C89 does not have (System.MathF and parts of System.Math).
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
 * The same holds for the double precision functions that came with C99 (asinh, acosh, atanh, log2 and cbrt):
 * where the compiler is not known to have them they are computed from C89 functions, to within a few units
 * in the last place.
 *
 * Define IL2X_NO_FLOAT_MATH to force the last variant, for C libraries that only have the functions of C89.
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
#define il2x_f32_asin(x) __builtin_asinf(x)
#define il2x_f32_acos(x) __builtin_acosf(x)
#define il2x_f32_atan(x) __builtin_atanf(x)
#define il2x_f32_atan2(y, x) __builtin_atan2f(y, x)
#define il2x_f32_sinh(x) __builtin_sinhf(x)
#define il2x_f32_cosh(x) __builtin_coshf(x)
#define il2x_f32_tanh(x) __builtin_tanhf(x)
#define il2x_f32_asinh(x) __builtin_asinhf(x)
#define il2x_f32_acosh(x) __builtin_acoshf(x)
#define il2x_f32_atanh(x) __builtin_atanhf(x)
#define il2x_f32_pow(x, y) __builtin_powf(x, y)
#define il2x_f32_exp(x) __builtin_expf(x)
#define il2x_f32_log(x) __builtin_logf(x)
#define il2x_f32_log2(x) __builtin_log2f(x)
#define il2x_f32_log10(x) __builtin_log10f(x)
#define il2x_f32_cbrt(x) __builtin_cbrtf(x)
#define il2x_f64_asinh(x) __builtin_asinh(x)
#define il2x_f64_acosh(x) __builtin_acosh(x)
#define il2x_f64_atanh(x) __builtin_atanh(x)
#define il2x_f64_log2(x) __builtin_log2(x)
#define il2x_f64_cbrt(x) __builtin_cbrt(x)
#elif defined(IL2X_COMPILER_MSVC) || (defined(__STDC_VERSION__) && __STDC_VERSION__ >= 199901L)
#define il2x_f32_abs(x) fabsf(x)
#define il2x_f32_sqrt(x) sqrtf(x)
#define il2x_f32_floor(x) floorf(x)
#define il2x_f32_ceil(x) ceilf(x)
#define il2x_f32_sin(x) sinf(x)
#define il2x_f32_cos(x) cosf(x)
#define il2x_f32_tan(x) tanf(x)
#define il2x_f32_asin(x) asinf(x)
#define il2x_f32_acos(x) acosf(x)
#define il2x_f32_atan(x) atanf(x)
#define il2x_f32_atan2(y, x) atan2f(y, x)
#define il2x_f32_sinh(x) sinhf(x)
#define il2x_f32_cosh(x) coshf(x)
#define il2x_f32_tanh(x) tanhf(x)
#define il2x_f32_asinh(x) asinhf(x)
#define il2x_f32_acosh(x) acoshf(x)
#define il2x_f32_atanh(x) atanhf(x)
#define il2x_f32_pow(x, y) powf(x, y)
#define il2x_f32_exp(x) expf(x)
#define il2x_f32_log(x) logf(x)
#define il2x_f32_log2(x) log2f(x)
#define il2x_f32_log10(x) log10f(x)
#define il2x_f32_cbrt(x) cbrtf(x)
#define il2x_f64_asinh(x) asinh(x)
#define il2x_f64_acosh(x) acosh(x)
#define il2x_f64_atanh(x) atanh(x)
#define il2x_f64_log2(x) log2(x)
#define il2x_f64_cbrt(x) cbrt(x)
#else
#define IL2X_FLOAT_MATH_DOUBLE 1
#endif

#if defined(IL2X_FLOAT_MATH_DOUBLE)

/*
 * The functions of C99, from those of C89. NaN and the infinities need no special cases unless noted:
 * the formulas produce what the functions are specified to return for them.
 */

#define IL2X_MATH_LN2 0.693147180559945309417232121458

static IL2X_INLINE il2x_f64 il2x_f64_asinh(il2x_f64 x)
{
	il2x_f64 magnitude = fabs(x);
	il2x_f64 result;
	if (!(magnitude >= 1.0e-8)) return x; /* asinh(x) is x here, and this keeps NaN and the sign of zero */
	if (magnitude > 1.0e150) result = log(magnitude) + IL2X_MATH_LN2; /* the square would overflow */
	else result = log(magnitude + sqrt(magnitude * magnitude + 1.0));
	return x < 0.0 ? -result : result;
}

static IL2X_INLINE il2x_f64 il2x_f64_acosh(il2x_f64 x)
{
	if (x > 1.0e150) return log(x) + IL2X_MATH_LN2; /* the square would overflow */
	return log(x + sqrt(x * x - 1.0)); /* NaN below 1: the square root of a negative number */
}

static IL2X_INLINE il2x_f64 il2x_f64_atanh(il2x_f64 x)
{
	if (fabs(x) < 1.0e-8) return x; /* atanh(x) is x here, and this keeps the sign of zero */
	return 0.5 * log((1.0 + x) / (1.0 - x));
}

static IL2X_INLINE il2x_f64 il2x_f64_log2(il2x_f64 x)
{
	return log(x) / IL2X_MATH_LN2;
}

static IL2X_INLINE il2x_f64 il2x_f64_cbrt(il2x_f64 x)
{
	il2x_f64 magnitude = fabs(x);
	il2x_f64 result;
	if (!(magnitude > 0.0) || magnitude - magnitude != 0.0) return x; /* zero, NaN and the infinities */
	result = pow(magnitude, 1.0 / 3.0);
	result -= (result * result * result - magnitude) / (3.0 * result * result); /* one step of Newton's method */
	return x < 0.0 ? -result : result;
}

#define il2x_f32_abs(x) ((il2x_f32)fabs((double)(x)))
#define il2x_f32_sqrt(x) ((il2x_f32)sqrt((double)(x)))
#define il2x_f32_floor(x) ((il2x_f32)floor((double)(x)))
#define il2x_f32_ceil(x) ((il2x_f32)ceil((double)(x)))
#define il2x_f32_sin(x) ((il2x_f32)sin((double)(x)))
#define il2x_f32_cos(x) ((il2x_f32)cos((double)(x)))
#define il2x_f32_tan(x) ((il2x_f32)tan((double)(x)))
#define il2x_f32_asin(x) ((il2x_f32)asin((double)(x)))
#define il2x_f32_acos(x) ((il2x_f32)acos((double)(x)))
#define il2x_f32_atan(x) ((il2x_f32)atan((double)(x)))
#define il2x_f32_atan2(y, x) ((il2x_f32)atan2((double)(y), (double)(x)))
#define il2x_f32_sinh(x) ((il2x_f32)sinh((double)(x)))
#define il2x_f32_cosh(x) ((il2x_f32)cosh((double)(x)))
#define il2x_f32_tanh(x) ((il2x_f32)tanh((double)(x)))
#define il2x_f32_asinh(x) ((il2x_f32)il2x_f64_asinh((double)(x)))
#define il2x_f32_acosh(x) ((il2x_f32)il2x_f64_acosh((double)(x)))
#define il2x_f32_atanh(x) ((il2x_f32)il2x_f64_atanh((double)(x)))
#define il2x_f32_pow(x, y) ((il2x_f32)pow((double)(x), (double)(y)))
#define il2x_f32_exp(x) ((il2x_f32)exp((double)(x)))
#define il2x_f32_log(x) ((il2x_f32)log((double)(x)))
#define il2x_f32_log2(x) ((il2x_f32)il2x_f64_log2((double)(x)))
#define il2x_f32_log10(x) ((il2x_f32)log10((double)(x)))
#define il2x_f32_cbrt(x) ((il2x_f32)il2x_f64_cbrt((double)(x)))
#endif

#endif
