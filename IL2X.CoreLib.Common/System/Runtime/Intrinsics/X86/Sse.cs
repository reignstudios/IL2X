using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>SSE: 128 bit vectors of single precision numbers.</summary>
	[InstructionSet(InstructionSet.Sse)]
	public abstract unsafe class Sse : X86Base
	{
		internal Sse() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_add_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Add(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Subtract(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_mul_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Multiply(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_div_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Divide(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_and_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> And(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_or_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Or(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_xor_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Xor(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_andnot_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> AndNot(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_min_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Min(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_max_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Max(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_add_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> AddScalar(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> SubtractScalar(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_mul_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyScalar(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_div_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> DivideScalar(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_min_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> MinScalar(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_max_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> MaxScalar(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_sqrt_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Sqrt(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_sqrt_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> SqrtScalar(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_rcp_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Reciprocal(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_rcp_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReciprocalScalar(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_rsqrt_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReciprocalSqrt(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_rsqrt_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReciprocalSqrtScalar(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpneq_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareNotEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmplt_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareLessThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmple_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareLessThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpgt_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareGreaterThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpge_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareGreaterThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnlt_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareNotLessThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnle_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareNotLessThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpngt_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareNotGreaterThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnge_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareNotGreaterThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpord_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareOrdered(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpunord_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareUnordered(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpneq_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarNotEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmplt_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarLessThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmple_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarLessThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpgt_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarGreaterThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpge_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarGreaterThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnlt_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarNotLessThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnle_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarNotLessThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpngt_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarNotGreaterThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnge_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarNotGreaterThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpord_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarOrdered(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpunord_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareScalarUnordered(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_comieq_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_comineq_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedNotEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_comilt_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedLessThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_comile_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedLessThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_comigt_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedGreaterThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_comige_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedGreaterThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomieq_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomineq_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedNotEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomilt_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedLessThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomile_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedLessThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomigt_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedGreaterThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomige_ss", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedGreaterThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_cvtss_si32", Header = "il2x_simd.h")]
		public static extern int ConvertToInt32(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_cvttss_si32", Header = "il2x_simd.h")]
		public static extern int ConvertToInt32WithTruncation(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtsi32_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertScalarToVector128Single(Vector128<float> upper, int value);

		[NativeExtern(NativeTarget.C, "_mm_loadu_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> LoadVector128(float* address);

		[NativeExtern(NativeTarget.C, "_mm_load_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> LoadAlignedVector128(float* address);

		[NativeExtern(NativeTarget.C, "_mm_load_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> LoadScalarVector128(float* address);

		[NativeExtern(NativeTarget.C, "_mm_loadh_pi", Header = "il2x_simd.h")]
		public static extern Vector128<float> LoadHigh(Vector128<float> lower, float* address);

		[NativeExtern(NativeTarget.C, "_mm_loadl_pi", Header = "il2x_simd.h")]
		public static extern Vector128<float> LoadLow(Vector128<float> upper, float* address);

		[NativeExtern(NativeTarget.C, "_mm_storeu_ps", Header = "il2x_simd.h")]
		public static extern void Store(float* address, Vector128<float> source);

		[NativeExtern(NativeTarget.C, "_mm_store_ps", Header = "il2x_simd.h")]
		public static extern void StoreAligned(float* address, Vector128<float> source);

		[NativeExtern(NativeTarget.C, "_mm_stream_ps", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(float* address, Vector128<float> source);

		[NativeExtern(NativeTarget.C, "_mm_store_ss", Header = "il2x_simd.h")]
		public static extern void StoreScalar(float* address, Vector128<float> source);

		[NativeExtern(NativeTarget.C, "_mm_storeh_pi", Header = "il2x_simd.h")]
		public static extern void StoreHigh(float* address, Vector128<float> source);

		[NativeExtern(NativeTarget.C, "_mm_storel_pi", Header = "il2x_simd.h")]
		public static extern void StoreLow(float* address, Vector128<float> source);

		[NativeExtern(NativeTarget.C, "_mm_sfence", Header = "il2x_simd.h")]
		public static extern void StoreFence();

		[NativeExtern(NativeTarget.C, "_mm_movehl_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> MoveHighToLow(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_movelh_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> MoveLowToHigh(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_move_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> MoveScalar(Vector128<float> upper, Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_movemask_ps", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_shuffle_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Shuffle(Vector128<float> left, Vector128<float> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_unpackhi_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> UnpackHigh(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_unpacklo_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> UnpackLow(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_set1_ps", Header = "il2x_simd.h")]
		internal static extern Vector128<float> SetAllVector128(float value);

		[NativeExtern(NativeTarget.C, "_mm_setr_ps", Header = "il2x_simd.h")]
		internal static extern Vector128<float> SetVector128(float e0, float e1, float e2, float e3);

		[NativeExtern(NativeTarget.C, "_mm_cvtss_f32", Header = "il2x_simd.h")]
		internal static extern float ToScalar(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_rcp_ss_2", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReciprocalScalar(Vector128<float> upper, Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_rsqrt_ss_2", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReciprocalSqrtScalar(Vector128<float> upper, Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_sqrt_ss_2", Header = "il2x_simd.h")]
		public static extern Vector128<float> SqrtScalar(Vector128<float> upper, Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_prefetch_t0", Header = "il2x_simd.h")]
		public static extern void Prefetch0(void* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_prefetch_t1", Header = "il2x_simd.h")]
		public static extern void Prefetch1(void* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_prefetch_t2", Header = "il2x_simd.h")]
		public static extern void Prefetch2(void* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_prefetch_nta", Header = "il2x_simd.h")]
		public static extern void PrefetchNonTemporal(void* address);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Sse, Is64Bit = true)]
		public new abstract class X64 : X86Base.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm_cvtss_si64", Header = "il2x_simd.h")]
			public static extern long ConvertToInt64(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_cvttss_si64", Header = "il2x_simd.h")]
			public static extern long ConvertToInt64WithTruncation(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsi64_ss", Header = "il2x_simd.h")]
			public static extern Vector128<float> ConvertScalarToVector128Single(Vector128<float> upper, long value);
		}
	}
}
