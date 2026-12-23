using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>AVX: 256 bit vectors of floating point numbers.</summary>
	[InstructionSet(InstructionSet.Avx)]
	public abstract unsafe class Avx : Sse42
	{
		internal Avx() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm256_add_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Add(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_sub_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Subtract(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_mul_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Multiply(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_div_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Divide(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_and_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> And(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_or_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Or(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_xor_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Xor(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_andnot_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> AndNot(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_min_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Min(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_max_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Max(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_addsub_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> AddSubtract(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_hadd_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> HorizontalAdd(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_hsub_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> HorizontalSubtract(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_unpackhi_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> UnpackHigh(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_unpacklo_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> UnpackLow(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_sqrt_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Sqrt(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm256_ceil_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Ceiling(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm256_floor_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Floor(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm256_round_ps", Header = "il2x_simd.h")]
		internal static extern Vector256<float> Round(Vector256<float> value, [ConstantExpected] byte mode);

		public static Vector256<float> RoundToNearestInteger(Vector256<float> value) => Round(value, 8);

		public static Vector256<float> RoundToNegativeInfinity(Vector256<float> value) => Round(value, 9);

		public static Vector256<float> RoundToPositiveInfinity(Vector256<float> value) => Round(value, 10);

		public static Vector256<float> RoundToZero(Vector256<float> value) => Round(value, 11);

		public static Vector256<float> RoundCurrentDirection(Vector256<float> value) => Round(value, 4);

		[NativeExtern(NativeTarget.C, "_mm256_blend_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Blend(Vector256<float> left, Vector256<float> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_blendv_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> BlendVariable(Vector256<float> left, Vector256<float> right, Vector256<float> mask);

		[NativeExtern(NativeTarget.C, "_mm256_cmp_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Compare(Vector256<float> left, Vector256<float> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

		[NativeExtern(NativeTarget.C, "_mm_cmp_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Compare(Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

		[NativeExtern(NativeTarget.C, "_mm_cmp_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalar(Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

		public static Vector256<float> CompareEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedEqualNonSignaling);

		public static Vector256<float> CompareNotEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotEqualNonSignaling);

		public static Vector256<float> CompareLessThan(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanSignaling);

		public static Vector256<float> CompareLessThanOrEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanOrEqualSignaling);

		public static Vector256<float> CompareGreaterThan(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanSignaling);

		public static Vector256<float> CompareGreaterThanOrEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanOrEqualSignaling);

		public static Vector256<float> CompareNotLessThan(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanSignaling);

		public static Vector256<float> CompareNotLessThanOrEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanOrEqualSignaling);

		public static Vector256<float> CompareNotGreaterThan(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanSignaling);

		public static Vector256<float> CompareNotGreaterThanOrEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanOrEqualSignaling);

		public static Vector256<float> CompareOrdered(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedNonSignaling);

		public static Vector256<float> CompareUnordered(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNonSignaling);

		[NativeExtern(NativeTarget.C, "_mm256_movemask_ps", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm256_permute_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Permute(Vector256<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_permute_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Permute(Vector128<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_permute2f128_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Permute2x128(Vector256<float> left, Vector256<float> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_shuffle_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Shuffle(Vector256<float> left, Vector256<float> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_testz_ps", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm_testz_ps", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_testc_ps", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm_testc_ps", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_testnzc_ps", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "_mm_testnzc_ps", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm256_extractf128_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> ExtractVector128(Vector256<float> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_insertf128_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> InsertVector128(Vector256<float> value, Vector128<float> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_loadu_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> LoadVector256(float* address);

		[NativeExtern(NativeTarget.C, "_mm256_load_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> LoadAlignedVector256(float* address);

		[NativeExtern(NativeTarget.C, "_mm256_storeu_ps", Header = "il2x_simd.h")]
		public static extern void Store(float* address, Vector256<float> source);

		[NativeExtern(NativeTarget.C, "_mm256_store_ps", Header = "il2x_simd.h")]
		public static extern void StoreAligned(float* address, Vector256<float> source);

		[NativeExtern(NativeTarget.C, "_mm256_stream_ps", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(float* address, Vector256<float> source);

		[NativeExtern(NativeTarget.C, "_mm256_set1_ps", Header = "il2x_simd.h")]
		internal static extern Vector256<float> SetAllVector256(float value);

		[NativeExtern(NativeTarget.C, "_mm256_setr_m128", Header = "il2x_simd.h")]
		internal static extern Vector256<float> ToVector256(Vector128<float> lower, Vector128<float> upper);

		[NativeExtern(NativeTarget.C, "_mm256_castps256_ps128", Header = "il2x_simd.h")]
		internal static extern Vector128<float> GetLower(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm256_add_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Add(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_sub_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Subtract(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_mul_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Multiply(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_div_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Divide(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_and_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> And(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_or_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Or(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_xor_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Xor(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_andnot_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> AndNot(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_min_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Min(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_max_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Max(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_addsub_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> AddSubtract(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_hadd_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> HorizontalAdd(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_hsub_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> HorizontalSubtract(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_unpackhi_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> UnpackHigh(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_unpacklo_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> UnpackLow(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_sqrt_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Sqrt(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "_mm256_ceil_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Ceiling(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "_mm256_floor_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Floor(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "_mm256_round_pd", Header = "il2x_simd.h")]
		internal static extern Vector256<double> Round(Vector256<double> value, [ConstantExpected] byte mode);

		public static Vector256<double> RoundToNearestInteger(Vector256<double> value) => Round(value, 8);

		public static Vector256<double> RoundToNegativeInfinity(Vector256<double> value) => Round(value, 9);

		public static Vector256<double> RoundToPositiveInfinity(Vector256<double> value) => Round(value, 10);

		public static Vector256<double> RoundToZero(Vector256<double> value) => Round(value, 11);

		public static Vector256<double> RoundCurrentDirection(Vector256<double> value) => Round(value, 4);

		[NativeExtern(NativeTarget.C, "_mm256_blend_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Blend(Vector256<double> left, Vector256<double> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_blendv_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> BlendVariable(Vector256<double> left, Vector256<double> right, Vector256<double> mask);

		[NativeExtern(NativeTarget.C, "_mm256_cmp_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Compare(Vector256<double> left, Vector256<double> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

		[NativeExtern(NativeTarget.C, "_mm_cmp_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Compare(Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

		[NativeExtern(NativeTarget.C, "_mm_cmp_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalar(Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

		public static Vector256<double> CompareEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedEqualNonSignaling);

		public static Vector256<double> CompareNotEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotEqualNonSignaling);

		public static Vector256<double> CompareLessThan(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanSignaling);

		public static Vector256<double> CompareLessThanOrEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanOrEqualSignaling);

		public static Vector256<double> CompareGreaterThan(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanSignaling);

		public static Vector256<double> CompareGreaterThanOrEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanOrEqualSignaling);

		public static Vector256<double> CompareNotLessThan(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanSignaling);

		public static Vector256<double> CompareNotLessThanOrEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanOrEqualSignaling);

		public static Vector256<double> CompareNotGreaterThan(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanSignaling);

		public static Vector256<double> CompareNotGreaterThanOrEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanOrEqualSignaling);

		public static Vector256<double> CompareOrdered(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedNonSignaling);

		public static Vector256<double> CompareUnordered(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNonSignaling);

		[NativeExtern(NativeTarget.C, "_mm256_movemask_pd", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "_mm256_permute_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Permute(Vector256<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_permute_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Permute(Vector128<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_permute2f128_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Permute2x128(Vector256<double> left, Vector256<double> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_shuffle_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> Shuffle(Vector256<double> left, Vector256<double> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_testz_pd", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm_testz_pd", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_testc_pd", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm_testc_pd", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_testnzc_pd", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "_mm_testnzc_pd", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm256_extractf128_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ExtractVector128(Vector256<double> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_insertf128_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> InsertVector128(Vector256<double> value, Vector128<double> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_loadu_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> LoadVector256(double* address);

		[NativeExtern(NativeTarget.C, "_mm256_load_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> LoadAlignedVector256(double* address);

		[NativeExtern(NativeTarget.C, "_mm256_storeu_pd", Header = "il2x_simd.h")]
		public static extern void Store(double* address, Vector256<double> source);

		[NativeExtern(NativeTarget.C, "_mm256_store_pd", Header = "il2x_simd.h")]
		public static extern void StoreAligned(double* address, Vector256<double> source);

		[NativeExtern(NativeTarget.C, "_mm256_stream_pd", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(double* address, Vector256<double> source);

		[NativeExtern(NativeTarget.C, "_mm256_set1_pd", Header = "il2x_simd.h")]
		internal static extern Vector256<double> SetAllVector256(double value);

		[NativeExtern(NativeTarget.C, "_mm256_setr_m128d", Header = "il2x_simd.h")]
		internal static extern Vector256<double> ToVector256(Vector128<double> lower, Vector128<double> upper);

		[NativeExtern(NativeTarget.C, "_mm256_castpd256_pd128", Header = "il2x_simd.h")]
		internal static extern Vector128<double> GetLower(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "_mm256_rcp_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> Reciprocal(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm256_rsqrt_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ReciprocalSqrt(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm256_dp_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> DotProduct(Vector256<float> left, Vector256<float> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_moveldup_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> DuplicateEvenIndexed(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm256_movedup_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> DuplicateEvenIndexed(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "_mm256_movehdup_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> DuplicateOddIndexed(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm_broadcast_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> BroadcastScalarToVector128(float* source);

		[NativeExtern(NativeTarget.C, "_mm256_broadcast_ss", Header = "il2x_simd.h")]
		public static extern Vector256<float> BroadcastScalarToVector256(float* source);

		[NativeExtern(NativeTarget.C, "_mm256_broadcast_sd", Header = "il2x_simd.h")]
		public static extern Vector256<double> BroadcastScalarToVector256(double* source);

		[NativeExtern(NativeTarget.C, "_mm256_broadcast_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> BroadcastVector128ToVector256(float* address);

		[NativeExtern(NativeTarget.C, "_mm256_broadcast_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> BroadcastVector128ToVector256(double* address);

		[NativeExtern(NativeTarget.C, "_mm256_cvtpd_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "_mm256_cvtpd_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertToVector128Single(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "_mm256_cvtps_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> ConvertToVector256Int32(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm256_cvtepi32_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertToVector256Single(Vector256<int> value);

		[NativeExtern(NativeTarget.C, "_mm256_cvtps_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> ConvertToVector256Double(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm256_cvtepi32_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> ConvertToVector256Double(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "_mm256_cvttpd_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32WithTruncation(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "_mm256_cvttps_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> ConvertToVector256Int32WithTruncation(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm256_permutevar_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> PermuteVar(Vector256<float> left, Vector256<int> control);

		[NativeExtern(NativeTarget.C, "_mm_permutevar_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> PermuteVar(Vector128<float> left, Vector128<int> control);

		[NativeExtern(NativeTarget.C, "_mm256_permutevar_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> PermuteVar(Vector256<double> left, Vector256<long> control);

		[NativeExtern(NativeTarget.C, "_mm_permutevar_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> PermuteVar(Vector128<double> left, Vector128<long> control);

		[NativeExtern(NativeTarget.C, "_mm256_extractf128_si256", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ExtractVector128(Vector256<sbyte> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_insertf128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<sbyte> InsertVector128(Vector256<sbyte> value, Vector128<sbyte> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_permute2f128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<sbyte> Permute2x128(Vector256<sbyte> left, Vector256<sbyte> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_loadu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<sbyte> LoadVector256(sbyte* address);

		[NativeExtern(NativeTarget.C, "_mm256_load_si256", Header = "il2x_simd.h")]
		public static extern Vector256<sbyte> LoadAlignedVector256(sbyte* address);

		[NativeExtern(NativeTarget.C, "_mm256_lddqu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<sbyte> LoadDquVector256(sbyte* address);

		[NativeExtern(NativeTarget.C, "_mm256_storeu_si256", Header = "il2x_simd.h")]
		public static extern void Store(sbyte* address, Vector256<sbyte> source);

		[NativeExtern(NativeTarget.C, "_mm256_store_si256", Header = "il2x_simd.h")]
		public static extern void StoreAligned(sbyte* address, Vector256<sbyte> source);

		[NativeExtern(NativeTarget.C, "_mm256_stream_si256", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(sbyte* address, Vector256<sbyte> source);

		[NativeExtern(NativeTarget.C, "_mm256_testz_si256", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector256<sbyte> left, Vector256<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm256_testc_si256", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector256<sbyte> left, Vector256<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm256_testnzc_si256", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector256<sbyte> left, Vector256<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm256_setr_m128i", Header = "il2x_simd.h")]
		internal static extern Vector256<sbyte> ToVector256(Vector128<sbyte> lower, Vector128<sbyte> upper);

		[NativeExtern(NativeTarget.C, "_mm256_castsi256_si128", Header = "il2x_simd.h")]
		internal static extern Vector128<sbyte> GetLower(Vector256<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm256_extractf128_si256", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ExtractVector128(Vector256<byte> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_insertf128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<byte> InsertVector128(Vector256<byte> value, Vector128<byte> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_permute2f128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<byte> Permute2x128(Vector256<byte> left, Vector256<byte> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_loadu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<byte> LoadVector256(byte* address);

		[NativeExtern(NativeTarget.C, "_mm256_load_si256", Header = "il2x_simd.h")]
		public static extern Vector256<byte> LoadAlignedVector256(byte* address);

		[NativeExtern(NativeTarget.C, "_mm256_lddqu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<byte> LoadDquVector256(byte* address);

		[NativeExtern(NativeTarget.C, "_mm256_storeu_si256", Header = "il2x_simd.h")]
		public static extern void Store(byte* address, Vector256<byte> source);

		[NativeExtern(NativeTarget.C, "_mm256_store_si256", Header = "il2x_simd.h")]
		public static extern void StoreAligned(byte* address, Vector256<byte> source);

		[NativeExtern(NativeTarget.C, "_mm256_stream_si256", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(byte* address, Vector256<byte> source);

		[NativeExtern(NativeTarget.C, "_mm256_testz_si256", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "_mm256_testc_si256", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "_mm256_testnzc_si256", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "_mm256_setr_m128i", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> ToVector256(Vector128<byte> lower, Vector128<byte> upper);

		[NativeExtern(NativeTarget.C, "_mm256_castsi256_si128", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> GetLower(Vector256<byte> value);

		[NativeExtern(NativeTarget.C, "_mm256_extractf128_si256", Header = "il2x_simd.h")]
		public static extern Vector128<short> ExtractVector128(Vector256<short> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_insertf128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<short> InsertVector128(Vector256<short> value, Vector128<short> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_permute2f128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<short> Permute2x128(Vector256<short> left, Vector256<short> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_loadu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<short> LoadVector256(short* address);

		[NativeExtern(NativeTarget.C, "_mm256_load_si256", Header = "il2x_simd.h")]
		public static extern Vector256<short> LoadAlignedVector256(short* address);

		[NativeExtern(NativeTarget.C, "_mm256_lddqu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<short> LoadDquVector256(short* address);

		[NativeExtern(NativeTarget.C, "_mm256_storeu_si256", Header = "il2x_simd.h")]
		public static extern void Store(short* address, Vector256<short> source);

		[NativeExtern(NativeTarget.C, "_mm256_store_si256", Header = "il2x_simd.h")]
		public static extern void StoreAligned(short* address, Vector256<short> source);

		[NativeExtern(NativeTarget.C, "_mm256_stream_si256", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(short* address, Vector256<short> source);

		[NativeExtern(NativeTarget.C, "_mm256_testz_si256", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector256<short> left, Vector256<short> right);

		[NativeExtern(NativeTarget.C, "_mm256_testc_si256", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector256<short> left, Vector256<short> right);

		[NativeExtern(NativeTarget.C, "_mm256_testnzc_si256", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector256<short> left, Vector256<short> right);

		[NativeExtern(NativeTarget.C, "_mm256_setr_m128i", Header = "il2x_simd.h")]
		internal static extern Vector256<short> ToVector256(Vector128<short> lower, Vector128<short> upper);

		[NativeExtern(NativeTarget.C, "_mm256_castsi256_si128", Header = "il2x_simd.h")]
		internal static extern Vector128<short> GetLower(Vector256<short> value);

		[NativeExtern(NativeTarget.C, "_mm256_extractf128_si256", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ExtractVector128(Vector256<ushort> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_insertf128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<ushort> InsertVector128(Vector256<ushort> value, Vector128<ushort> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_permute2f128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<ushort> Permute2x128(Vector256<ushort> left, Vector256<ushort> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_loadu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<ushort> LoadVector256(ushort* address);

		[NativeExtern(NativeTarget.C, "_mm256_load_si256", Header = "il2x_simd.h")]
		public static extern Vector256<ushort> LoadAlignedVector256(ushort* address);

		[NativeExtern(NativeTarget.C, "_mm256_lddqu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<ushort> LoadDquVector256(ushort* address);

		[NativeExtern(NativeTarget.C, "_mm256_storeu_si256", Header = "il2x_simd.h")]
		public static extern void Store(ushort* address, Vector256<ushort> source);

		[NativeExtern(NativeTarget.C, "_mm256_store_si256", Header = "il2x_simd.h")]
		public static extern void StoreAligned(ushort* address, Vector256<ushort> source);

		[NativeExtern(NativeTarget.C, "_mm256_stream_si256", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(ushort* address, Vector256<ushort> source);

		[NativeExtern(NativeTarget.C, "_mm256_testz_si256", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm256_testc_si256", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm256_testnzc_si256", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm256_setr_m128i", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> ToVector256(Vector128<ushort> lower, Vector128<ushort> upper);

		[NativeExtern(NativeTarget.C, "_mm256_castsi256_si128", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> GetLower(Vector256<ushort> value);

		[NativeExtern(NativeTarget.C, "_mm256_extractf128_si256", Header = "il2x_simd.h")]
		public static extern Vector128<int> ExtractVector128(Vector256<int> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_insertf128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<int> InsertVector128(Vector256<int> value, Vector128<int> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_permute2f128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<int> Permute2x128(Vector256<int> left, Vector256<int> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_loadu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<int> LoadVector256(int* address);

		[NativeExtern(NativeTarget.C, "_mm256_load_si256", Header = "il2x_simd.h")]
		public static extern Vector256<int> LoadAlignedVector256(int* address);

		[NativeExtern(NativeTarget.C, "_mm256_lddqu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<int> LoadDquVector256(int* address);

		[NativeExtern(NativeTarget.C, "_mm256_storeu_si256", Header = "il2x_simd.h")]
		public static extern void Store(int* address, Vector256<int> source);

		[NativeExtern(NativeTarget.C, "_mm256_store_si256", Header = "il2x_simd.h")]
		public static extern void StoreAligned(int* address, Vector256<int> source);

		[NativeExtern(NativeTarget.C, "_mm256_stream_si256", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(int* address, Vector256<int> source);

		[NativeExtern(NativeTarget.C, "_mm256_testz_si256", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector256<int> left, Vector256<int> right);

		[NativeExtern(NativeTarget.C, "_mm256_testc_si256", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector256<int> left, Vector256<int> right);

		[NativeExtern(NativeTarget.C, "_mm256_testnzc_si256", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector256<int> left, Vector256<int> right);

		[NativeExtern(NativeTarget.C, "_mm256_setr_m128i", Header = "il2x_simd.h")]
		internal static extern Vector256<int> ToVector256(Vector128<int> lower, Vector128<int> upper);

		[NativeExtern(NativeTarget.C, "_mm256_castsi256_si128", Header = "il2x_simd.h")]
		internal static extern Vector128<int> GetLower(Vector256<int> value);

		[NativeExtern(NativeTarget.C, "_mm256_extractf128_si256", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ExtractVector128(Vector256<uint> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_insertf128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<uint> InsertVector128(Vector256<uint> value, Vector128<uint> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_permute2f128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<uint> Permute2x128(Vector256<uint> left, Vector256<uint> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_loadu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<uint> LoadVector256(uint* address);

		[NativeExtern(NativeTarget.C, "_mm256_load_si256", Header = "il2x_simd.h")]
		public static extern Vector256<uint> LoadAlignedVector256(uint* address);

		[NativeExtern(NativeTarget.C, "_mm256_lddqu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<uint> LoadDquVector256(uint* address);

		[NativeExtern(NativeTarget.C, "_mm256_storeu_si256", Header = "il2x_simd.h")]
		public static extern void Store(uint* address, Vector256<uint> source);

		[NativeExtern(NativeTarget.C, "_mm256_store_si256", Header = "il2x_simd.h")]
		public static extern void StoreAligned(uint* address, Vector256<uint> source);

		[NativeExtern(NativeTarget.C, "_mm256_stream_si256", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(uint* address, Vector256<uint> source);

		[NativeExtern(NativeTarget.C, "_mm256_testz_si256", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector256<uint> left, Vector256<uint> right);

		[NativeExtern(NativeTarget.C, "_mm256_testc_si256", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector256<uint> left, Vector256<uint> right);

		[NativeExtern(NativeTarget.C, "_mm256_testnzc_si256", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector256<uint> left, Vector256<uint> right);

		[NativeExtern(NativeTarget.C, "_mm256_setr_m128i", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> ToVector256(Vector128<uint> lower, Vector128<uint> upper);

		[NativeExtern(NativeTarget.C, "_mm256_castsi256_si128", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> GetLower(Vector256<uint> value);

		[NativeExtern(NativeTarget.C, "_mm256_extractf128_si256", Header = "il2x_simd.h")]
		public static extern Vector128<long> ExtractVector128(Vector256<long> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_insertf128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<long> InsertVector128(Vector256<long> value, Vector128<long> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_permute2f128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<long> Permute2x128(Vector256<long> left, Vector256<long> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_loadu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<long> LoadVector256(long* address);

		[NativeExtern(NativeTarget.C, "_mm256_load_si256", Header = "il2x_simd.h")]
		public static extern Vector256<long> LoadAlignedVector256(long* address);

		[NativeExtern(NativeTarget.C, "_mm256_lddqu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<long> LoadDquVector256(long* address);

		[NativeExtern(NativeTarget.C, "_mm256_storeu_si256", Header = "il2x_simd.h")]
		public static extern void Store(long* address, Vector256<long> source);

		[NativeExtern(NativeTarget.C, "_mm256_store_si256", Header = "il2x_simd.h")]
		public static extern void StoreAligned(long* address, Vector256<long> source);

		[NativeExtern(NativeTarget.C, "_mm256_stream_si256", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(long* address, Vector256<long> source);

		[NativeExtern(NativeTarget.C, "_mm256_testz_si256", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector256<long> left, Vector256<long> right);

		[NativeExtern(NativeTarget.C, "_mm256_testc_si256", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector256<long> left, Vector256<long> right);

		[NativeExtern(NativeTarget.C, "_mm256_testnzc_si256", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector256<long> left, Vector256<long> right);

		[NativeExtern(NativeTarget.C, "_mm256_setr_m128i", Header = "il2x_simd.h")]
		internal static extern Vector256<long> ToVector256(Vector128<long> lower, Vector128<long> upper);

		[NativeExtern(NativeTarget.C, "_mm256_castsi256_si128", Header = "il2x_simd.h")]
		internal static extern Vector128<long> GetLower(Vector256<long> value);

		[NativeExtern(NativeTarget.C, "_mm256_extractf128_si256", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ExtractVector128(Vector256<ulong> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_insertf128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<ulong> InsertVector128(Vector256<ulong> value, Vector128<ulong> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm256_permute2f128_si256", Header = "il2x_simd.h")]
		public static extern Vector256<ulong> Permute2x128(Vector256<ulong> left, Vector256<ulong> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm256_loadu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<ulong> LoadVector256(ulong* address);

		[NativeExtern(NativeTarget.C, "_mm256_load_si256", Header = "il2x_simd.h")]
		public static extern Vector256<ulong> LoadAlignedVector256(ulong* address);

		[NativeExtern(NativeTarget.C, "_mm256_lddqu_si256", Header = "il2x_simd.h")]
		public static extern Vector256<ulong> LoadDquVector256(ulong* address);

		[NativeExtern(NativeTarget.C, "_mm256_storeu_si256", Header = "il2x_simd.h")]
		public static extern void Store(ulong* address, Vector256<ulong> source);

		[NativeExtern(NativeTarget.C, "_mm256_store_si256", Header = "il2x_simd.h")]
		public static extern void StoreAligned(ulong* address, Vector256<ulong> source);

		[NativeExtern(NativeTarget.C, "_mm256_stream_si256", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(ulong* address, Vector256<ulong> source);

		[NativeExtern(NativeTarget.C, "_mm256_testz_si256", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm256_testc_si256", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm256_testnzc_si256", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm256_setr_m128i", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> ToVector256(Vector128<ulong> lower, Vector128<ulong> upper);

		[NativeExtern(NativeTarget.C, "_mm256_castsi256_si128", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> GetLower(Vector256<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm256_set1_epi8", Header = "il2x_simd.h")]
		internal static extern Vector256<sbyte> SetAllVector256(sbyte value);

		[NativeExtern(NativeTarget.C, "_mm256_set1_epi16", Header = "il2x_simd.h")]
		internal static extern Vector256<short> SetAllVector256(short value);

		[NativeExtern(NativeTarget.C, "_mm256_set1_epi32", Header = "il2x_simd.h")]
		internal static extern Vector256<int> SetAllVector256(int value);

		[NativeExtern(NativeTarget.C, "_mm256_set1_epi64x", Header = "il2x_simd.h")]
		internal static extern Vector256<long> SetAllVector256(long value);

		[NativeExtern(NativeTarget.C, "il2x_mm_maskload_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MaskLoad(double* address, Vector128<double> mask);

		[NativeExtern(NativeTarget.C, "il2x_mm_maskload_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> MaskLoad(float* address, Vector128<float> mask);

		[NativeExtern(NativeTarget.C, "il2x_mm256_maskload_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> MaskLoad(double* address, Vector256<double> mask);

		[NativeExtern(NativeTarget.C, "il2x_mm256_maskload_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> MaskLoad(float* address, Vector256<float> mask);

		[NativeExtern(NativeTarget.C, "il2x_mm_maskstore_pd", Header = "il2x_simd.h")]
		public static extern void MaskStore(double* address, Vector128<double> mask, Vector128<double> source);

		[NativeExtern(NativeTarget.C, "il2x_mm256_maskstore_pd", Header = "il2x_simd.h")]
		public static extern void MaskStore(double* address, Vector256<double> mask, Vector256<double> source);

		[NativeExtern(NativeTarget.C, "il2x_mm_maskstore_ps", Header = "il2x_simd.h")]
		public static extern void MaskStore(float* address, Vector128<float> mask, Vector128<float> source);

		[NativeExtern(NativeTarget.C, "il2x_mm256_maskstore_ps", Header = "il2x_simd.h")]
		public static extern void MaskStore(float* address, Vector256<float> mask, Vector256<float> source);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Avx, Is64Bit = true)]
		public new abstract class X64 : Sse42.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
