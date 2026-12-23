using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>AVX-512 DQ: more instructions on 32 and 64 bit elements.</summary>
	[InstructionSet(InstructionSet.Avx512DQ)]
	public abstract unsafe class Avx512DQ : Avx512F
	{
		internal Avx512DQ() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm512_and_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> And(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_or_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Or(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_xor_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Xor(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_andnot_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> AndNot(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_range_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Range(Vector512<float> left, Vector512<float> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_reduce_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Reduce(Vector512<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_and_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> And(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_or_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Or(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_xor_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Xor(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_andnot_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> AndNot(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_range_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Range(Vector512<double> left, Vector512<double> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_reduce_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Reduce(Vector512<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_mullo_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> MultiplyLow(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "_mm512_mullo_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> MultiplyLow(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm512_cvtpd_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtps_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvttpd_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64WithTruncation(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvttps_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64WithTruncation(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtpd_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtps_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvttpd_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64WithTruncation(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvttps_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64WithTruncation(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> ConvertToVector512Double(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu64_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> ConvertToVector512Double(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertToVector256Single(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu64_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertToVector256Single(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_extractf64x2_pd", Header = "il2x_simd.h")]
		public static new extern Vector128<double> ExtractVector128(Vector512<double> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti64x2_epi64", Header = "il2x_simd.h")]
		public static new extern Vector128<long> ExtractVector128(Vector512<long> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti64x2_epi64", Header = "il2x_simd.h")]
		public static new extern Vector128<ulong> ExtractVector128(Vector512<ulong> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extractf32x8_ps", Header = "il2x_simd.h")]
		public static new extern Vector256<float> ExtractVector256(Vector512<float> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti32x8_epi32", Header = "il2x_simd.h")]
		public static new extern Vector256<int> ExtractVector256(Vector512<int> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti32x8_epi32", Header = "il2x_simd.h")]
		public static new extern Vector256<uint> ExtractVector256(Vector512<uint> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_insertf64x2", Header = "il2x_simd.h")]
		public static new extern Vector512<double> InsertVector128(Vector512<double> value, Vector128<double> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti64x2", Header = "il2x_simd.h")]
		public static new extern Vector512<long> InsertVector128(Vector512<long> value, Vector128<long> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti64x2", Header = "il2x_simd.h")]
		public static new extern Vector512<ulong> InsertVector128(Vector512<ulong> value, Vector128<ulong> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_insertf32x8", Header = "il2x_simd.h")]
		public static new extern Vector512<float> InsertVector256(Vector512<float> value, Vector256<float> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti32x8", Header = "il2x_simd.h")]
		public static new extern Vector512<int> InsertVector256(Vector512<int> value, Vector256<int> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti32x8", Header = "il2x_simd.h")]
		public static new extern Vector512<uint> InsertVector256(Vector512<uint> value, Vector256<uint> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_broadcast_i32x2", Header = "il2x_simd.h")]
		public static extern Vector512<int> BroadcastPairScalarToVector512(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_broadcast_i32x2", Header = "il2x_simd.h")]
		public static extern Vector512<uint> BroadcastPairScalarToVector512(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_broadcast_f32x2", Header = "il2x_simd.h")]
		public static extern Vector512<float> BroadcastPairScalarToVector512(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_i64x2_load", Header = "il2x_simd.h")]
		public static extern Vector512<long> BroadcastVector128ToVector512(long* address);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_i64x2_load", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> BroadcastVector128ToVector512(ulong* address);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_f64x2_load", Header = "il2x_simd.h")]
		public static extern Vector512<double> BroadcastVector128ToVector512(double* address);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_i32x8_load", Header = "il2x_simd.h")]
		public static extern Vector512<int> BroadcastVector256ToVector512(int* address);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_i32x8_load", Header = "il2x_simd.h")]
		public static extern Vector512<uint> BroadcastVector256ToVector512(uint* address);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_f32x8_load", Header = "il2x_simd.h")]
		public static extern Vector512<float> BroadcastVector256ToVector512(float* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_movemask_pd_k", Header = "il2x_simd.h")]
		public static new extern int MoveMask(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_movemask_epi16_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_movemask_epi32_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_movemask_epi64_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_movemask_ps_k", Header = "il2x_simd.h")]
		public static new extern int MoveMask(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_movemask_epi16_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_movemask_epi32_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_movemask_epi64_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector128<ulong> value);

		[NativeExtern(NativeTarget.C, "il2x_mm256_movemask_pd_k", Header = "il2x_simd.h")]
		public static new extern int MoveMask(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "il2x_mm256_movemask_epi32_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector256<int> value);

		[NativeExtern(NativeTarget.C, "il2x_mm256_movemask_epi64_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector256<long> value);

		[NativeExtern(NativeTarget.C, "il2x_mm256_movemask_ps_k", Header = "il2x_simd.h")]
		public static new extern int MoveMask(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm256_movemask_epi32_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector256<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_mm256_movemask_epi64_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector256<ulong> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_movemask_pd_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_movemask_epi64_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_movemask_epi64_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_fpclass_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Classify(Vector512<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_fpclass_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Classify(Vector512<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm_fpclass_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ClassifyScalar(Vector128<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm_fpclass_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ClassifyScalar(Vector128<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundepi64_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertToVector256Single(Vector512<long> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundepu64_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertToVector256Single(Vector512<ulong> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundepi64_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> ConvertToVector512Double(Vector512<long> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundepu64_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> ConvertToVector512Double(Vector512<ulong> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundps_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64(Vector256<float> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundpd_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64(Vector512<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundps_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64(Vector256<float> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundpd_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64(Vector512<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_range_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> RangeScalar(Vector128<double> left, Vector128<double> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_range_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> RangeScalar(Vector128<float> left, Vector128<float> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm_reduce_sd_1", Header = "il2x_simd.h")]
		public static extern Vector128<double> ReduceScalar(Vector128<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_reduce_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ReduceScalar(Vector128<double> upper, Vector128<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm_reduce_ss_1", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReduceScalar(Vector128<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_reduce_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReduceScalar(Vector128<float> upper, Vector128<float> value, [ConstantExpected] byte control);

		/// <summary>The instructions on 128 and 256 bit vectors (AVX-512 VL), which IL2X always has together with the ones on 512 bit vectors.</summary>
		[InstructionSet(InstructionSet.Avx512DQ)]
		public new abstract class VL : Avx512F.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm256_mullo_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> MultiplyLow(Vector256<long> left, Vector256<long> right);

			[NativeExtern(NativeTarget.C, "_mm256_mullo_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> MultiplyLow(Vector256<ulong> left, Vector256<ulong> right);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> ConvertToVector256Double(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepu64_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> ConvertToVector256Double(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtpd_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> ConvertToVector256Int64(Vector256<double> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvttpd_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> ConvertToVector256Int64WithTruncation(Vector256<double> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtpd_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> ConvertToVector256UInt64(Vector256<double> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvttpd_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> ConvertToVector256UInt64WithTruncation(Vector256<double> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtps_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> ConvertToVector256Int64(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvttps_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> ConvertToVector256Int64WithTruncation(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtps_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> ConvertToVector256UInt64(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvttps_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> ConvertToVector256UInt64WithTruncation(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> ConvertToVector128Single(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepu64_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> ConvertToVector128Single(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_range_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> Range(Vector256<float> left, Vector256<float> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_reduce_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> Reduce(Vector256<float> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_range_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> Range(Vector256<double> left, Vector256<double> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_reduce_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> Reduce(Vector256<double> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_mullo_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> MultiplyLow(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "_mm_mullo_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> MultiplyLow(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> ConvertToVector128Double(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepu64_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> ConvertToVector128Double(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtpd_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ConvertToVector128Int64(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_cvttpd_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ConvertToVector128Int64WithTruncation(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtpd_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ConvertToVector128UInt64(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_cvttpd_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ConvertToVector128UInt64WithTruncation(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtps_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ConvertToVector128Int64(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_cvttps_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ConvertToVector128Int64WithTruncation(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtps_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ConvertToVector128UInt64(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_cvttps_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ConvertToVector128UInt64WithTruncation(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> ConvertToVector128Single(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepu64_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> ConvertToVector128Single(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_range_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> Range(Vector128<float> left, Vector128<float> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_reduce_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> Reduce(Vector128<float> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_range_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> Range(Vector128<double> left, Vector128<double> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_reduce_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> Reduce(Vector128<double> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm_fpclass_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> Classify(Vector128<double> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm_fpclass_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> Classify(Vector128<float> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm256_fpclass_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> Classify(Vector256<double> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm256_fpclass_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> Classify(Vector256<float> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_broadcast_i32x2", Header = "il2x_simd.h")]
			public static extern Vector128<int> BroadcastPairScalarToVector128(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "_mm_broadcast_i32x2", Header = "il2x_simd.h")]
			public static extern Vector128<uint> BroadcastPairScalarToVector128(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_broadcast_i32x2", Header = "il2x_simd.h")]
			public static extern Vector256<int> BroadcastPairScalarToVector256(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "_mm256_broadcast_f32x2", Header = "il2x_simd.h")]
			public static extern Vector256<float> BroadcastPairScalarToVector256(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm256_broadcast_i32x2", Header = "il2x_simd.h")]
			public static extern Vector256<uint> BroadcastPairScalarToVector256(Vector128<uint> value);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Avx512DQ, Is64Bit = true)]
		public new abstract class X64 : Avx512F.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
