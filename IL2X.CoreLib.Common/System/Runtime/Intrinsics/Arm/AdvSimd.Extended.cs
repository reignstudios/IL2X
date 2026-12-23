using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	// The methods of AdvSimd beyond the common operations on 128 bits of AdvSimd.cs: the forms on Vector64<T>, the forms
	// on the lowest element, the widening, narrowing, saturating and rounding forms, the shifts with their variants,
	// loads and stores. Each is the NEON function of arm_neon.h that the documentation of .NET names for the method, or
	// a macro of il2x_simd.h around it (il2x_<function>__<types>) where the managed signature differs from the function:
	// other vector types (a comparison returns a vector of the type it compares), the lowest element of a vector where
	// the function takes or returns a number, or another order of the parameters.
	public abstract unsafe partial class AdvSimd
	{
		[NativeExtern(NativeTarget.C, "il2x_vabs_s16__s16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Abs(Vector64<short> value);

		[NativeExtern(NativeTarget.C, "il2x_vabs_s32__s32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> Abs(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "il2x_vabs_s8__s8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> Abs(Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "vabs_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Abs(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vcagtq_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> AbsoluteCompareGreaterThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vcagt_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AbsoluteCompareGreaterThan(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vcageq_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> AbsoluteCompareGreaterThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vcage_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AbsoluteCompareGreaterThanOrEqual(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vcaltq_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> AbsoluteCompareLessThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vcalt_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AbsoluteCompareLessThan(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vcaleq_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> AbsoluteCompareLessThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vcale_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AbsoluteCompareLessThanOrEqual(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vabd_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> AbsoluteDifference(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vabd_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AbsoluteDifference(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vabd_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> AbsoluteDifference(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vabd_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> AbsoluteDifference(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vabd_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AbsoluteDifference(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vabd_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AbsoluteDifference(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vabd_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> AbsoluteDifference(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vabaq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> AbsoluteDifferenceAdd(Vector128<byte> addend, Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vabaq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> AbsoluteDifferenceAdd(Vector128<short> addend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vabaq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> AbsoluteDifferenceAdd(Vector128<int> addend, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vabaq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> AbsoluteDifferenceAdd(Vector128<sbyte> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vabaq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteDifferenceAdd(Vector128<ushort> addend, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vabaq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AbsoluteDifferenceAdd(Vector128<uint> addend, Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vaba_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> AbsoluteDifferenceAdd(Vector64<byte> addend, Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vaba_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> AbsoluteDifferenceAdd(Vector64<short> addend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vaba_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> AbsoluteDifferenceAdd(Vector64<int> addend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vaba_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> AbsoluteDifferenceAdd(Vector64<sbyte> addend, Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vaba_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AbsoluteDifferenceAdd(Vector64<ushort> addend, Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vaba_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> AbsoluteDifferenceAdd(Vector64<uint> addend, Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vabdl_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteDifferenceWideningLower(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vabdl_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AbsoluteDifferenceWideningLower(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vabdl_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AbsoluteDifferenceWideningLower(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vabdl_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteDifferenceWideningLower(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vabdl_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AbsoluteDifferenceWideningLower(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vabdl_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AbsoluteDifferenceWideningLower(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vabal_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> AbsoluteDifferenceWideningLowerAndAdd(Vector128<short> addend, Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vabal_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> AbsoluteDifferenceWideningLowerAndAdd(Vector128<int> addend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vabal_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> AbsoluteDifferenceWideningLowerAndAdd(Vector128<long> addend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vabal_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteDifferenceWideningLowerAndAdd(Vector128<ushort> addend, Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vabal_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AbsoluteDifferenceWideningLowerAndAdd(Vector128<uint> addend, Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vabal_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AbsoluteDifferenceWideningLowerAndAdd(Vector128<ulong> addend, Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vabdl_high_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteDifferenceWideningUpper(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vabdl_high_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AbsoluteDifferenceWideningUpper(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vabdl_high_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AbsoluteDifferenceWideningUpper(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vabdl_high_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteDifferenceWideningUpper(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vabdl_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AbsoluteDifferenceWideningUpper(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vabdl_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AbsoluteDifferenceWideningUpper(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vabal_high_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> AbsoluteDifferenceWideningUpperAndAdd(Vector128<short> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vabal_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> AbsoluteDifferenceWideningUpperAndAdd(Vector128<int> addend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vabal_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> AbsoluteDifferenceWideningUpperAndAdd(Vector128<long> addend, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vabal_high_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AbsoluteDifferenceWideningUpperAndAdd(Vector128<ushort> addend, Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vabal_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AbsoluteDifferenceWideningUpperAndAdd(Vector128<uint> addend, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vabal_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AbsoluteDifferenceWideningUpperAndAdd(Vector128<ulong> addend, Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vqabsq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> AbsSaturate(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vqabsq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> AbsSaturate(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vqabsq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> AbsSaturate(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "vqabs_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> AbsSaturate(Vector64<short> value);

		[NativeExtern(NativeTarget.C, "vqabs_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> AbsSaturate(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "vqabs_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> AbsSaturate(Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "vabs_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> AbsScalar(Vector64<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vabs_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AbsScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vadd_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> Add(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vadd_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> Add(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vadd_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> Add(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vadd_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> Add(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vadd_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Add(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vadd_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Add(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vadd_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> Add(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vaddhn_s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> AddHighNarrowingLower(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vaddhn_s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> AddHighNarrowingLower(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vaddhn_s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> AddHighNarrowingLower(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vaddhn_u16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> AddHighNarrowingLower(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vaddhn_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AddHighNarrowingLower(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vaddhn_u64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> AddHighNarrowingLower(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vaddhn_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> AddHighNarrowingUpper(Vector64<byte> lower, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vaddhn_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> AddHighNarrowingUpper(Vector64<short> lower, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vaddhn_high_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> AddHighNarrowingUpper(Vector64<int> lower, Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vaddhn_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> AddHighNarrowingUpper(Vector64<sbyte> lower, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vaddhn_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AddHighNarrowingUpper(Vector64<ushort> lower, Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vaddhn_high_u64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AddHighNarrowingUpper(Vector64<uint> lower, Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vpadd_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> AddPairwise(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vpadd_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> AddPairwise(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vpadd_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> AddPairwise(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vpadd_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> AddPairwise(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vpadd_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AddPairwise(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vpadd_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AddPairwise(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vpadd_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> AddPairwise(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vpaddlq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AddPairwiseWidening(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "vpaddlq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> AddPairwiseWidening(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vpaddlq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> AddPairwiseWidening(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vpaddlq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> AddPairwiseWidening(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "vpaddlq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AddPairwiseWidening(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "vpaddlq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AddPairwiseWidening(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "vpaddl_u8", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AddPairwiseWidening(Vector64<byte> value);

		[NativeExtern(NativeTarget.C, "vpaddl_s16", Header = "il2x_simd.h")]
		public static extern Vector64<int> AddPairwiseWidening(Vector64<short> value);

		[NativeExtern(NativeTarget.C, "vpaddl_s8", Header = "il2x_simd.h")]
		public static extern Vector64<short> AddPairwiseWidening(Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "vpaddl_u16", Header = "il2x_simd.h")]
		public static extern Vector64<uint> AddPairwiseWidening(Vector64<ushort> value);

		[NativeExtern(NativeTarget.C, "vpadalq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> AddPairwiseWideningAndAdd(Vector128<short> addend, Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "vpadalq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> AddPairwiseWideningAndAdd(Vector128<int> addend, Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vpadalq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> AddPairwiseWideningAndAdd(Vector128<long> addend, Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vpadalq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AddPairwiseWideningAndAdd(Vector128<ushort> addend, Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "vpadalq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AddPairwiseWideningAndAdd(Vector128<uint> addend, Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "vpadalq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AddPairwiseWideningAndAdd(Vector128<ulong> addend, Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "vpadal_s8", Header = "il2x_simd.h")]
		public static extern Vector64<short> AddPairwiseWideningAndAdd(Vector64<short> addend, Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "vpadal_s16", Header = "il2x_simd.h")]
		public static extern Vector64<int> AddPairwiseWideningAndAdd(Vector64<int> addend, Vector64<short> value);

		[NativeExtern(NativeTarget.C, "vpadal_u8", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AddPairwiseWideningAndAdd(Vector64<ushort> addend, Vector64<byte> value);

		[NativeExtern(NativeTarget.C, "vpadal_u16", Header = "il2x_simd.h")]
		public static extern Vector64<uint> AddPairwiseWideningAndAdd(Vector64<uint> addend, Vector64<ushort> value);

		[NativeExtern(NativeTarget.C, "vpadal_s32", Header = "il2x_simd.h")]
		public static extern Vector64<long> AddPairwiseWideningAndAddScalar(Vector64<long> addend, Vector64<int> value);

		[NativeExtern(NativeTarget.C, "vpadal_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> AddPairwiseWideningAndAddScalar(Vector64<ulong> addend, Vector64<uint> value);

		[NativeExtern(NativeTarget.C, "vpaddl_s32", Header = "il2x_simd.h")]
		public static extern Vector64<long> AddPairwiseWideningScalar(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "vpaddl_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> AddPairwiseWideningScalar(Vector64<uint> value);

		[NativeExtern(NativeTarget.C, "vraddhn_s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> AddRoundedHighNarrowingLower(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vraddhn_s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> AddRoundedHighNarrowingLower(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vraddhn_s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> AddRoundedHighNarrowingLower(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vraddhn_u16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> AddRoundedHighNarrowingLower(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vraddhn_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AddRoundedHighNarrowingLower(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vraddhn_u64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> AddRoundedHighNarrowingLower(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vraddhn_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> AddRoundedHighNarrowingUpper(Vector64<byte> lower, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vraddhn_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> AddRoundedHighNarrowingUpper(Vector64<short> lower, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vraddhn_high_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> AddRoundedHighNarrowingUpper(Vector64<int> lower, Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vraddhn_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> AddRoundedHighNarrowingUpper(Vector64<sbyte> lower, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vraddhn_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AddRoundedHighNarrowingUpper(Vector64<ushort> lower, Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vraddhn_high_u64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AddRoundedHighNarrowingUpper(Vector64<uint> lower, Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vqadd_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> AddSaturate(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vqadd_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> AddSaturate(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vqadd_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> AddSaturate(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqadd_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> AddSaturate(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vqadd_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> AddSaturate(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vqadd_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> AddSaturate(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vqadd_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> AddSaturateScalar(Vector64<long> left, Vector64<long> right);

		[NativeExtern(NativeTarget.C, "vqadd_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> AddSaturateScalar(Vector64<ulong> left, Vector64<ulong> right);

		[NativeExtern(NativeTarget.C, "vadd_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> AddScalar(Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "vadd_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> AddScalar(Vector64<long> left, Vector64<long> right);

		[NativeExtern(NativeTarget.C, "il2x_vadd_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> AddScalar(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vadd_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> AddScalar(Vector64<ulong> left, Vector64<ulong> right);

		[NativeExtern(NativeTarget.C, "vaddw_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> AddWideningLower(Vector128<short> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vaddw_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> AddWideningLower(Vector128<int> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vaddw_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> AddWideningLower(Vector128<long> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vaddw_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AddWideningLower(Vector128<ushort> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vaddw_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AddWideningLower(Vector128<uint> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vaddw_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AddWideningLower(Vector128<ulong> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vaddl_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AddWideningLower(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vaddl_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> AddWideningLower(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vaddl_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> AddWideningLower(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vaddl_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> AddWideningLower(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vaddl_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AddWideningLower(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vaddl_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AddWideningLower(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vaddl_high_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AddWideningUpper(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vaddl_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> AddWideningUpper(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vaddw_high_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> AddWideningUpper(Vector128<short> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vaddw_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> AddWideningUpper(Vector128<int> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vaddl_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> AddWideningUpper(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vaddw_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> AddWideningUpper(Vector128<long> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vaddl_high_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> AddWideningUpper(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vaddw_high_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AddWideningUpper(Vector128<ushort> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vaddl_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AddWideningUpper(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vaddw_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AddWideningUpper(Vector128<uint> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vaddl_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AddWideningUpper(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vaddw_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AddWideningUpper(Vector128<ulong> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vand_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> And(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vand_u64__f64_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> And(Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "vand_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> And(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vand_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> And(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vand_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> And(Vector64<long> left, Vector64<long> right);

		[NativeExtern(NativeTarget.C, "vand_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> And(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vand_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> And(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vand_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> And(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vand_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> And(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vand_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> And(Vector64<ulong> left, Vector64<ulong> right);

		[NativeExtern(NativeTarget.C, "vbic_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> BitwiseClear(Vector64<byte> value, Vector64<byte> mask);

		[NativeExtern(NativeTarget.C, "il2x_vbic_u64__f64_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> BitwiseClear(Vector64<double> value, Vector64<double> mask);

		[NativeExtern(NativeTarget.C, "vbic_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> BitwiseClear(Vector64<short> value, Vector64<short> mask);

		[NativeExtern(NativeTarget.C, "vbic_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> BitwiseClear(Vector64<int> value, Vector64<int> mask);

		[NativeExtern(NativeTarget.C, "vbic_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> BitwiseClear(Vector64<long> value, Vector64<long> mask);

		[NativeExtern(NativeTarget.C, "vbic_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> BitwiseClear(Vector64<sbyte> value, Vector64<sbyte> mask);

		[NativeExtern(NativeTarget.C, "il2x_vbic_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> BitwiseClear(Vector64<float> value, Vector64<float> mask);

		[NativeExtern(NativeTarget.C, "vbic_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> BitwiseClear(Vector64<ushort> value, Vector64<ushort> mask);

		[NativeExtern(NativeTarget.C, "vbic_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> BitwiseClear(Vector64<uint> value, Vector64<uint> mask);

		[NativeExtern(NativeTarget.C, "vbic_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> BitwiseClear(Vector64<ulong> value, Vector64<ulong> mask);

		[NativeExtern(NativeTarget.C, "vbsl_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> BitwiseSelect(Vector64<byte> select, Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vbsl_f64__f64_f64_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> BitwiseSelect(Vector64<double> select, Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "il2x_vbsl_s16__s16_s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> BitwiseSelect(Vector64<short> select, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vbsl_s32__s32_s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> BitwiseSelect(Vector64<int> select, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vbsl_s64__s64_s64_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> BitwiseSelect(Vector64<long> select, Vector64<long> left, Vector64<long> right);

		[NativeExtern(NativeTarget.C, "il2x_vbsl_s8__s8_s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> BitwiseSelect(Vector64<sbyte> select, Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vbsl_f32__f32_f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> BitwiseSelect(Vector64<float> select, Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vbsl_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> BitwiseSelect(Vector64<ushort> select, Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vbsl_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> BitwiseSelect(Vector64<uint> select, Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vbsl_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> BitwiseSelect(Vector64<ulong> select, Vector64<ulong> left, Vector64<ulong> right);

		[NativeExtern(NativeTarget.C, "vrndp_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Ceiling(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrndp_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> CeilingScalar(Vector64<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vrndp_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> CeilingScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vceq_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> CompareEqual(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vceq_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> CompareEqual(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vceq_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> CompareEqual(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vceq_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> CompareEqual(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vceq_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> CompareEqual(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vceq_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> CompareEqual(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vceq_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> CompareEqual(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vcgt_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> CompareGreaterThan(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgt_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> CompareGreaterThan(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgt_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> CompareGreaterThan(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgt_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> CompareGreaterThan(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vcgt_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> CompareGreaterThan(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vcgt_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> CompareGreaterThan(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vcgt_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> CompareGreaterThan(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vcge_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> CompareGreaterThanOrEqual(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vcge_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> CompareGreaterThanOrEqual(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vcge_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> CompareGreaterThanOrEqual(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vcge_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> CompareGreaterThanOrEqual(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vcge_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> CompareGreaterThanOrEqual(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vcge_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> CompareGreaterThanOrEqual(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vcge_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> CompareGreaterThanOrEqual(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vclt_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> CompareLessThan(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vclt_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> CompareLessThan(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vclt_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> CompareLessThan(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vclt_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> CompareLessThan(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vclt_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> CompareLessThan(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vclt_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> CompareLessThan(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vclt_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> CompareLessThan(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vcle_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> CompareLessThanOrEqual(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vcle_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> CompareLessThanOrEqual(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vcle_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> CompareLessThanOrEqual(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vcle_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> CompareLessThanOrEqual(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vcle_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> CompareLessThanOrEqual(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vcle_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> CompareLessThanOrEqual(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vcle_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> CompareLessThanOrEqual(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vtstq_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> CompareTest(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "vtst_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> CompareTest(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vtst_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> CompareTest(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vtst_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> CompareTest(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vtst_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> CompareTest(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vtst_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> CompareTest(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vtst_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> CompareTest(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vtst_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> CompareTest(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vcvta_s32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ConvertToInt32RoundAwayFromZero(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvtas_s32_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ConvertToInt32RoundAwayFromZeroScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vcvtn_s32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ConvertToInt32RoundToEven(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvtns_s32_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ConvertToInt32RoundToEvenScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vcvtm_s32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ConvertToInt32RoundToNegativeInfinity(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvtms_s32_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ConvertToInt32RoundToNegativeInfinityScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vcvtp_s32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ConvertToInt32RoundToPositiveInfinity(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvtps_s32_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ConvertToInt32RoundToPositiveInfinityScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vcvt_s32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ConvertToInt32RoundToZero(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvts_s32_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ConvertToInt32RoundToZeroScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vcvt_f32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<float> ConvertToSingle(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "vcvt_f32_u32", Header = "il2x_simd.h")]
		public static extern Vector64<float> ConvertToSingle(Vector64<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvts_f32_s32__s32", Header = "il2x_simd.h")]
		public static extern Vector64<float> ConvertToSingleScalar(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvts_f32_u32__u32", Header = "il2x_simd.h")]
		public static extern Vector64<float> ConvertToSingleScalar(Vector64<uint> value);

		[NativeExtern(NativeTarget.C, "vcvtaq_u32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ConvertToUInt32RoundAwayFromZero(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vcvta_u32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ConvertToUInt32RoundAwayFromZero(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvtas_u32_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ConvertToUInt32RoundAwayFromZeroScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vcvtnq_u32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ConvertToUInt32RoundToEven(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vcvtn_u32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ConvertToUInt32RoundToEven(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvtns_u32_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ConvertToUInt32RoundToEvenScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vcvtmq_u32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ConvertToUInt32RoundToNegativeInfinity(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vcvtm_u32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ConvertToUInt32RoundToNegativeInfinity(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvtms_u32_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ConvertToUInt32RoundToNegativeInfinityScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vcvtpq_u32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ConvertToUInt32RoundToPositiveInfinity(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "vcvtp_u32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ConvertToUInt32RoundToPositiveInfinity(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvtps_u32_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ConvertToUInt32RoundToPositiveInfinityScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vcvt_u32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ConvertToUInt32RoundToZero(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "il2x_vcvts_u32_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ConvertToUInt32RoundToZeroScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vdiv_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> DivideScalar(Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "il2x_vdiv_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> DivideScalar(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vdupq_laneq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> DuplicateSelectedScalarToVector128(Vector128<byte> value, [ConstantExpected(Max = (byte)15)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> DuplicateSelectedScalarToVector128(Vector128<short> value, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> DuplicateSelectedScalarToVector128(Vector128<int> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_laneq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> DuplicateSelectedScalarToVector128(Vector128<sbyte> value, [ConstantExpected(Max = (byte)15)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_laneq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> DuplicateSelectedScalarToVector128(Vector128<float> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> DuplicateSelectedScalarToVector128(Vector128<ushort> value, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> DuplicateSelectedScalarToVector128(Vector128<uint> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_lane_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> DuplicateSelectedScalarToVector128(Vector64<byte> value, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> DuplicateSelectedScalarToVector128(Vector64<short> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> DuplicateSelectedScalarToVector128(Vector64<int> value, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_lane_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> DuplicateSelectedScalarToVector128(Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_lane_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> DuplicateSelectedScalarToVector128(Vector64<float> value, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> DuplicateSelectedScalarToVector128(Vector64<ushort> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vdupq_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> DuplicateSelectedScalarToVector128(Vector64<uint> value, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_laneq_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> DuplicateSelectedScalarToVector64(Vector128<byte> value, [ConstantExpected(Max = (byte)15)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> DuplicateSelectedScalarToVector64(Vector128<short> value, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> DuplicateSelectedScalarToVector64(Vector128<int> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_laneq_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> DuplicateSelectedScalarToVector64(Vector128<sbyte> value, [ConstantExpected(Max = (byte)15)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_laneq_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> DuplicateSelectedScalarToVector64(Vector128<float> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> DuplicateSelectedScalarToVector64(Vector128<ushort> value, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> DuplicateSelectedScalarToVector64(Vector128<uint> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_lane_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> DuplicateSelectedScalarToVector64(Vector64<byte> value, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> DuplicateSelectedScalarToVector64(Vector64<short> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> DuplicateSelectedScalarToVector64(Vector64<int> value, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_lane_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> DuplicateSelectedScalarToVector64(Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_lane_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> DuplicateSelectedScalarToVector64(Vector64<float> value, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> DuplicateSelectedScalarToVector64(Vector64<ushort> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> DuplicateSelectedScalarToVector64(Vector64<uint> value, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vdup_n_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> DuplicateToVector64(byte value);

		[NativeExtern(NativeTarget.C, "vdup_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> DuplicateToVector64(short value);

		[NativeExtern(NativeTarget.C, "vdup_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> DuplicateToVector64(int value);

		[NativeExtern(NativeTarget.C, "vdup_n_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> DuplicateToVector64(sbyte value);

		[NativeExtern(NativeTarget.C, "vdup_n_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> DuplicateToVector64(float value);

		[NativeExtern(NativeTarget.C, "vdup_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> DuplicateToVector64(ushort value);

		[NativeExtern(NativeTarget.C, "vdup_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> DuplicateToVector64(uint value);

		[NativeExtern(NativeTarget.C, "vget_lane_u8", Header = "il2x_simd.h")]
		public static extern byte Extract(Vector64<byte> vector, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vget_lane_s16", Header = "il2x_simd.h")]
		public static extern short Extract(Vector64<short> vector, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vget_lane_s32", Header = "il2x_simd.h")]
		public static extern int Extract(Vector64<int> vector, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vget_lane_s8", Header = "il2x_simd.h")]
		public static extern sbyte Extract(Vector64<sbyte> vector, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vget_lane_f32", Header = "il2x_simd.h")]
		public static extern float Extract(Vector64<float> vector, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vget_lane_u16", Header = "il2x_simd.h")]
		public static extern ushort Extract(Vector64<ushort> vector, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vget_lane_u32", Header = "il2x_simd.h")]
		public static extern uint Extract(Vector64<uint> vector, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vmovn_s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ExtractNarrowingLower(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vmovn_s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> ExtractNarrowingLower(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vmovn_s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> ExtractNarrowingLower(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "vmovn_u16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ExtractNarrowingLower(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "vmovn_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ExtractNarrowingLower(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "vmovn_u64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ExtractNarrowingLower(Vector128<ulong> value);

		[NativeExtern(NativeTarget.C, "vqmovn_s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ExtractNarrowingSaturateLower(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vqmovn_s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> ExtractNarrowingSaturateLower(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vqmovn_s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> ExtractNarrowingSaturateLower(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "vqmovn_u16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ExtractNarrowingSaturateLower(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "vqmovn_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ExtractNarrowingSaturateLower(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "vqmovn_u64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ExtractNarrowingSaturateLower(Vector128<ulong> value);

		[NativeExtern(NativeTarget.C, "vqmovun_s16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ExtractNarrowingSaturateUnsignedLower(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vqmovun_s32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ExtractNarrowingSaturateUnsignedLower(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vqmovun_s64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ExtractNarrowingSaturateUnsignedLower(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "vqmovun_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ExtractNarrowingSaturateUnsignedUpper(Vector64<byte> lower, Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vqmovun_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ExtractNarrowingSaturateUnsignedUpper(Vector64<ushort> lower, Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vqmovun_high_s64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ExtractNarrowingSaturateUnsignedUpper(Vector64<uint> lower, Vector128<long> value);

		[NativeExtern(NativeTarget.C, "vqmovn_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ExtractNarrowingSaturateUpper(Vector64<byte> lower, Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "vqmovn_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> ExtractNarrowingSaturateUpper(Vector64<short> lower, Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vqmovn_high_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> ExtractNarrowingSaturateUpper(Vector64<int> lower, Vector128<long> value);

		[NativeExtern(NativeTarget.C, "vqmovn_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ExtractNarrowingSaturateUpper(Vector64<sbyte> lower, Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vqmovn_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ExtractNarrowingSaturateUpper(Vector64<ushort> lower, Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "vqmovn_high_u64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ExtractNarrowingSaturateUpper(Vector64<uint> lower, Vector128<ulong> value);

		[NativeExtern(NativeTarget.C, "vmovn_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ExtractNarrowingUpper(Vector64<byte> lower, Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "vmovn_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> ExtractNarrowingUpper(Vector64<short> lower, Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vmovn_high_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> ExtractNarrowingUpper(Vector64<int> lower, Vector128<long> value);

		[NativeExtern(NativeTarget.C, "vmovn_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ExtractNarrowingUpper(Vector64<sbyte> lower, Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vmovn_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ExtractNarrowingUpper(Vector64<ushort> lower, Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "vmovn_high_u64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ExtractNarrowingUpper(Vector64<uint> lower, Vector128<ulong> value);

		[NativeExtern(NativeTarget.C, "vext_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ExtractVector64(Vector64<byte> upper, Vector64<byte> lower, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vext_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ExtractVector64(Vector64<short> upper, Vector64<short> lower, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vext_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ExtractVector64(Vector64<int> upper, Vector64<int> lower, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vext_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ExtractVector64(Vector64<sbyte> upper, Vector64<sbyte> lower, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vext_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> ExtractVector64(Vector64<float> upper, Vector64<float> lower, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vext_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ExtractVector64(Vector64<ushort> upper, Vector64<ushort> lower, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vext_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ExtractVector64(Vector64<uint> upper, Vector64<uint> lower, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vrndm_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Floor(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrndm_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> FloorScalar(Vector64<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vrndm_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> FloorScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vhaddq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> FusedAddHalving(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vhaddq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> FusedAddHalving(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vhaddq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> FusedAddHalving(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vhaddq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> FusedAddHalving(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vhaddq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> FusedAddHalving(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vhaddq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> FusedAddHalving(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vhadd_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> FusedAddHalving(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vhadd_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> FusedAddHalving(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vhadd_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> FusedAddHalving(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vhadd_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> FusedAddHalving(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vhadd_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> FusedAddHalving(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vhadd_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> FusedAddHalving(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vrhaddq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> FusedAddRoundedHalving(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vrhaddq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> FusedAddRoundedHalving(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vrhaddq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> FusedAddRoundedHalving(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vrhaddq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> FusedAddRoundedHalving(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vrhaddq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> FusedAddRoundedHalving(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vrhaddq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> FusedAddRoundedHalving(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vrhadd_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> FusedAddRoundedHalving(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vrhadd_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> FusedAddRoundedHalving(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vrhadd_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> FusedAddRoundedHalving(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vrhadd_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> FusedAddRoundedHalving(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vrhadd_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> FusedAddRoundedHalving(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vrhadd_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> FusedAddRoundedHalving(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vfma_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> FusedMultiplyAdd(Vector64<float> addend, Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vfnma_f64__f64_f64_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> FusedMultiplyAddNegatedScalar(Vector64<double> addend, Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "il2x_vfnmas_f32__f32_f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> FusedMultiplyAddNegatedScalar(Vector64<float> addend, Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vfma_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> FusedMultiplyAddScalar(Vector64<double> addend, Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "il2x_vfma_f32__f32_f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> FusedMultiplyAddScalar(Vector64<float> addend, Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vfms_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> FusedMultiplySubtract(Vector64<float> minuend, Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vfnms_f64__f64_f64_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> FusedMultiplySubtractNegatedScalar(Vector64<double> minuend, Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "il2x_vfnmss_f32__f32_f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> FusedMultiplySubtractNegatedScalar(Vector64<float> minuend, Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vfms_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> FusedMultiplySubtractScalar(Vector64<double> minuend, Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "il2x_vfms_f32__f32_f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> FusedMultiplySubtractScalar(Vector64<float> minuend, Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vhsubq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> FusedSubtractHalving(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vhsubq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> FusedSubtractHalving(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vhsubq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> FusedSubtractHalving(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vhsubq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> FusedSubtractHalving(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vhsubq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> FusedSubtractHalving(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vhsubq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> FusedSubtractHalving(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vhsub_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> FusedSubtractHalving(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vhsub_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> FusedSubtractHalving(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vhsub_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> FusedSubtractHalving(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vhsub_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> FusedSubtractHalving(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vhsub_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> FusedSubtractHalving(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vhsub_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> FusedSubtractHalving(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vset_lane_u8__u8_n", Header = "il2x_simd.h")]
		public static extern Vector64<byte> Insert(Vector64<byte> vector, [ConstantExpected(Max = (byte)7)] byte index, byte data);

		[NativeExtern(NativeTarget.C, "il2x_vset_lane_s16__s16_n", Header = "il2x_simd.h")]
		public static extern Vector64<short> Insert(Vector64<short> vector, [ConstantExpected(Max = (byte)3)] byte index, short data);

		[NativeExtern(NativeTarget.C, "il2x_vset_lane_s32__s32_n", Header = "il2x_simd.h")]
		public static extern Vector64<int> Insert(Vector64<int> vector, [ConstantExpected(Max = (byte)1)] byte index, int data);

		[NativeExtern(NativeTarget.C, "il2x_vset_lane_s8__s8_n", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> Insert(Vector64<sbyte> vector, [ConstantExpected(Max = (byte)7)] byte index, sbyte data);

		[NativeExtern(NativeTarget.C, "il2x_vset_lane_f32__f32_n", Header = "il2x_simd.h")]
		public static extern Vector64<float> Insert(Vector64<float> vector, [ConstantExpected(Max = (byte)1)] byte index, float data);

		[NativeExtern(NativeTarget.C, "il2x_vset_lane_u16__u16_n", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Insert(Vector64<ushort> vector, [ConstantExpected(Max = (byte)3)] byte index, ushort data);

		[NativeExtern(NativeTarget.C, "il2x_vset_lane_u32__u32_n", Header = "il2x_simd.h")]
		public static extern Vector64<uint> Insert(Vector64<uint> vector, [ConstantExpected(Max = (byte)1)] byte index, uint data);

		[NativeExtern(NativeTarget.C, "il2x_vcopyq_lane_f64__f64_f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> InsertScalar(Vector128<double> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector64<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vcopyq_lane_s64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> InsertScalar(Vector128<long> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector64<long> value);

		[NativeExtern(NativeTarget.C, "il2x_vcopyq_lane_u64__u64_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> InsertScalar(Vector128<ulong> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector64<ulong> value);

		[NativeExtern(NativeTarget.C, "vcls_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> LeadingSignCount(Vector64<short> value);

		[NativeExtern(NativeTarget.C, "vcls_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> LeadingSignCount(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "vcls_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> LeadingSignCount(Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "vclz_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> LeadingZeroCount(Vector64<byte> value);

		[NativeExtern(NativeTarget.C, "vclz_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> LeadingZeroCount(Vector64<short> value);

		[NativeExtern(NativeTarget.C, "vclz_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> LeadingZeroCount(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "vclz_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> LeadingZeroCount(Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "vclz_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> LeadingZeroCount(Vector64<ushort> value);

		[NativeExtern(NativeTarget.C, "vclz_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> LeadingZeroCount(Vector64<uint> value);

		public static (Vector64<byte> Value1, Vector64<byte> Value2) Load2xVector64(byte* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 8));
		}

		public static (Vector64<short> Value1, Vector64<short> Value2) Load2xVector64(short* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 4));
		}

		public static (Vector64<int> Value1, Vector64<int> Value2) Load2xVector64(int* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2));
		}

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2) Load2xVector64(sbyte* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 8));
		}

		public static (Vector64<float> Value1, Vector64<float> Value2) Load2xVector64(float* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2));
		}

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2) Load2xVector64(ushort* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 4));
		}

		public static (Vector64<uint> Value1, Vector64<uint> Value2) Load2xVector64(uint* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2));
		}

		[NativeExtern(NativeTarget.C, "il2x_vld2_u8", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip2(byte* address, Vector64<byte>* value1, Vector64<byte>* value2);

		public static (Vector64<byte> Value1, Vector64<byte> Value2) Load2xVector64AndUnzip(byte* address)
		{
			Vector64<byte> value1, value2;
			LoadAndUnzip2(address, &value1, &value2);
			return (value1, value2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld2_s16", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip2(short* address, Vector64<short>* value1, Vector64<short>* value2);

		public static (Vector64<short> Value1, Vector64<short> Value2) Load2xVector64AndUnzip(short* address)
		{
			Vector64<short> value1, value2;
			LoadAndUnzip2(address, &value1, &value2);
			return (value1, value2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld2_s32", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip2(int* address, Vector64<int>* value1, Vector64<int>* value2);

		public static (Vector64<int> Value1, Vector64<int> Value2) Load2xVector64AndUnzip(int* address)
		{
			Vector64<int> value1, value2;
			LoadAndUnzip2(address, &value1, &value2);
			return (value1, value2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld2_s8", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip2(sbyte* address, Vector64<sbyte>* value1, Vector64<sbyte>* value2);

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2) Load2xVector64AndUnzip(sbyte* address)
		{
			Vector64<sbyte> value1, value2;
			LoadAndUnzip2(address, &value1, &value2);
			return (value1, value2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld2_f32", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip2(float* address, Vector64<float>* value1, Vector64<float>* value2);

		public static (Vector64<float> Value1, Vector64<float> Value2) Load2xVector64AndUnzip(float* address)
		{
			Vector64<float> value1, value2;
			LoadAndUnzip2(address, &value1, &value2);
			return (value1, value2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld2_u16", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip2(ushort* address, Vector64<ushort>* value1, Vector64<ushort>* value2);

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2) Load2xVector64AndUnzip(ushort* address)
		{
			Vector64<ushort> value1, value2;
			LoadAndUnzip2(address, &value1, &value2);
			return (value1, value2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld2_u32", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip2(uint* address, Vector64<uint>* value1, Vector64<uint>* value2);

		public static (Vector64<uint> Value1, Vector64<uint> Value2) Load2xVector64AndUnzip(uint* address)
		{
			Vector64<uint> value1, value2;
			LoadAndUnzip2(address, &value1, &value2);
			return (value1, value2);
		}

		public static (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3) Load3xVector64(byte* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 8), AdvSimd.LoadVector64(address + 16));
		}

		public static (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3) Load3xVector64(short* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 4), AdvSimd.LoadVector64(address + 8));
		}

		public static (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3) Load3xVector64(int* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2), AdvSimd.LoadVector64(address + 4));
		}

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3) Load3xVector64(sbyte* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 8), AdvSimd.LoadVector64(address + 16));
		}

		public static (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3) Load3xVector64(float* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2), AdvSimd.LoadVector64(address + 4));
		}

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3) Load3xVector64(ushort* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 4), AdvSimd.LoadVector64(address + 8));
		}

		public static (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3) Load3xVector64(uint* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2), AdvSimd.LoadVector64(address + 4));
		}

		[NativeExtern(NativeTarget.C, "il2x_vld3_u8", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip3(byte* address, Vector64<byte>* value1, Vector64<byte>* value2, Vector64<byte>* value3);

		public static (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3) Load3xVector64AndUnzip(byte* address)
		{
			Vector64<byte> value1, value2, value3;
			LoadAndUnzip3(address, &value1, &value2, &value3);
			return (value1, value2, value3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld3_s16", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip3(short* address, Vector64<short>* value1, Vector64<short>* value2, Vector64<short>* value3);

		public static (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3) Load3xVector64AndUnzip(short* address)
		{
			Vector64<short> value1, value2, value3;
			LoadAndUnzip3(address, &value1, &value2, &value3);
			return (value1, value2, value3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld3_s32", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip3(int* address, Vector64<int>* value1, Vector64<int>* value2, Vector64<int>* value3);

		public static (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3) Load3xVector64AndUnzip(int* address)
		{
			Vector64<int> value1, value2, value3;
			LoadAndUnzip3(address, &value1, &value2, &value3);
			return (value1, value2, value3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld3_s8", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip3(sbyte* address, Vector64<sbyte>* value1, Vector64<sbyte>* value2, Vector64<sbyte>* value3);

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3) Load3xVector64AndUnzip(sbyte* address)
		{
			Vector64<sbyte> value1, value2, value3;
			LoadAndUnzip3(address, &value1, &value2, &value3);
			return (value1, value2, value3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld3_f32", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip3(float* address, Vector64<float>* value1, Vector64<float>* value2, Vector64<float>* value3);

		public static (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3) Load3xVector64AndUnzip(float* address)
		{
			Vector64<float> value1, value2, value3;
			LoadAndUnzip3(address, &value1, &value2, &value3);
			return (value1, value2, value3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld3_u16", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip3(ushort* address, Vector64<ushort>* value1, Vector64<ushort>* value2, Vector64<ushort>* value3);

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3) Load3xVector64AndUnzip(ushort* address)
		{
			Vector64<ushort> value1, value2, value3;
			LoadAndUnzip3(address, &value1, &value2, &value3);
			return (value1, value2, value3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld3_u32", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip3(uint* address, Vector64<uint>* value1, Vector64<uint>* value2, Vector64<uint>* value3);

		public static (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3) Load3xVector64AndUnzip(uint* address)
		{
			Vector64<uint> value1, value2, value3;
			LoadAndUnzip3(address, &value1, &value2, &value3);
			return (value1, value2, value3);
		}

		public static (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3, Vector64<byte> Value4) Load4xVector64(byte* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 8), AdvSimd.LoadVector64(address + 16), AdvSimd.LoadVector64(address + 24));
		}

		public static (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3, Vector64<short> Value4) Load4xVector64(short* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 4), AdvSimd.LoadVector64(address + 8), AdvSimd.LoadVector64(address + 12));
		}

		public static (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3, Vector64<int> Value4) Load4xVector64(int* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2), AdvSimd.LoadVector64(address + 4), AdvSimd.LoadVector64(address + 6));
		}

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3, Vector64<sbyte> Value4) Load4xVector64(sbyte* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 8), AdvSimd.LoadVector64(address + 16), AdvSimd.LoadVector64(address + 24));
		}

		public static (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3, Vector64<float> Value4) Load4xVector64(float* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2), AdvSimd.LoadVector64(address + 4), AdvSimd.LoadVector64(address + 6));
		}

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3, Vector64<ushort> Value4) Load4xVector64(ushort* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 4), AdvSimd.LoadVector64(address + 8), AdvSimd.LoadVector64(address + 12));
		}

		public static (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3, Vector64<uint> Value4) Load4xVector64(uint* address)
		{
			return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2), AdvSimd.LoadVector64(address + 4), AdvSimd.LoadVector64(address + 6));
		}

		[NativeExtern(NativeTarget.C, "il2x_vld4_u8", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip4(byte* address, Vector64<byte>* value1, Vector64<byte>* value2, Vector64<byte>* value3, Vector64<byte>* value4);

		public static (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3, Vector64<byte> Value4) Load4xVector64AndUnzip(byte* address)
		{
			Vector64<byte> value1, value2, value3, value4;
			LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
			return (value1, value2, value3, value4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld4_s16", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip4(short* address, Vector64<short>* value1, Vector64<short>* value2, Vector64<short>* value3, Vector64<short>* value4);

		public static (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3, Vector64<short> Value4) Load4xVector64AndUnzip(short* address)
		{
			Vector64<short> value1, value2, value3, value4;
			LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
			return (value1, value2, value3, value4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld4_s32", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip4(int* address, Vector64<int>* value1, Vector64<int>* value2, Vector64<int>* value3, Vector64<int>* value4);

		public static (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3, Vector64<int> Value4) Load4xVector64AndUnzip(int* address)
		{
			Vector64<int> value1, value2, value3, value4;
			LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
			return (value1, value2, value3, value4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld4_s8", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip4(sbyte* address, Vector64<sbyte>* value1, Vector64<sbyte>* value2, Vector64<sbyte>* value3, Vector64<sbyte>* value4);

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3, Vector64<sbyte> Value4) Load4xVector64AndUnzip(sbyte* address)
		{
			Vector64<sbyte> value1, value2, value3, value4;
			LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
			return (value1, value2, value3, value4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld4_f32", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip4(float* address, Vector64<float>* value1, Vector64<float>* value2, Vector64<float>* value3, Vector64<float>* value4);

		public static (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3, Vector64<float> Value4) Load4xVector64AndUnzip(float* address)
		{
			Vector64<float> value1, value2, value3, value4;
			LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
			return (value1, value2, value3, value4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld4_u16", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip4(ushort* address, Vector64<ushort>* value1, Vector64<ushort>* value2, Vector64<ushort>* value3, Vector64<ushort>* value4);

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3, Vector64<ushort> Value4) Load4xVector64AndUnzip(ushort* address)
		{
			Vector64<ushort> value1, value2, value3, value4;
			LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
			return (value1, value2, value3, value4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld4_u32", Header = "il2x_simd.h")]
		private static extern void LoadAndUnzip4(uint* address, Vector64<uint>* value1, Vector64<uint>* value2, Vector64<uint>* value3, Vector64<uint>* value4);

		public static (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3, Vector64<uint> Value4) Load4xVector64AndUnzip(uint* address)
		{
			Vector64<uint> value1, value2, value3, value4;
			LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
			return (value1, value2, value3, value4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vld1q_lane_u8__u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> LoadAndInsertScalar(Vector128<byte> value, [ConstantExpected(Max = (byte)15)] byte index, byte* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1q_lane_f64__f64", Header = "il2x_simd.h")]
		public static extern Vector128<double> LoadAndInsertScalar(Vector128<double> value, [ConstantExpected(Max = (byte)1)] byte index, double* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1q_lane_s16__s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> LoadAndInsertScalar(Vector128<short> value, [ConstantExpected(Max = (byte)7)] byte index, short* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1q_lane_s32__s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> LoadAndInsertScalar(Vector128<int> value, [ConstantExpected(Max = (byte)3)] byte index, int* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1q_lane_s64__s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> LoadAndInsertScalar(Vector128<long> value, [ConstantExpected(Max = (byte)1)] byte index, long* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1q_lane_s8__s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> LoadAndInsertScalar(Vector128<sbyte> value, [ConstantExpected(Max = (byte)15)] byte index, sbyte* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1q_lane_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> LoadAndInsertScalar(Vector128<float> value, [ConstantExpected(Max = (byte)3)] byte index, float* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1q_lane_u16__u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> LoadAndInsertScalar(Vector128<ushort> value, [ConstantExpected(Max = (byte)7)] byte index, ushort* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1q_lane_u32__u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> LoadAndInsertScalar(Vector128<uint> value, [ConstantExpected(Max = (byte)3)] byte index, uint* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1q_lane_u64__u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> LoadAndInsertScalar(Vector128<ulong> value, [ConstantExpected(Max = (byte)1)] byte index, ulong* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1_lane_u8__u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> LoadAndInsertScalar(Vector64<byte> value, [ConstantExpected(Max = (byte)7)] byte index, byte* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1_lane_s16__s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> LoadAndInsertScalar(Vector64<short> value, [ConstantExpected(Max = (byte)3)] byte index, short* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1_lane_s32__s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> LoadAndInsertScalar(Vector64<int> value, [ConstantExpected(Max = (byte)1)] byte index, int* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1_lane_s8__s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> LoadAndInsertScalar(Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte index, sbyte* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1_lane_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> LoadAndInsertScalar(Vector64<float> value, [ConstantExpected(Max = (byte)1)] byte index, float* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1_lane_u16__u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> LoadAndInsertScalar(Vector64<ushort> value, [ConstantExpected(Max = (byte)3)] byte index, ushort* address);

		[NativeExtern(NativeTarget.C, "il2x_vld1_lane_u32__u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> LoadAndInsertScalar(Vector64<uint> value, [ConstantExpected(Max = (byte)1)] byte index, uint* address);

		public static (Vector64<byte> Value1, Vector64<byte> Value2) LoadAndInsertScalar((Vector64<byte>, Vector64<byte>) values, [ConstantExpected(Max = (byte)7)] byte index, byte* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
		}

		public static (Vector64<short> Value1, Vector64<short> Value2) LoadAndInsertScalar((Vector64<short>, Vector64<short>) values, [ConstantExpected(Max = (byte)3)] byte index, short* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
		}

		public static (Vector64<int> Value1, Vector64<int> Value2) LoadAndInsertScalar((Vector64<int>, Vector64<int>) values, [ConstantExpected(Max = (byte)1)] byte index, int* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
		}

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2) LoadAndInsertScalar((Vector64<sbyte>, Vector64<sbyte>) values, [ConstantExpected(Max = (byte)7)] byte index, sbyte* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
		}

		public static (Vector64<float> Value1, Vector64<float> Value2) LoadAndInsertScalar((Vector64<float>, Vector64<float>) values, [ConstantExpected(Max = (byte)1)] byte index, float* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
		}

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2) LoadAndInsertScalar((Vector64<ushort>, Vector64<ushort>) values, [ConstantExpected(Max = (byte)3)] byte index, ushort* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
		}

		public static (Vector64<uint> Value1, Vector64<uint> Value2) LoadAndInsertScalar((Vector64<uint>, Vector64<uint>) values, [ConstantExpected(Max = (byte)1)] byte index, uint* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
		}

		public static (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3) LoadAndInsertScalar((Vector64<byte>, Vector64<byte>, Vector64<byte>) values, [ConstantExpected(Max = (byte)7)] byte index, byte* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
		}

		public static (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3) LoadAndInsertScalar((Vector64<short>, Vector64<short>, Vector64<short>) values, [ConstantExpected(Max = (byte)3)] byte index, short* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
		}

		public static (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3) LoadAndInsertScalar((Vector64<int>, Vector64<int>, Vector64<int>) values, [ConstantExpected(Max = (byte)1)] byte index, int* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
		}

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3) LoadAndInsertScalar((Vector64<sbyte>, Vector64<sbyte>, Vector64<sbyte>) values, [ConstantExpected(Max = (byte)7)] byte index, sbyte* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
		}

		public static (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3) LoadAndInsertScalar((Vector64<float>, Vector64<float>, Vector64<float>) values, [ConstantExpected(Max = (byte)1)] byte index, float* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
		}

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3) LoadAndInsertScalar((Vector64<ushort>, Vector64<ushort>, Vector64<ushort>) values, [ConstantExpected(Max = (byte)3)] byte index, ushort* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
		}

		public static (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3) LoadAndInsertScalar((Vector64<uint>, Vector64<uint>, Vector64<uint>) values, [ConstantExpected(Max = (byte)1)] byte index, uint* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
		}

		public static (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3, Vector64<byte> Value4) LoadAndInsertScalar((Vector64<byte>, Vector64<byte>, Vector64<byte>, Vector64<byte>) values, [ConstantExpected(Max = (byte)7)] byte index, byte* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
		}

		public static (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3, Vector64<short> Value4) LoadAndInsertScalar((Vector64<short>, Vector64<short>, Vector64<short>, Vector64<short>) values, [ConstantExpected(Max = (byte)3)] byte index, short* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
		}

		public static (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3, Vector64<int> Value4) LoadAndInsertScalar((Vector64<int>, Vector64<int>, Vector64<int>, Vector64<int>) values, [ConstantExpected(Max = (byte)1)] byte index, int* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
		}

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3, Vector64<sbyte> Value4) LoadAndInsertScalar((Vector64<sbyte>, Vector64<sbyte>, Vector64<sbyte>, Vector64<sbyte>) values, [ConstantExpected(Max = (byte)7)] byte index, sbyte* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
		}

		public static (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3, Vector64<float> Value4) LoadAndInsertScalar((Vector64<float>, Vector64<float>, Vector64<float>, Vector64<float>) values, [ConstantExpected(Max = (byte)1)] byte index, float* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
		}

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3, Vector64<ushort> Value4) LoadAndInsertScalar((Vector64<ushort>, Vector64<ushort>, Vector64<ushort>, Vector64<ushort>) values, [ConstantExpected(Max = (byte)3)] byte index, ushort* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
		}

		public static (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3, Vector64<uint> Value4) LoadAndInsertScalar((Vector64<uint>, Vector64<uint>, Vector64<uint>, Vector64<uint>) values, [ConstantExpected(Max = (byte)1)] byte index, uint* address)
		{
			return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
		}

		[NativeExtern(NativeTarget.C, "vld1q_dup_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> LoadAndReplicateToVector128(byte* address);

		[NativeExtern(NativeTarget.C, "vld1q_dup_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> LoadAndReplicateToVector128(short* address);

		[NativeExtern(NativeTarget.C, "vld1q_dup_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> LoadAndReplicateToVector128(int* address);

		[NativeExtern(NativeTarget.C, "vld1q_dup_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> LoadAndReplicateToVector128(sbyte* address);

		[NativeExtern(NativeTarget.C, "vld1q_dup_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> LoadAndReplicateToVector128(float* address);

		[NativeExtern(NativeTarget.C, "vld1q_dup_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> LoadAndReplicateToVector128(ushort* address);

		[NativeExtern(NativeTarget.C, "vld1q_dup_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> LoadAndReplicateToVector128(uint* address);

		[NativeExtern(NativeTarget.C, "vld1_dup_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> LoadAndReplicateToVector64(byte* address);

		[NativeExtern(NativeTarget.C, "vld1_dup_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> LoadAndReplicateToVector64(short* address);

		[NativeExtern(NativeTarget.C, "vld1_dup_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> LoadAndReplicateToVector64(int* address);

		[NativeExtern(NativeTarget.C, "vld1_dup_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> LoadAndReplicateToVector64(sbyte* address);

		[NativeExtern(NativeTarget.C, "vld1_dup_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> LoadAndReplicateToVector64(float* address);

		[NativeExtern(NativeTarget.C, "vld1_dup_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> LoadAndReplicateToVector64(ushort* address);

		[NativeExtern(NativeTarget.C, "vld1_dup_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> LoadAndReplicateToVector64(uint* address);

		public static (Vector64<byte> Value1, Vector64<byte> Value2) LoadAndReplicateToVector64x2(byte* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]));
		}

		public static (Vector64<short> Value1, Vector64<short> Value2) LoadAndReplicateToVector64x2(short* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]));
		}

		public static (Vector64<int> Value1, Vector64<int> Value2) LoadAndReplicateToVector64x2(int* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]));
		}

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2) LoadAndReplicateToVector64x2(sbyte* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]));
		}

		public static (Vector64<float> Value1, Vector64<float> Value2) LoadAndReplicateToVector64x2(float* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]));
		}

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2) LoadAndReplicateToVector64x2(ushort* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]));
		}

		public static (Vector64<uint> Value1, Vector64<uint> Value2) LoadAndReplicateToVector64x2(uint* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]));
		}

		public static (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3) LoadAndReplicateToVector64x3(byte* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]));
		}

		public static (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3) LoadAndReplicateToVector64x3(short* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]));
		}

		public static (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3) LoadAndReplicateToVector64x3(int* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]));
		}

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3) LoadAndReplicateToVector64x3(sbyte* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]));
		}

		public static (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3) LoadAndReplicateToVector64x3(float* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]));
		}

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3) LoadAndReplicateToVector64x3(ushort* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]));
		}

		public static (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3) LoadAndReplicateToVector64x3(uint* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]));
		}

		public static (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3, Vector64<byte> Value4) LoadAndReplicateToVector64x4(byte* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]), Vector64.Create(address[3]));
		}

		public static (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3, Vector64<short> Value4) LoadAndReplicateToVector64x4(short* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]), Vector64.Create(address[3]));
		}

		public static (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3, Vector64<int> Value4) LoadAndReplicateToVector64x4(int* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]), Vector64.Create(address[3]));
		}

		public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3, Vector64<sbyte> Value4) LoadAndReplicateToVector64x4(sbyte* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]), Vector64.Create(address[3]));
		}

		public static (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3, Vector64<float> Value4) LoadAndReplicateToVector64x4(float* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]), Vector64.Create(address[3]));
		}

		public static (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3, Vector64<ushort> Value4) LoadAndReplicateToVector64x4(ushort* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]), Vector64.Create(address[3]));
		}

		public static (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3, Vector64<uint> Value4) LoadAndReplicateToVector64x4(uint* address)
		{
			return (Vector64.Create(address[0]), Vector64.Create(address[1]), Vector64.Create(address[2]), Vector64.Create(address[3]));
		}

		[NativeExtern(NativeTarget.C, "vld1_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> LoadVector64(byte* address);

		[NativeExtern(NativeTarget.C, "vld1_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> LoadVector64(double* address);

		[NativeExtern(NativeTarget.C, "vld1_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> LoadVector64(short* address);

		[NativeExtern(NativeTarget.C, "vld1_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> LoadVector64(int* address);

		[NativeExtern(NativeTarget.C, "vld1_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> LoadVector64(long* address);

		[NativeExtern(NativeTarget.C, "vld1_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> LoadVector64(sbyte* address);

		[NativeExtern(NativeTarget.C, "vld1_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> LoadVector64(float* address);

		[NativeExtern(NativeTarget.C, "vld1_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> LoadVector64(ushort* address);

		[NativeExtern(NativeTarget.C, "vld1_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> LoadVector64(uint* address);

		[NativeExtern(NativeTarget.C, "vld1_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> LoadVector64(ulong* address);

		[NativeExtern(NativeTarget.C, "vmax_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> Max(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vmax_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> Max(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vmax_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> Max(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vmax_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> Max(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmax_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Max(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vmax_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Max(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vmax_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> Max(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vmaxnm_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MaxNumber(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vmaxnm_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> MaxNumberScalar(Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "il2x_vmaxnm_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MaxNumberScalar(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vpmax_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> MaxPairwise(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vpmax_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MaxPairwise(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vpmax_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MaxPairwise(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vpmax_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> MaxPairwise(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vpmax_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MaxPairwise(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vpmax_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MaxPairwise(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vpmax_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MaxPairwise(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vmin_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> Min(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vmin_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> Min(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vmin_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> Min(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vmin_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> Min(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmin_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Min(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vmin_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Min(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vmin_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> Min(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vminnm_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MinNumber(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vminnm_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> MinNumberScalar(Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "il2x_vminnm_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MinNumberScalar(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vpmin_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> MinPairwise(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vpmin_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MinPairwise(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vpmin_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MinPairwise(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vpmin_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> MinPairwise(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vpmin_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MinPairwise(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vpmin_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MinPairwise(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vpmin_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MinPairwise(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vmul_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> Multiply(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vmul_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> Multiply(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vmul_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> Multiply(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vmul_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> Multiply(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmul_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Multiply(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vmul_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Multiply(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vmul_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> Multiply(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vmla_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> MultiplyAdd(Vector64<byte> addend, Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vmla_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyAdd(Vector64<short> addend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vmla_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyAdd(Vector64<int> addend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vmla_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> MultiplyAdd(Vector64<sbyte> addend, Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmla_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplyAdd(Vector64<ushort> addend, Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vmla_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MultiplyAdd(Vector64<uint> addend, Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vmlaq_n_s16__s16_s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyAddByScalar(Vector128<short> addend, Vector128<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vmlaq_n_s32__s32_s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyAddByScalar(Vector128<int> addend, Vector128<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vmlaq_n_u16__u16_u16_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyAddByScalar(Vector128<ushort> addend, Vector128<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vmlaq_n_u32__u32_u32_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyAddByScalar(Vector128<uint> addend, Vector128<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vmla_n_s16__s16_s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyAddByScalar(Vector64<short> addend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vmla_n_s32__s32_s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyAddByScalar(Vector64<int> addend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vmla_n_u16__u16_u16_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplyAddByScalar(Vector64<ushort> addend, Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vmla_n_u32__u32_u32_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MultiplyAddByScalar(Vector64<uint> addend, Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vmlaq_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyAddBySelectedScalar(Vector128<short> addend, Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlaq_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyAddBySelectedScalar(Vector128<short> addend, Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlaq_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyAddBySelectedScalar(Vector128<int> addend, Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlaq_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyAddBySelectedScalar(Vector128<int> addend, Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlaq_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyAddBySelectedScalar(Vector128<ushort> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlaq_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyAddBySelectedScalar(Vector128<ushort> addend, Vector128<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlaq_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyAddBySelectedScalar(Vector128<uint> addend, Vector128<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlaq_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyAddBySelectedScalar(Vector128<uint> addend, Vector128<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmla_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyAddBySelectedScalar(Vector64<short> addend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmla_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyAddBySelectedScalar(Vector64<short> addend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmla_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyAddBySelectedScalar(Vector64<int> addend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmla_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyAddBySelectedScalar(Vector64<int> addend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmla_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplyAddBySelectedScalar(Vector64<ushort> addend, Vector64<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmla_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplyAddBySelectedScalar(Vector64<ushort> addend, Vector64<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmla_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MultiplyAddBySelectedScalar(Vector64<uint> addend, Vector64<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmla_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MultiplyAddBySelectedScalar(Vector64<uint> addend, Vector64<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "il2x_vmulq_n_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyByScalar(Vector128<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vmulq_n_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyByScalar(Vector128<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vmulq_n_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyByScalar(Vector128<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vmulq_n_u16__u16_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyByScalar(Vector128<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vmulq_n_u32__u32_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyByScalar(Vector128<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vmul_n_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyByScalar(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vmul_n_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyByScalar(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vmul_n_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyByScalar(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vmul_n_u16__u16_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplyByScalar(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vmul_n_u32__u32_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MultiplyByScalar(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vmulq_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyBySelectedScalar(Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmulq_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyBySelectedScalar(Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmulq_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalar(Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmulq_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalar(Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmulq_laneq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyBySelectedScalar(Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmulq_lane_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyBySelectedScalar(Vector128<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmulq_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyBySelectedScalar(Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmulq_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyBySelectedScalar(Vector128<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmulq_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalar(Vector128<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmulq_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalar(Vector128<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmul_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyBySelectedScalar(Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmul_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyBySelectedScalar(Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmul_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyBySelectedScalar(Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmul_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyBySelectedScalar(Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmul_laneq_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyBySelectedScalar(Vector64<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmul_lane_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyBySelectedScalar(Vector64<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmul_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplyBySelectedScalar(Vector64<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmul_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplyBySelectedScalar(Vector64<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmul_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MultiplyBySelectedScalar(Vector64<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmul_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MultiplyBySelectedScalar(Vector64<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningLower(Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningLower(Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningLower(Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningLower(Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningLower(Vector64<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningLower(Vector64<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningLower(Vector64<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningLower(Vector64<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningLowerAndAdd(Vector128<int> addend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningLowerAndAdd(Vector128<int> addend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningLowerAndAdd(Vector128<long> addend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningLowerAndAdd(Vector128<long> addend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningLowerAndAdd(Vector128<uint> addend, Vector64<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningLowerAndAdd(Vector128<uint> addend, Vector64<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningLowerAndAdd(Vector128<ulong> addend, Vector64<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningLowerAndAdd(Vector128<ulong> addend, Vector64<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningLowerAndSubtract(Vector128<int> minuend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningLowerAndSubtract(Vector128<int> minuend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningLowerAndSubtract(Vector128<long> minuend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningLowerAndSubtract(Vector128<long> minuend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningLowerAndSubtract(Vector128<uint> minuend, Vector64<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningLowerAndSubtract(Vector128<uint> minuend, Vector64<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningLowerAndSubtract(Vector128<ulong> minuend, Vector64<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningLowerAndSubtract(Vector128<ulong> minuend, Vector64<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_high_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningUpper(Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_high_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningUpper(Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_high_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningUpper(Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_high_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningUpper(Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_high_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningUpper(Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_high_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningUpper(Vector128<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_high_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningUpper(Vector128<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_high_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningUpper(Vector128<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_high_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningUpperAndAdd(Vector128<int> addend, Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_high_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningUpperAndAdd(Vector128<int> addend, Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_high_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningUpperAndAdd(Vector128<long> addend, Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_high_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningUpperAndAdd(Vector128<long> addend, Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_high_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningUpperAndAdd(Vector128<uint> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_high_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningUpperAndAdd(Vector128<uint> addend, Vector128<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_high_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningUpperAndAdd(Vector128<ulong> addend, Vector128<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlal_high_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningUpperAndAdd(Vector128<ulong> addend, Vector128<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_high_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningUpperAndSubtract(Vector128<int> minuend, Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_high_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyBySelectedScalarWideningUpperAndSubtract(Vector128<int> minuend, Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_high_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningUpperAndSubtract(Vector128<long> minuend, Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_high_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyBySelectedScalarWideningUpperAndSubtract(Vector128<long> minuend, Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_high_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningUpperAndSubtract(Vector128<uint> minuend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_high_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyBySelectedScalarWideningUpperAndSubtract(Vector128<uint> minuend, Vector128<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_high_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningUpperAndSubtract(Vector128<ulong> minuend, Vector128<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsl_high_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyBySelectedScalarWideningUpperAndSubtract(Vector128<ulong> minuend, Vector128<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "il2x_vqdmulhq_n_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyDoublingByScalarSaturateHigh(Vector128<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmulhq_n_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingByScalarSaturateHigh(Vector128<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmulh_n_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyDoublingByScalarSaturateHigh(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmulh_n_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyDoublingByScalarSaturateHigh(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqdmulhq_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyDoublingBySelectedScalarSaturateHigh(Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmulhq_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyDoublingBySelectedScalarSaturateHigh(Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmulhq_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingBySelectedScalarSaturateHigh(Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmulhq_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingBySelectedScalarSaturateHigh(Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmulh_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyDoublingBySelectedScalarSaturateHigh(Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmulh_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyDoublingBySelectedScalarSaturateHigh(Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmulh_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyDoublingBySelectedScalarSaturateHigh(Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmulh_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyDoublingBySelectedScalarSaturateHigh(Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmulhq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyDoublingSaturateHigh(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vqdmulhq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingSaturateHigh(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vqdmulh_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyDoublingSaturateHigh(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vqdmulh_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyDoublingSaturateHigh(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqdmlal_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningLowerAndAddSaturate(Vector128<int> addend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vqdmlal_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningLowerAndAddSaturate(Vector128<long> addend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqdmlsl_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningLowerAndSubtractSaturate(Vector128<int> minuend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vqdmlsl_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningLowerAndSubtractSaturate(Vector128<long> minuend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmlal_n_s16__s32_s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningLowerByScalarAndAddSaturate(Vector128<int> addend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmlal_n_s32__s64_s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningLowerByScalarAndAddSaturate(Vector128<long> addend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmlsl_n_s16__s32_s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningLowerByScalarAndSubtractSaturate(Vector128<int> minuend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmlsl_n_s32__s64_s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningLowerByScalarAndSubtractSaturate(Vector128<long> minuend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqdmlal_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningLowerBySelectedScalarAndAddSaturate(Vector128<int> addend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlal_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningLowerBySelectedScalarAndAddSaturate(Vector128<int> addend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlal_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningLowerBySelectedScalarAndAddSaturate(Vector128<long> addend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlal_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningLowerBySelectedScalarAndAddSaturate(Vector128<long> addend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlsl_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningLowerBySelectedScalarAndSubtractSaturate(Vector128<int> minuend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlsl_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningLowerBySelectedScalarAndSubtractSaturate(Vector128<int> minuend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlsl_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningLowerBySelectedScalarAndSubtractSaturate(Vector128<long> minuend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlsl_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningLowerBySelectedScalarAndSubtractSaturate(Vector128<long> minuend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmull_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningSaturateLower(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vqdmull_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningSaturateLower(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmull_n_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningSaturateLowerByScalar(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmull_n_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningSaturateLowerByScalar(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqdmull_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningSaturateLowerBySelectedScalar(Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmull_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningSaturateLowerBySelectedScalar(Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmull_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningSaturateLowerBySelectedScalar(Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmull_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningSaturateLowerBySelectedScalar(Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmull_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningSaturateUpper(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vqdmull_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningSaturateUpper(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmull_high_n_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningSaturateUpperByScalar(Vector128<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmull_high_n_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningSaturateUpperByScalar(Vector128<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqdmull_high_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningSaturateUpperBySelectedScalar(Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmull_high_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningSaturateUpperBySelectedScalar(Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmull_high_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningSaturateUpperBySelectedScalar(Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmull_high_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningSaturateUpperBySelectedScalar(Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlal_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningUpperAndAddSaturate(Vector128<int> addend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vqdmlal_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningUpperAndAddSaturate(Vector128<long> addend, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vqdmlsl_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningUpperAndSubtractSaturate(Vector128<int> minuend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vqdmlsl_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningUpperAndSubtractSaturate(Vector128<long> minuend, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmlal_high_n_s16__s32_s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningUpperByScalarAndAddSaturate(Vector128<int> addend, Vector128<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmlal_high_n_s32__s64_s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningUpperByScalarAndAddSaturate(Vector128<long> addend, Vector128<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmlsl_high_n_s16__s32_s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningUpperByScalarAndSubtractSaturate(Vector128<int> minuend, Vector128<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vqdmlsl_high_n_s32__s64_s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningUpperByScalarAndSubtractSaturate(Vector128<long> minuend, Vector128<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqdmlal_high_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningUpperBySelectedScalarAndAddSaturate(Vector128<int> addend, Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlal_high_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningUpperBySelectedScalarAndAddSaturate(Vector128<int> addend, Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlal_high_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningUpperBySelectedScalarAndAddSaturate(Vector128<long> addend, Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlal_high_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningUpperBySelectedScalarAndAddSaturate(Vector128<long> addend, Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlsl_high_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningUpperBySelectedScalarAndSubtractSaturate(Vector128<int> minuend, Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlsl_high_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyDoublingWideningUpperBySelectedScalarAndSubtractSaturate(Vector128<int> minuend, Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlsl_high_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningUpperBySelectedScalarAndSubtractSaturate(Vector128<long> minuend, Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqdmlsl_high_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyDoublingWideningUpperBySelectedScalarAndSubtractSaturate(Vector128<long> minuend, Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "il2x_vqrdmulhq_n_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyRoundedDoublingByScalarSaturateHigh(Vector128<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vqrdmulhq_n_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyRoundedDoublingByScalarSaturateHigh(Vector128<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vqrdmulh_n_s16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyRoundedDoublingByScalarSaturateHigh(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vqrdmulh_n_s32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyRoundedDoublingByScalarSaturateHigh(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqrdmulhq_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmulhq_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmulhq_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmulhq_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmulh_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmulh_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmulh_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmulh_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyRoundedDoublingBySelectedScalarSaturateHigh(Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmulhq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyRoundedDoublingSaturateHigh(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vqrdmulhq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyRoundedDoublingSaturateHigh(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vqrdmulh_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyRoundedDoublingSaturateHigh(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vqrdmulh_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyRoundedDoublingSaturateHigh(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vmul_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> MultiplyScalar(Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "il2x_vmul_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyScalar(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vmuls_laneq_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyScalarBySelectedScalar(Vector64<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "il2x_vmuls_lane_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> MultiplyScalarBySelectedScalar(Vector64<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmls_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> MultiplySubtract(Vector64<byte> minuend, Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vmls_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplySubtract(Vector64<short> minuend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vmls_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplySubtract(Vector64<int> minuend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vmls_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> MultiplySubtract(Vector64<sbyte> minuend, Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmls_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplySubtract(Vector64<ushort> minuend, Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vmls_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MultiplySubtract(Vector64<uint> minuend, Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vmlsq_n_s16__s16_s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplySubtractByScalar(Vector128<short> minuend, Vector128<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vmlsq_n_s32__s32_s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplySubtractByScalar(Vector128<int> minuend, Vector128<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vmlsq_n_u16__u16_u16_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplySubtractByScalar(Vector128<ushort> minuend, Vector128<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vmlsq_n_u32__u32_u32_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplySubtractByScalar(Vector128<uint> minuend, Vector128<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_vmls_n_s16__s16_s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplySubtractByScalar(Vector64<short> minuend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "il2x_vmls_n_s32__s32_s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplySubtractByScalar(Vector64<int> minuend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "il2x_vmls_n_u16__u16_u16_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplySubtractByScalar(Vector64<ushort> minuend, Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_vmls_n_u32__u32_u32_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MultiplySubtractByScalar(Vector64<uint> minuend, Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vmlsq_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplySubtractBySelectedScalar(Vector128<short> minuend, Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsq_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplySubtractBySelectedScalar(Vector128<short> minuend, Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsq_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplySubtractBySelectedScalar(Vector128<int> minuend, Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsq_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplySubtractBySelectedScalar(Vector128<int> minuend, Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsq_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplySubtractBySelectedScalar(Vector128<ushort> minuend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsq_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplySubtractBySelectedScalar(Vector128<ushort> minuend, Vector128<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsq_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplySubtractBySelectedScalar(Vector128<uint> minuend, Vector128<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmlsq_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplySubtractBySelectedScalar(Vector128<uint> minuend, Vector128<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmls_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplySubtractBySelectedScalar(Vector64<short> minuend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmls_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplySubtractBySelectedScalar(Vector64<short> minuend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmls_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplySubtractBySelectedScalar(Vector64<int> minuend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmls_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplySubtractBySelectedScalar(Vector64<int> minuend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmls_laneq_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplySubtractBySelectedScalar(Vector64<ushort> minuend, Vector64<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmls_lane_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> MultiplySubtractBySelectedScalar(Vector64<ushort> minuend, Vector64<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmls_laneq_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MultiplySubtractBySelectedScalar(Vector64<uint> minuend, Vector64<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmls_lane_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> MultiplySubtractBySelectedScalar(Vector64<uint> minuend, Vector64<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vmull_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyWideningLower(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vmull_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningLower(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vmull_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyWideningLower(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vmull_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyWideningLower(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmull_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyWideningLower(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vmull_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyWideningLower(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vmlal_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyWideningLowerAndAdd(Vector128<short> addend, Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmlal_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningLowerAndAdd(Vector128<int> addend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vmlal_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyWideningLowerAndAdd(Vector128<long> addend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vmlal_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyWideningLowerAndAdd(Vector128<ushort> addend, Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vmlal_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyWideningLowerAndAdd(Vector128<uint> addend, Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vmlal_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyWideningLowerAndAdd(Vector128<ulong> addend, Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vmlsl_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyWideningLowerAndSubtract(Vector128<short> minuend, Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmlsl_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningLowerAndSubtract(Vector128<int> minuend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vmlsl_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyWideningLowerAndSubtract(Vector128<long> minuend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vmlsl_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyWideningLowerAndSubtract(Vector128<ushort> minuend, Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vmlsl_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyWideningLowerAndSubtract(Vector128<uint> minuend, Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vmlsl_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyWideningLowerAndSubtract(Vector128<ulong> minuend, Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vmull_high_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyWideningUpper(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vmull_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningUpper(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vmull_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyWideningUpper(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vmull_high_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyWideningUpper(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmull_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyWideningUpper(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vmull_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyWideningUpper(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vmlal_high_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyWideningUpperAndAdd(Vector128<short> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmlal_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningUpperAndAdd(Vector128<int> addend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vmlal_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyWideningUpperAndAdd(Vector128<long> addend, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vmlal_high_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyWideningUpperAndAdd(Vector128<ushort> addend, Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vmlal_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyWideningUpperAndAdd(Vector128<uint> addend, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vmlal_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyWideningUpperAndAdd(Vector128<ulong> addend, Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vmlsl_high_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyWideningUpperAndSubtract(Vector128<short> minuend, Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vmlsl_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyWideningUpperAndSubtract(Vector128<int> minuend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vmlsl_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> MultiplyWideningUpperAndSubtract(Vector128<long> minuend, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vmlsl_high_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyWideningUpperAndSubtract(Vector128<ushort> minuend, Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vmlsl_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyWideningUpperAndSubtract(Vector128<uint> minuend, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vmlsl_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MultiplyWideningUpperAndSubtract(Vector128<ulong> minuend, Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vneg_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> Negate(Vector64<short> value);

		[NativeExtern(NativeTarget.C, "vneg_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> Negate(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "vneg_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> Negate(Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "vneg_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Negate(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vqnegq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> NegateSaturate(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vqnegq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> NegateSaturate(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vqnegq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> NegateSaturate(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "vqneg_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> NegateSaturate(Vector64<short> value);

		[NativeExtern(NativeTarget.C, "vqneg_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> NegateSaturate(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "vqneg_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> NegateSaturate(Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "vneg_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> NegateScalar(Vector64<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vneg_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> NegateScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vmvn_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> Not(Vector64<byte> value);

		[NativeExtern(NativeTarget.C, "il2x_vmvn_u8__f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> Not(Vector64<double> value);

		[NativeExtern(NativeTarget.C, "vmvn_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> Not(Vector64<short> value);

		[NativeExtern(NativeTarget.C, "vmvn_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> Not(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "il2x_vmvn_u8__s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> Not(Vector64<long> value);

		[NativeExtern(NativeTarget.C, "vmvn_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> Not(Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "il2x_vmvn_u8__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Not(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vmvn_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Not(Vector64<ushort> value);

		[NativeExtern(NativeTarget.C, "vmvn_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> Not(Vector64<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_vmvn_u8__u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> Not(Vector64<ulong> value);

		[NativeExtern(NativeTarget.C, "vorr_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> Or(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vorr_u64__f64_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> Or(Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "vorr_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> Or(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vorr_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> Or(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vorr_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> Or(Vector64<long> left, Vector64<long> right);

		[NativeExtern(NativeTarget.C, "vorr_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> Or(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vorr_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Or(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vorr_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Or(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vorr_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> Or(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vorr_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> Or(Vector64<ulong> left, Vector64<ulong> right);

		[NativeExtern(NativeTarget.C, "vorn_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> OrNot(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vorn_u64__f64_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> OrNot(Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "vorn_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> OrNot(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vorn_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> OrNot(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vorn_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> OrNot(Vector64<long> left, Vector64<long> right);

		[NativeExtern(NativeTarget.C, "vorn_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> OrNot(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vorn_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> OrNot(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vorn_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> OrNot(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vorn_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> OrNot(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vorn_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> OrNot(Vector64<ulong> left, Vector64<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_vmulq_p8__u8_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> PolynomialMultiply(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vmulq_p8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> PolynomialMultiply(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vmul_p8__u8_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> PolynomialMultiply(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vmul_p8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> PolynomialMultiply(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vmull_p8__u8_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> PolynomialMultiplyWideningLower(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vmull_p8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> PolynomialMultiplyWideningLower(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_vmull_high_p8__u8_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> PolynomialMultiplyWideningUpper(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_vmull_high_p8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> PolynomialMultiplyWideningUpper(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vcnt_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> PopCount(Vector64<byte> value);

		[NativeExtern(NativeTarget.C, "vcnt_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> PopCount(Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "vrecpe_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> ReciprocalEstimate(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrecpe_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ReciprocalEstimate(Vector64<uint> value);

		[NativeExtern(NativeTarget.C, "vrsqrte_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> ReciprocalSquareRootEstimate(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrsqrte_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ReciprocalSquareRootEstimate(Vector64<uint> value);

		[NativeExtern(NativeTarget.C, "vrsqrts_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> ReciprocalSquareRootStep(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vrecps_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> ReciprocalStep(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "il2x_vrev32_s16__s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ReverseElement16(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64_s16__s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ReverseElement16(Vector64<long> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev32_u16__u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ReverseElement16(Vector64<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64_u16__u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ReverseElement16(Vector64<ulong> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64_s32__s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ReverseElement32(Vector64<long> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64_u32__u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ReverseElement32(Vector64<ulong> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev16_s8__s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ReverseElement8(Vector64<short> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev32_s8__s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ReverseElement8(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64_s8__s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ReverseElement8(Vector64<long> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev16_u8__u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ReverseElement8(Vector64<ushort> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev32_u8__u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ReverseElement8(Vector64<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_vrev64_u8__u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ReverseElement8(Vector64<ulong> value);

		[NativeExtern(NativeTarget.C, "vrnda_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundAwayFromZero(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrnda_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> RoundAwayFromZeroScalar(Vector64<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vrnda_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundAwayFromZeroScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrndn_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToNearest(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrndn_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> RoundToNearestScalar(Vector64<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vrndns_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToNearestScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrndm_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToNegativeInfinity(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrndm_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> RoundToNegativeInfinityScalar(Vector64<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vrndm_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToNegativeInfinityScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrndp_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToPositiveInfinity(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrndp_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> RoundToPositiveInfinityScalar(Vector64<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vrndp_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToPositiveInfinityScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrnd_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToZero(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vrnd_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> RoundToZeroScalar(Vector64<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vrnd_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> RoundToZeroScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vshl_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftArithmetic(Vector64<short> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "vshl_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftArithmetic(Vector64<int> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "vshl_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftArithmetic(Vector64<sbyte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "vrshlq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftArithmeticRounded(Vector128<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "vrshlq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftArithmeticRounded(Vector128<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "vrshlq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftArithmeticRounded(Vector128<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "vrshlq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftArithmeticRounded(Vector128<sbyte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "vrshl_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftArithmeticRounded(Vector64<short> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "vrshl_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftArithmeticRounded(Vector64<int> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "vrshl_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftArithmeticRounded(Vector64<sbyte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "vqrshlq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftArithmeticRoundedSaturate(Vector128<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "vqrshlq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftArithmeticRoundedSaturate(Vector128<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "vqrshlq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftArithmeticRoundedSaturate(Vector128<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "vqrshlq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftArithmeticRoundedSaturate(Vector128<sbyte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "vqrshl_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftArithmeticRoundedSaturate(Vector64<short> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "vqrshl_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftArithmeticRoundedSaturate(Vector64<int> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "vqrshl_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftArithmeticRoundedSaturate(Vector64<sbyte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "vqrshl_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftArithmeticRoundedSaturateScalar(Vector64<long> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "vrshl_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftArithmeticRoundedScalar(Vector64<long> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "vqshlq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftArithmeticSaturate(Vector128<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "vqshlq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftArithmeticSaturate(Vector128<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "vqshlq_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftArithmeticSaturate(Vector128<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "vqshlq_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftArithmeticSaturate(Vector128<sbyte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "vqshl_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftArithmeticSaturate(Vector64<short> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "vqshl_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftArithmeticSaturate(Vector64<int> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "vqshl_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftArithmeticSaturate(Vector64<sbyte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "vqshl_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftArithmeticSaturateScalar(Vector64<long> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "vshl_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftArithmeticScalar(Vector64<long> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "vsliq_n_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftLeftAndInsert(Vector128<byte> left, Vector128<byte> right, [ConstantExpected(Max = (byte)7)] byte shift);

		[NativeExtern(NativeTarget.C, "vsliq_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLeftAndInsert(Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)15)] byte shift);

		[NativeExtern(NativeTarget.C, "vsliq_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLeftAndInsert(Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)31)] byte shift);

		[NativeExtern(NativeTarget.C, "vsliq_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLeftAndInsert(Vector128<long> left, Vector128<long> right, [ConstantExpected(Max = (byte)63)] byte shift);

		[NativeExtern(NativeTarget.C, "vsliq_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftLeftAndInsert(Vector128<sbyte> left, Vector128<sbyte> right, [ConstantExpected(Max = (byte)7)] byte shift);

		[NativeExtern(NativeTarget.C, "vsliq_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLeftAndInsert(Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)15)] byte shift);

		[NativeExtern(NativeTarget.C, "vsliq_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLeftAndInsert(Vector128<uint> left, Vector128<uint> right, [ConstantExpected(Max = (byte)31)] byte shift);

		[NativeExtern(NativeTarget.C, "vsliq_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLeftAndInsert(Vector128<ulong> left, Vector128<ulong> right, [ConstantExpected(Max = (byte)63)] byte shift);

		[NativeExtern(NativeTarget.C, "vsli_n_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftLeftAndInsert(Vector64<byte> left, Vector64<byte> right, [ConstantExpected(Max = (byte)7)] byte shift);

		[NativeExtern(NativeTarget.C, "vsli_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftLeftAndInsert(Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)15)] byte shift);

		[NativeExtern(NativeTarget.C, "vsli_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftLeftAndInsert(Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)31)] byte shift);

		[NativeExtern(NativeTarget.C, "vsli_n_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftLeftAndInsert(Vector64<sbyte> left, Vector64<sbyte> right, [ConstantExpected(Max = (byte)7)] byte shift);

		[NativeExtern(NativeTarget.C, "vsli_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftLeftAndInsert(Vector64<ushort> left, Vector64<ushort> right, [ConstantExpected(Max = (byte)15)] byte shift);

		[NativeExtern(NativeTarget.C, "vsli_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftLeftAndInsert(Vector64<uint> left, Vector64<uint> right, [ConstantExpected(Max = (byte)31)] byte shift);

		[NativeExtern(NativeTarget.C, "il2x_vslid_n_s64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftLeftAndInsertScalar(Vector64<long> left, Vector64<long> right, [ConstantExpected(Max = (byte)63)] byte shift);

		[NativeExtern(NativeTarget.C, "il2x_vslid_n_u64__u64_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftLeftAndInsertScalar(Vector64<ulong> left, Vector64<ulong> right, [ConstantExpected(Max = (byte)63)] byte shift);

		[NativeExtern(NativeTarget.C, "vshl_n_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftLeftLogical(Vector64<byte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vshl_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftLeftLogical(Vector64<short> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vshl_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftLeftLogical(Vector64<int> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vshl_n_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftLeftLogical(Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vshl_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftLeftLogical(Vector64<ushort> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vshl_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftLeftLogical(Vector64<uint> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlq_n_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftLeftLogicalSaturate(Vector128<byte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlq_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLeftLogicalSaturate(Vector128<short> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlq_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLeftLogicalSaturate(Vector128<int> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlq_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLeftLogicalSaturate(Vector128<long> value, [ConstantExpected(Max = (byte)63)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlq_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftLeftLogicalSaturate(Vector128<sbyte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlq_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLeftLogicalSaturate(Vector128<ushort> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlq_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLeftLogicalSaturate(Vector128<uint> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlq_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLeftLogicalSaturate(Vector128<ulong> value, [ConstantExpected(Max = (byte)63)] byte count);

		[NativeExtern(NativeTarget.C, "vqshl_n_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftLeftLogicalSaturate(Vector64<byte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vqshl_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftLeftLogicalSaturate(Vector64<short> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vqshl_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftLeftLogicalSaturate(Vector64<int> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vqshl_n_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftLeftLogicalSaturate(Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vqshl_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftLeftLogicalSaturate(Vector64<ushort> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vqshl_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftLeftLogicalSaturate(Vector64<uint> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vqshl_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftLeftLogicalSaturateScalar(Vector64<long> value, [ConstantExpected(Max = (byte)63)] byte count);

		[NativeExtern(NativeTarget.C, "vqshl_n_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftLeftLogicalSaturateScalar(Vector64<ulong> value, [ConstantExpected(Max = (byte)63)] byte count);

		[NativeExtern(NativeTarget.C, "vqshluq_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLeftLogicalSaturateUnsigned(Vector128<short> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vqshluq_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLeftLogicalSaturateUnsigned(Vector128<int> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vqshluq_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLeftLogicalSaturateUnsigned(Vector128<long> value, [ConstantExpected(Max = (byte)63)] byte count);

		[NativeExtern(NativeTarget.C, "vqshluq_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftLeftLogicalSaturateUnsigned(Vector128<sbyte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlu_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftLeftLogicalSaturateUnsigned(Vector64<short> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlu_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftLeftLogicalSaturateUnsigned(Vector64<int> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlu_n_s8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftLeftLogicalSaturateUnsigned(Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vqshlu_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftLeftLogicalSaturateUnsignedScalar(Vector64<long> value, [ConstantExpected(Max = (byte)63)] byte count);

		[NativeExtern(NativeTarget.C, "vshl_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftLeftLogicalScalar(Vector64<long> value, [ConstantExpected(Max = (byte)63)] byte count);

		[NativeExtern(NativeTarget.C, "vshl_n_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftLeftLogicalScalar(Vector64<ulong> value, [ConstantExpected(Max = (byte)63)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_n_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLeftLogicalWideningLower(Vector64<byte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLeftLogicalWideningLower(Vector64<short> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLeftLogicalWideningLower(Vector64<int> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLeftLogicalWideningLower(Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLeftLogicalWideningLower(Vector64<ushort> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLeftLogicalWideningLower(Vector64<uint> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_high_n_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLeftLogicalWideningUpper(Vector128<byte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_high_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLeftLogicalWideningUpper(Vector128<short> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_high_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLeftLogicalWideningUpper(Vector128<int> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_high_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLeftLogicalWideningUpper(Vector128<sbyte> value, [ConstantExpected(Max = (byte)7)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_high_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLeftLogicalWideningUpper(Vector128<ushort> value, [ConstantExpected(Max = (byte)15)] byte count);

		[NativeExtern(NativeTarget.C, "vshll_high_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLeftLogicalWideningUpper(Vector128<uint> value, [ConstantExpected(Max = (byte)31)] byte count);

		[NativeExtern(NativeTarget.C, "vshl_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftLogical(Vector64<byte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "il2x_vshl_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftLogical(Vector64<short> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "il2x_vshl_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftLogical(Vector64<int> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "il2x_vshl_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftLogical(Vector64<sbyte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "vshl_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftLogical(Vector64<ushort> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "vshl_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftLogical(Vector64<uint> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "vrshlq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftLogicalRounded(Vector128<byte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "il2x_vrshlq_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLogicalRounded(Vector128<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "il2x_vrshlq_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLogicalRounded(Vector128<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "il2x_vrshlq_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLogicalRounded(Vector128<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "il2x_vrshlq_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftLogicalRounded(Vector128<sbyte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "vrshlq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLogicalRounded(Vector128<ushort> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "vrshlq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLogicalRounded(Vector128<uint> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "vrshlq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLogicalRounded(Vector128<ulong> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "vrshl_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftLogicalRounded(Vector64<byte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "il2x_vrshl_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftLogicalRounded(Vector64<short> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "il2x_vrshl_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftLogicalRounded(Vector64<int> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "il2x_vrshl_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftLogicalRounded(Vector64<sbyte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "vrshl_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftLogicalRounded(Vector64<ushort> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "vrshl_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftLogicalRounded(Vector64<uint> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "vqrshlq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftLogicalRoundedSaturate(Vector128<byte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshlq_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLogicalRoundedSaturate(Vector128<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshlq_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLogicalRoundedSaturate(Vector128<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshlq_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLogicalRoundedSaturate(Vector128<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshlq_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftLogicalRoundedSaturate(Vector128<sbyte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "vqrshlq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLogicalRoundedSaturate(Vector128<ushort> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "vqrshlq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLogicalRoundedSaturate(Vector128<uint> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "vqrshlq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLogicalRoundedSaturate(Vector128<ulong> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "vqrshl_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftLogicalRoundedSaturate(Vector64<byte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshl_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftLogicalRoundedSaturate(Vector64<short> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshl_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftLogicalRoundedSaturate(Vector64<int> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshl_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftLogicalRoundedSaturate(Vector64<sbyte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "vqrshl_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftLogicalRoundedSaturate(Vector64<ushort> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "vqrshl_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftLogicalRoundedSaturate(Vector64<uint> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshl_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftLogicalRoundedSaturateScalar(Vector64<long> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "vqrshl_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftLogicalRoundedSaturateScalar(Vector64<ulong> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "il2x_vrshl_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftLogicalRoundedScalar(Vector64<long> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "vrshl_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftLogicalRoundedScalar(Vector64<ulong> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "vqshlq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftLogicalSaturate(Vector128<byte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "il2x_vqshlq_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLogicalSaturate(Vector128<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "il2x_vqshlq_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLogicalSaturate(Vector128<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "il2x_vqshlq_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLogicalSaturate(Vector128<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "il2x_vqshlq_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftLogicalSaturate(Vector128<sbyte> value, Vector128<sbyte> count);

		[NativeExtern(NativeTarget.C, "vqshlq_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLogicalSaturate(Vector128<ushort> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "vqshlq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLogicalSaturate(Vector128<uint> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "vqshlq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLogicalSaturate(Vector128<ulong> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "vqshl_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftLogicalSaturate(Vector64<byte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "il2x_vqshl_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftLogicalSaturate(Vector64<short> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "il2x_vqshl_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftLogicalSaturate(Vector64<int> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "il2x_vqshl_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftLogicalSaturate(Vector64<sbyte> value, Vector64<sbyte> count);

		[NativeExtern(NativeTarget.C, "vqshl_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftLogicalSaturate(Vector64<ushort> value, Vector64<short> count);

		[NativeExtern(NativeTarget.C, "vqshl_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftLogicalSaturate(Vector64<uint> value, Vector64<int> count);

		[NativeExtern(NativeTarget.C, "il2x_vqshl_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftLogicalSaturateScalar(Vector64<long> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "vqshl_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftLogicalSaturateScalar(Vector64<ulong> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "il2x_vshl_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftLogicalScalar(Vector64<long> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "vshl_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftLogicalScalar(Vector64<ulong> value, Vector64<long> count);

		[NativeExtern(NativeTarget.C, "vsriq_n_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightAndInsert(Vector128<byte> left, Vector128<byte> right, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte shift);

		[NativeExtern(NativeTarget.C, "vsriq_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightAndInsert(Vector128<short> left, Vector128<short> right, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte shift);

		[NativeExtern(NativeTarget.C, "vsriq_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightAndInsert(Vector128<int> left, Vector128<int> right, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte shift);

		[NativeExtern(NativeTarget.C, "vsriq_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightAndInsert(Vector128<long> left, Vector128<long> right, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte shift);

		[NativeExtern(NativeTarget.C, "vsriq_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightAndInsert(Vector128<sbyte> left, Vector128<sbyte> right, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte shift);

		[NativeExtern(NativeTarget.C, "vsriq_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightAndInsert(Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte shift);

		[NativeExtern(NativeTarget.C, "vsriq_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightAndInsert(Vector128<uint> left, Vector128<uint> right, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte shift);

		[NativeExtern(NativeTarget.C, "vsriq_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftRightAndInsert(Vector128<ulong> left, Vector128<ulong> right, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte shift);

		[NativeExtern(NativeTarget.C, "vsri_n_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftRightAndInsert(Vector64<byte> left, Vector64<byte> right, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte shift);

		[NativeExtern(NativeTarget.C, "vsri_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightAndInsert(Vector64<short> left, Vector64<short> right, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte shift);

		[NativeExtern(NativeTarget.C, "vsri_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightAndInsert(Vector64<int> left, Vector64<int> right, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte shift);

		[NativeExtern(NativeTarget.C, "vsri_n_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightAndInsert(Vector64<sbyte> left, Vector64<sbyte> right, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte shift);

		[NativeExtern(NativeTarget.C, "vsri_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftRightAndInsert(Vector64<ushort> left, Vector64<ushort> right, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte shift);

		[NativeExtern(NativeTarget.C, "vsri_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftRightAndInsert(Vector64<uint> left, Vector64<uint> right, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte shift);

		[NativeExtern(NativeTarget.C, "il2x_vsrid_n_s64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftRightAndInsertScalar(Vector64<long> left, Vector64<long> right, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte shift);

		[NativeExtern(NativeTarget.C, "il2x_vsrid_n_u64__u64_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftRightAndInsertScalar(Vector64<ulong> left, Vector64<ulong> right, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte shift);

		[NativeExtern(NativeTarget.C, "vshr_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightArithmetic(Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vshr_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightArithmetic(Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vshr_n_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightArithmetic(Vector64<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vsraq_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightArithmeticAdd(Vector128<short> addend, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vsraq_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightArithmeticAdd(Vector128<int> addend, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vsraq_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightArithmeticAdd(Vector128<long> addend, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vsraq_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightArithmeticAdd(Vector128<sbyte> addend, Vector128<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vsra_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightArithmeticAdd(Vector64<short> addend, Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vsra_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightArithmeticAdd(Vector64<int> addend, Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vsra_n_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightArithmeticAdd(Vector64<sbyte> addend, Vector64<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vsra_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftRightArithmeticAddScalar(Vector64<long> addend, Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightArithmeticNarrowingSaturateLower(Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightArithmeticNarrowingSaturateLower(Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightArithmeticNarrowingSaturateLower(Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrun_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftRightArithmeticNarrowingSaturateUnsignedLower(Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrun_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftRightArithmeticNarrowingSaturateUnsignedLower(Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrun_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftRightArithmeticNarrowingSaturateUnsignedLower(Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrun_high_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightArithmeticNarrowingSaturateUnsignedUpper(Vector64<byte> lower, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrun_high_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightArithmeticNarrowingSaturateUnsignedUpper(Vector64<ushort> lower, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrun_high_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightArithmeticNarrowingSaturateUnsignedUpper(Vector64<uint> lower, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_high_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightArithmeticNarrowingSaturateUpper(Vector64<short> lower, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_high_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightArithmeticNarrowingSaturateUpper(Vector64<int> lower, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_high_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightArithmeticNarrowingSaturateUpper(Vector64<sbyte> lower, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrq_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightArithmeticRounded(Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrq_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightArithmeticRounded(Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrq_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightArithmeticRounded(Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrq_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightArithmeticRounded(Vector128<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrshr_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightArithmeticRounded(Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrshr_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightArithmeticRounded(Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vrshr_n_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightArithmeticRounded(Vector64<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrsraq_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightArithmeticRoundedAdd(Vector128<short> addend, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrsraq_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightArithmeticRoundedAdd(Vector128<int> addend, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vrsraq_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightArithmeticRoundedAdd(Vector128<long> addend, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vrsraq_n_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightArithmeticRoundedAdd(Vector128<sbyte> addend, Vector128<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrsra_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightArithmeticRoundedAdd(Vector64<short> addend, Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrsra_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightArithmeticRoundedAdd(Vector64<int> addend, Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vrsra_n_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightArithmeticRoundedAdd(Vector64<sbyte> addend, Vector64<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrsra_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftRightArithmeticRoundedAddScalar(Vector64<long> addend, Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightArithmeticRoundedNarrowingSaturateLower(Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightArithmeticRoundedNarrowingSaturateLower(Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightArithmeticRoundedNarrowingSaturateLower(Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrun_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedLower(Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrun_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedLower(Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrun_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedLower(Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrun_high_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedUpper(Vector64<byte> lower, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrun_high_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedUpper(Vector64<ushort> lower, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrun_high_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedUpper(Vector64<uint> lower, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_high_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightArithmeticRoundedNarrowingSaturateUpper(Vector64<short> lower, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_high_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightArithmeticRoundedNarrowingSaturateUpper(Vector64<int> lower, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_high_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightArithmeticRoundedNarrowingSaturateUpper(Vector64<sbyte> lower, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrshr_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftRightArithmeticRoundedScalar(Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vshr_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftRightArithmeticScalar(Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vshr_n_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftRightLogical(Vector64<byte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vshr_n_u16__s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightLogical(Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vshr_n_u32__s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightLogical(Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vshr_n_u8__s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightLogical(Vector64<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vshr_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftRightLogical(Vector64<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vshr_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftRightLogical(Vector64<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vsraq_n_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightLogicalAdd(Vector128<byte> addend, Vector128<byte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vsraq_n_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightLogicalAdd(Vector128<short> addend, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vsraq_n_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightLogicalAdd(Vector128<int> addend, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vsraq_n_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightLogicalAdd(Vector128<long> addend, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vsraq_n_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightLogicalAdd(Vector128<sbyte> addend, Vector128<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vsraq_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightLogicalAdd(Vector128<ushort> addend, Vector128<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vsraq_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightLogicalAdd(Vector128<uint> addend, Vector128<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vsraq_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftRightLogicalAdd(Vector128<ulong> addend, Vector128<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vsra_n_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftRightLogicalAdd(Vector64<byte> addend, Vector64<byte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vsra_n_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightLogicalAdd(Vector64<short> addend, Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vsra_n_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightLogicalAdd(Vector64<int> addend, Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vsra_n_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightLogicalAdd(Vector64<sbyte> addend, Vector64<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vsra_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftRightLogicalAdd(Vector64<ushort> addend, Vector64<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vsra_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftRightLogicalAdd(Vector64<uint> addend, Vector64<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vsra_n_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftRightLogicalAddScalar(Vector64<long> addend, Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vsra_n_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftRightLogicalAddScalar(Vector64<ulong> addend, Vector64<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightLogicalNarrowingLower(Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightLogicalNarrowingLower(Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightLogicalNarrowingLower(Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftRightLogicalNarrowingLower(Vector128<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftRightLogicalNarrowingLower(Vector128<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_n_u64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftRightLogicalNarrowingLower(Vector128<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqshrn_n_u16__s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightLogicalNarrowingSaturateLower(Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqshrn_n_u32__s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightLogicalNarrowingSaturateLower(Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqshrn_n_u64__s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightLogicalNarrowingSaturateLower(Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftRightLogicalNarrowingSaturateLower(Vector128<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftRightLogicalNarrowingSaturateLower(Vector128<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_n_u64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftRightLogicalNarrowingSaturateLower(Vector128<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_high_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightLogicalNarrowingSaturateUpper(Vector64<byte> lower, Vector128<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqshrn_high_n_u32__s16_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightLogicalNarrowingSaturateUpper(Vector64<short> lower, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqshrn_high_n_u64__s32_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightLogicalNarrowingSaturateUpper(Vector64<int> lower, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqshrn_high_n_u16__s8_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightLogicalNarrowingSaturateUpper(Vector64<sbyte> lower, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_high_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightLogicalNarrowingSaturateUpper(Vector64<ushort> lower, Vector128<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqshrn_high_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightLogicalNarrowingSaturateUpper(Vector64<uint> lower, Vector128<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_high_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightLogicalNarrowingUpper(Vector64<byte> lower, Vector128<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_high_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightLogicalNarrowingUpper(Vector64<short> lower, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_high_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightLogicalNarrowingUpper(Vector64<int> lower, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_high_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightLogicalNarrowingUpper(Vector64<sbyte> lower, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_high_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightLogicalNarrowingUpper(Vector64<ushort> lower, Vector128<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vshrn_high_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightLogicalNarrowingUpper(Vector64<uint> lower, Vector128<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrq_n_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightLogicalRounded(Vector128<byte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrshrq_n_u16__s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightLogicalRounded(Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrshrq_n_u32__s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightLogicalRounded(Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrshrq_n_u64__s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightLogicalRounded(Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrshrq_n_u8__s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightLogicalRounded(Vector128<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrq_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightLogicalRounded(Vector128<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrq_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightLogicalRounded(Vector128<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrq_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftRightLogicalRounded(Vector128<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vrshr_n_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftRightLogicalRounded(Vector64<byte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrshr_n_u16__s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightLogicalRounded(Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrshr_n_u32__s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightLogicalRounded(Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrshr_n_u8__s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightLogicalRounded(Vector64<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrshr_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftRightLogicalRounded(Vector64<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrshr_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftRightLogicalRounded(Vector64<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vrsraq_n_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightLogicalRoundedAdd(Vector128<byte> addend, Vector128<byte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrsraq_n_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightLogicalRoundedAdd(Vector128<short> addend, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrsraq_n_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightLogicalRoundedAdd(Vector128<int> addend, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrsraq_n_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightLogicalRoundedAdd(Vector128<long> addend, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrsraq_n_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightLogicalRoundedAdd(Vector128<sbyte> addend, Vector128<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrsraq_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightLogicalRoundedAdd(Vector128<ushort> addend, Vector128<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrsraq_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightLogicalRoundedAdd(Vector128<uint> addend, Vector128<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vrsraq_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftRightLogicalRoundedAdd(Vector128<ulong> addend, Vector128<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vrsra_n_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftRightLogicalRoundedAdd(Vector64<byte> addend, Vector64<byte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrsra_n_u16__s16_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightLogicalRoundedAdd(Vector64<short> addend, Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrsra_n_u32__s32_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightLogicalRoundedAdd(Vector64<int> addend, Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrsra_n_u8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightLogicalRoundedAdd(Vector64<sbyte> addend, Vector64<sbyte> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrsra_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftRightLogicalRoundedAdd(Vector64<ushort> addend, Vector64<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrsra_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftRightLogicalRoundedAdd(Vector64<uint> addend, Vector64<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrsra_n_u64__s64_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftRightLogicalRoundedAddScalar(Vector64<long> addend, Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vrsra_n_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftRightLogicalRoundedAddScalar(Vector64<ulong> addend, Vector64<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_n_s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightLogicalRoundedNarrowingLower(Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_n_s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightLogicalRoundedNarrowingLower(Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_n_s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightLogicalRoundedNarrowingLower(Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftRightLogicalRoundedNarrowingLower(Vector128<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftRightLogicalRoundedNarrowingLower(Vector128<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_n_u64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftRightLogicalRoundedNarrowingLower(Vector128<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshrn_n_u16__s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> ShiftRightLogicalRoundedNarrowingSaturateLower(Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshrn_n_u32__s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> ShiftRightLogicalRoundedNarrowingSaturateLower(Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshrn_n_u64__s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> ShiftRightLogicalRoundedNarrowingSaturateLower(Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_n_u16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> ShiftRightLogicalRoundedNarrowingSaturateLower(Vector128<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_n_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ShiftRightLogicalRoundedNarrowingSaturateLower(Vector128<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_n_u64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> ShiftRightLogicalRoundedNarrowingSaturateLower(Vector128<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_high_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightLogicalRoundedNarrowingSaturateUpper(Vector64<byte> lower, Vector128<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshrn_high_n_u32__s16_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightLogicalRoundedNarrowingSaturateUpper(Vector64<short> lower, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshrn_high_n_u64__s32_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightLogicalRoundedNarrowingSaturateUpper(Vector64<int> lower, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vqrshrn_high_n_u16__s8_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightLogicalRoundedNarrowingSaturateUpper(Vector64<sbyte> lower, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_high_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightLogicalRoundedNarrowingSaturateUpper(Vector64<ushort> lower, Vector128<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vqrshrn_high_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightLogicalRoundedNarrowingSaturateUpper(Vector64<uint> lower, Vector128<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_high_n_u16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightLogicalRoundedNarrowingUpper(Vector64<byte> lower, Vector128<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_high_n_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightLogicalRoundedNarrowingUpper(Vector64<short> lower, Vector128<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_high_n_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightLogicalRoundedNarrowingUpper(Vector64<int> lower, Vector128<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_high_n_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightLogicalRoundedNarrowingUpper(Vector64<sbyte> lower, Vector128<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_high_n_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightLogicalRoundedNarrowingUpper(Vector64<ushort> lower, Vector128<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

		[NativeExtern(NativeTarget.C, "vrshrn_high_n_u64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightLogicalRoundedNarrowingUpper(Vector64<uint> lower, Vector128<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vrshr_n_u64__s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftRightLogicalRoundedScalar(Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vrshr_n_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftRightLogicalRoundedScalar(Vector64<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "il2x_vshr_n_u64__s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> ShiftRightLogicalScalar(Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vshr_n_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> ShiftRightLogicalScalar(Vector64<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)64)] byte count);

		[NativeExtern(NativeTarget.C, "vmovl_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> SignExtendWideningLower(Vector64<short> value);

		[NativeExtern(NativeTarget.C, "vmovl_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> SignExtendWideningLower(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "vmovl_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> SignExtendWideningLower(Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "vmovl_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> SignExtendWideningUpper(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "vmovl_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> SignExtendWideningUpper(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "vmovl_high_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> SignExtendWideningUpper(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "vsqrt_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> SqrtScalar(Vector64<double> value);

		[NativeExtern(NativeTarget.C, "il2x_vsqrt_f32__f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> SqrtScalar(Vector64<float> value);

		[NativeExtern(NativeTarget.C, "vst1_u8", Header = "il2x_simd.h")]
		public static extern void Store(byte* address, Vector64<byte> source);

		public static void Store(byte* address, (Vector64<byte> Value1, Vector64<byte> Value2) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 8, value.Item2);
		}

		public static void Store(byte* address, (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 8, value.Item2);
			AdvSimd.Store(address + 16, value.Item3);
		}

		public static void Store(byte* address, (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3, Vector64<byte> Value4) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 8, value.Item2);
			AdvSimd.Store(address + 16, value.Item3);
			AdvSimd.Store(address + 24, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "vst1_f64", Header = "il2x_simd.h")]
		public static extern void Store(double* address, Vector64<double> source);

		[NativeExtern(NativeTarget.C, "vst1_s16", Header = "il2x_simd.h")]
		public static extern void Store(short* address, Vector64<short> source);

		public static void Store(short* address, (Vector64<short> Value1, Vector64<short> Value2) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 4, value.Item2);
		}

		public static void Store(short* address, (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 4, value.Item2);
			AdvSimd.Store(address + 8, value.Item3);
		}

		public static void Store(short* address, (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3, Vector64<short> Value4) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 4, value.Item2);
			AdvSimd.Store(address + 8, value.Item3);
			AdvSimd.Store(address + 12, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "vst1_s32", Header = "il2x_simd.h")]
		public static extern void Store(int* address, Vector64<int> source);

		public static void Store(int* address, (Vector64<int> Value1, Vector64<int> Value2) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 2, value.Item2);
		}

		public static void Store(int* address, (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 2, value.Item2);
			AdvSimd.Store(address + 4, value.Item3);
		}

		public static void Store(int* address, (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3, Vector64<int> Value4) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 2, value.Item2);
			AdvSimd.Store(address + 4, value.Item3);
			AdvSimd.Store(address + 6, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "vst1_s64", Header = "il2x_simd.h")]
		public static extern void Store(long* address, Vector64<long> source);

		[NativeExtern(NativeTarget.C, "vst1_s8", Header = "il2x_simd.h")]
		public static extern void Store(sbyte* address, Vector64<sbyte> source);

		public static void Store(sbyte* address, (Vector64<sbyte> Value1, Vector64<sbyte> Value2) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 8, value.Item2);
		}

		public static void Store(sbyte* address, (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 8, value.Item2);
			AdvSimd.Store(address + 16, value.Item3);
		}

		public static void Store(sbyte* address, (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3, Vector64<sbyte> Value4) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 8, value.Item2);
			AdvSimd.Store(address + 16, value.Item3);
			AdvSimd.Store(address + 24, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "vst1_f32", Header = "il2x_simd.h")]
		public static extern void Store(float* address, Vector64<float> source);

		public static void Store(float* address, (Vector64<float> Value1, Vector64<float> Value2) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 2, value.Item2);
		}

		public static void Store(float* address, (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 2, value.Item2);
			AdvSimd.Store(address + 4, value.Item3);
		}

		public static void Store(float* address, (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3, Vector64<float> Value4) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 2, value.Item2);
			AdvSimd.Store(address + 4, value.Item3);
			AdvSimd.Store(address + 6, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "vst1_u16", Header = "il2x_simd.h")]
		public static extern void Store(ushort* address, Vector64<ushort> source);

		public static void Store(ushort* address, (Vector64<ushort> Value1, Vector64<ushort> Value2) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 4, value.Item2);
		}

		public static void Store(ushort* address, (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 4, value.Item2);
			AdvSimd.Store(address + 8, value.Item3);
		}

		public static void Store(ushort* address, (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3, Vector64<ushort> Value4) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 4, value.Item2);
			AdvSimd.Store(address + 8, value.Item3);
			AdvSimd.Store(address + 12, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "vst1_u32", Header = "il2x_simd.h")]
		public static extern void Store(uint* address, Vector64<uint> source);

		public static void Store(uint* address, (Vector64<uint> Value1, Vector64<uint> Value2) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 2, value.Item2);
		}

		public static void Store(uint* address, (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 2, value.Item2);
			AdvSimd.Store(address + 4, value.Item3);
		}

		public static void Store(uint* address, (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3, Vector64<uint> Value4) value)
		{
			AdvSimd.Store(address, value.Item1);
			AdvSimd.Store(address + 2, value.Item2);
			AdvSimd.Store(address + 4, value.Item3);
			AdvSimd.Store(address + 6, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "vst1_u64", Header = "il2x_simd.h")]
		public static extern void Store(ulong* address, Vector64<ulong> source);

		[NativeExtern(NativeTarget.C, "vst1q_lane_u8", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(byte* address, Vector128<byte> value, [ConstantExpected(Max = (byte)15)] byte index);

		[NativeExtern(NativeTarget.C, "vst1_lane_u8", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(byte* address, Vector64<byte> value, [ConstantExpected(Max = (byte)7)] byte index);

		public static void StoreSelectedScalar(byte* address, (Vector64<byte> value1, Vector64<byte> value2) value, [ConstantExpected(Max = (byte)7)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
		}

		public static void StoreSelectedScalar(byte* address, (Vector64<byte> value1, Vector64<byte> value2, Vector64<byte> value3) value, [ConstantExpected(Max = (byte)7)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
		}

		public static void StoreSelectedScalar(byte* address, (Vector64<byte> value1, Vector64<byte> value2, Vector64<byte> value3, Vector64<byte> value4) value, [ConstantExpected(Max = (byte)7)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
			address[3] = value.Item4.GetElement(index);
		}

		[NativeExtern(NativeTarget.C, "vst1q_lane_f64", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(double* address, Vector128<double> value, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vst1q_lane_s16", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(short* address, Vector128<short> value, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vst1_lane_s16", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(short* address, Vector64<short> value, [ConstantExpected(Max = (byte)3)] byte index);

		public static void StoreSelectedScalar(short* address, (Vector64<short> value1, Vector64<short> value2) value, [ConstantExpected(Max = (byte)3)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
		}

		public static void StoreSelectedScalar(short* address, (Vector64<short> value1, Vector64<short> value2, Vector64<short> value3) value, [ConstantExpected(Max = (byte)3)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
		}

		public static void StoreSelectedScalar(short* address, (Vector64<short> value1, Vector64<short> value2, Vector64<short> value3, Vector64<short> value4) value, [ConstantExpected(Max = (byte)3)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
			address[3] = value.Item4.GetElement(index);
		}

		[NativeExtern(NativeTarget.C, "vst1q_lane_s32", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(int* address, Vector128<int> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vst1_lane_s32", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(int* address, Vector64<int> value, [ConstantExpected(Max = (byte)1)] byte index);

		public static void StoreSelectedScalar(int* address, (Vector64<int> value1, Vector64<int> value2) value, [ConstantExpected(Max = (byte)1)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
		}

		public static void StoreSelectedScalar(int* address, (Vector64<int> value1, Vector64<int> value2, Vector64<int> value3) value, [ConstantExpected(Max = (byte)1)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
		}

		public static void StoreSelectedScalar(int* address, (Vector64<int> value1, Vector64<int> value2, Vector64<int> value3, Vector64<int> value4) value, [ConstantExpected(Max = (byte)1)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
			address[3] = value.Item4.GetElement(index);
		}

		[NativeExtern(NativeTarget.C, "vst1q_lane_s64", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(long* address, Vector128<long> value, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "vst1q_lane_s8", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(sbyte* address, Vector128<sbyte> value, [ConstantExpected(Max = (byte)15)] byte index);

		[NativeExtern(NativeTarget.C, "vst1_lane_s8", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(sbyte* address, Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte index);

		public static void StoreSelectedScalar(sbyte* address, (Vector64<sbyte> value1, Vector64<sbyte> value2) value, [ConstantExpected(Max = (byte)7)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
		}

		public static void StoreSelectedScalar(sbyte* address, (Vector64<sbyte> value1, Vector64<sbyte> value2, Vector64<sbyte> value3) value, [ConstantExpected(Max = (byte)7)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
		}

		public static void StoreSelectedScalar(sbyte* address, (Vector64<sbyte> value1, Vector64<sbyte> value2, Vector64<sbyte> value3, Vector64<sbyte> value4) value, [ConstantExpected(Max = (byte)7)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
			address[3] = value.Item4.GetElement(index);
		}

		[NativeExtern(NativeTarget.C, "vst1q_lane_f32", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(float* address, Vector128<float> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vst1_lane_f32", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(float* address, Vector64<float> value, [ConstantExpected(Max = (byte)1)] byte index);

		public static void StoreSelectedScalar(float* address, (Vector64<float> value1, Vector64<float> value2) value, [ConstantExpected(Max = (byte)1)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
		}

		public static void StoreSelectedScalar(float* address, (Vector64<float> value1, Vector64<float> value2, Vector64<float> value3) value, [ConstantExpected(Max = (byte)1)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
		}

		public static void StoreSelectedScalar(float* address, (Vector64<float> value1, Vector64<float> value2, Vector64<float> value3, Vector64<float> value4) value, [ConstantExpected(Max = (byte)1)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
			address[3] = value.Item4.GetElement(index);
		}

		[NativeExtern(NativeTarget.C, "vst1q_lane_u16", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(ushort* address, Vector128<ushort> value, [ConstantExpected(Max = (byte)7)] byte index);

		[NativeExtern(NativeTarget.C, "vst1_lane_u16", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(ushort* address, Vector64<ushort> value, [ConstantExpected(Max = (byte)3)] byte index);

		public static void StoreSelectedScalar(ushort* address, (Vector64<ushort> value1, Vector64<ushort> value2) value, [ConstantExpected(Max = (byte)3)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
		}

		public static void StoreSelectedScalar(ushort* address, (Vector64<ushort> value1, Vector64<ushort> value2, Vector64<ushort> value3) value, [ConstantExpected(Max = (byte)3)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
		}

		public static void StoreSelectedScalar(ushort* address, (Vector64<ushort> value1, Vector64<ushort> value2, Vector64<ushort> value3, Vector64<ushort> value4) value, [ConstantExpected(Max = (byte)3)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
			address[3] = value.Item4.GetElement(index);
		}

		[NativeExtern(NativeTarget.C, "vst1q_lane_u32", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(uint* address, Vector128<uint> value, [ConstantExpected(Max = (byte)3)] byte index);

		[NativeExtern(NativeTarget.C, "vst1_lane_u32", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(uint* address, Vector64<uint> value, [ConstantExpected(Max = (byte)1)] byte index);

		public static void StoreSelectedScalar(uint* address, (Vector64<uint> value1, Vector64<uint> value2) value, [ConstantExpected(Max = (byte)1)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
		}

		public static void StoreSelectedScalar(uint* address, (Vector64<uint> value1, Vector64<uint> value2, Vector64<uint> value3) value, [ConstantExpected(Max = (byte)1)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
		}

		public static void StoreSelectedScalar(uint* address, (Vector64<uint> value1, Vector64<uint> value2, Vector64<uint> value3, Vector64<uint> value4) value, [ConstantExpected(Max = (byte)1)] byte index)
		{
			address[0] = value.Item1.GetElement(index);
			address[1] = value.Item2.GetElement(index);
			address[2] = value.Item3.GetElement(index);
			address[3] = value.Item4.GetElement(index);
		}

		[NativeExtern(NativeTarget.C, "vst1q_lane_u64", Header = "il2x_simd.h")]
		public static extern void StoreSelectedScalar(ulong* address, Vector128<ulong> value, [ConstantExpected(Max = (byte)1)] byte index);

		[NativeExtern(NativeTarget.C, "il2x_vst2_u8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip2(byte* address, Vector64<byte> value1, Vector64<byte> value2);

		public static void StoreVectorAndZip(byte* address, (Vector64<byte> Value1, Vector64<byte> Value2) value)
		{
			StoreAndZip2(address, value.Item1, value.Item2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst3_u8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip3(byte* address, Vector64<byte> value1, Vector64<byte> value2, Vector64<byte> value3);

		public static void StoreVectorAndZip(byte* address, (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3) value)
		{
			StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst4_u8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip4(byte* address, Vector64<byte> value1, Vector64<byte> value2, Vector64<byte> value3, Vector64<byte> value4);

		public static void StoreVectorAndZip(byte* address, (Vector64<byte> Value1, Vector64<byte> Value2, Vector64<byte> Value3, Vector64<byte> Value4) value)
		{
			StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst2_s16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip2(short* address, Vector64<short> value1, Vector64<short> value2);

		public static void StoreVectorAndZip(short* address, (Vector64<short> Value1, Vector64<short> Value2) value)
		{
			StoreAndZip2(address, value.Item1, value.Item2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst3_s16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip3(short* address, Vector64<short> value1, Vector64<short> value2, Vector64<short> value3);

		public static void StoreVectorAndZip(short* address, (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3) value)
		{
			StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst4_s16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip4(short* address, Vector64<short> value1, Vector64<short> value2, Vector64<short> value3, Vector64<short> value4);

		public static void StoreVectorAndZip(short* address, (Vector64<short> Value1, Vector64<short> Value2, Vector64<short> Value3, Vector64<short> Value4) value)
		{
			StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst2_s32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip2(int* address, Vector64<int> value1, Vector64<int> value2);

		public static void StoreVectorAndZip(int* address, (Vector64<int> Value1, Vector64<int> Value2) value)
		{
			StoreAndZip2(address, value.Item1, value.Item2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst3_s32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip3(int* address, Vector64<int> value1, Vector64<int> value2, Vector64<int> value3);

		public static void StoreVectorAndZip(int* address, (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3) value)
		{
			StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst4_s32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip4(int* address, Vector64<int> value1, Vector64<int> value2, Vector64<int> value3, Vector64<int> value4);

		public static void StoreVectorAndZip(int* address, (Vector64<int> Value1, Vector64<int> Value2, Vector64<int> Value3, Vector64<int> Value4) value)
		{
			StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst2_s8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip2(sbyte* address, Vector64<sbyte> value1, Vector64<sbyte> value2);

		public static void StoreVectorAndZip(sbyte* address, (Vector64<sbyte> Value1, Vector64<sbyte> Value2) value)
		{
			StoreAndZip2(address, value.Item1, value.Item2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst3_s8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip3(sbyte* address, Vector64<sbyte> value1, Vector64<sbyte> value2, Vector64<sbyte> value3);

		public static void StoreVectorAndZip(sbyte* address, (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3) value)
		{
			StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst4_s8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip4(sbyte* address, Vector64<sbyte> value1, Vector64<sbyte> value2, Vector64<sbyte> value3, Vector64<sbyte> value4);

		public static void StoreVectorAndZip(sbyte* address, (Vector64<sbyte> Value1, Vector64<sbyte> Value2, Vector64<sbyte> Value3, Vector64<sbyte> Value4) value)
		{
			StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst2_f32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip2(float* address, Vector64<float> value1, Vector64<float> value2);

		public static void StoreVectorAndZip(float* address, (Vector64<float> Value1, Vector64<float> Value2) value)
		{
			StoreAndZip2(address, value.Item1, value.Item2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst3_f32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip3(float* address, Vector64<float> value1, Vector64<float> value2, Vector64<float> value3);

		public static void StoreVectorAndZip(float* address, (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3) value)
		{
			StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst4_f32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip4(float* address, Vector64<float> value1, Vector64<float> value2, Vector64<float> value3, Vector64<float> value4);

		public static void StoreVectorAndZip(float* address, (Vector64<float> Value1, Vector64<float> Value2, Vector64<float> Value3, Vector64<float> Value4) value)
		{
			StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst2_u16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip2(ushort* address, Vector64<ushort> value1, Vector64<ushort> value2);

		public static void StoreVectorAndZip(ushort* address, (Vector64<ushort> Value1, Vector64<ushort> Value2) value)
		{
			StoreAndZip2(address, value.Item1, value.Item2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst3_u16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip3(ushort* address, Vector64<ushort> value1, Vector64<ushort> value2, Vector64<ushort> value3);

		public static void StoreVectorAndZip(ushort* address, (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3) value)
		{
			StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst4_u16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip4(ushort* address, Vector64<ushort> value1, Vector64<ushort> value2, Vector64<ushort> value3, Vector64<ushort> value4);

		public static void StoreVectorAndZip(ushort* address, (Vector64<ushort> Value1, Vector64<ushort> Value2, Vector64<ushort> Value3, Vector64<ushort> Value4) value)
		{
			StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst2_u32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip2(uint* address, Vector64<uint> value1, Vector64<uint> value2);

		public static void StoreVectorAndZip(uint* address, (Vector64<uint> Value1, Vector64<uint> Value2) value)
		{
			StoreAndZip2(address, value.Item1, value.Item2);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst3_u32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip3(uint* address, Vector64<uint> value1, Vector64<uint> value2, Vector64<uint> value3);

		public static void StoreVectorAndZip(uint* address, (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3) value)
		{
			StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
		}

		[NativeExtern(NativeTarget.C, "il2x_vst4_u32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip4(uint* address, Vector64<uint> value1, Vector64<uint> value2, Vector64<uint> value3, Vector64<uint> value4);

		public static void StoreVectorAndZip(uint* address, (Vector64<uint> Value1, Vector64<uint> Value2, Vector64<uint> Value3, Vector64<uint> Value4) value)
		{
			StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
		}

		[NativeExtern(NativeTarget.C, "vsub_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> Subtract(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vsub_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> Subtract(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vsub_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> Subtract(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vsub_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> Subtract(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vsub_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Subtract(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vsub_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Subtract(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vsub_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> Subtract(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vsubhn_s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> SubtractHighNarrowingLower(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vsubhn_s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> SubtractHighNarrowingLower(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vsubhn_s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> SubtractHighNarrowingLower(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vsubhn_u16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> SubtractHighNarrowingLower(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vsubhn_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> SubtractHighNarrowingLower(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vsubhn_u64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> SubtractHighNarrowingLower(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vsubhn_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> SubtractHighNarrowingUpper(Vector64<byte> lower, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vsubhn_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> SubtractHighNarrowingUpper(Vector64<short> lower, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vsubhn_high_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> SubtractHighNarrowingUpper(Vector64<int> lower, Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vsubhn_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> SubtractHighNarrowingUpper(Vector64<sbyte> lower, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vsubhn_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> SubtractHighNarrowingUpper(Vector64<ushort> lower, Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vsubhn_high_u64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> SubtractHighNarrowingUpper(Vector64<uint> lower, Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_s16", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> SubtractRoundedHighNarrowingLower(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_s32", Header = "il2x_simd.h")]
		public static extern Vector64<short> SubtractRoundedHighNarrowingLower(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_s64", Header = "il2x_simd.h")]
		public static extern Vector64<int> SubtractRoundedHighNarrowingLower(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_u16", Header = "il2x_simd.h")]
		public static extern Vector64<byte> SubtractRoundedHighNarrowingLower(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_u32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> SubtractRoundedHighNarrowingLower(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_u64", Header = "il2x_simd.h")]
		public static extern Vector64<uint> SubtractRoundedHighNarrowingLower(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> SubtractRoundedHighNarrowingUpper(Vector64<byte> lower, Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<short> SubtractRoundedHighNarrowingUpper(Vector64<short> lower, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_high_s64", Header = "il2x_simd.h")]
		public static extern Vector128<int> SubtractRoundedHighNarrowingUpper(Vector64<int> lower, Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> SubtractRoundedHighNarrowingUpper(Vector64<sbyte> lower, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> SubtractRoundedHighNarrowingUpper(Vector64<ushort> lower, Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vrsubhn_high_u64", Header = "il2x_simd.h")]
		public static extern Vector128<uint> SubtractRoundedHighNarrowingUpper(Vector64<uint> lower, Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "vqsub_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> SubtractSaturate(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vqsub_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> SubtractSaturate(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vqsub_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> SubtractSaturate(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqsub_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> SubtractSaturate(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vqsub_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> SubtractSaturate(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vqsub_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> SubtractSaturate(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vqsub_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> SubtractSaturateScalar(Vector64<long> left, Vector64<long> right);

		[NativeExtern(NativeTarget.C, "vqsub_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> SubtractSaturateScalar(Vector64<ulong> left, Vector64<ulong> right);

		[NativeExtern(NativeTarget.C, "vsub_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> SubtractScalar(Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "vsub_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> SubtractScalar(Vector64<long> left, Vector64<long> right);

		[NativeExtern(NativeTarget.C, "il2x_vsub_f32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> SubtractScalar(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "vsub_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> SubtractScalar(Vector64<ulong> left, Vector64<ulong> right);

		[NativeExtern(NativeTarget.C, "vsubw_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> SubtractWideningLower(Vector128<short> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vsubw_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> SubtractWideningLower(Vector128<int> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vsubw_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> SubtractWideningLower(Vector128<long> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vsubw_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> SubtractWideningLower(Vector128<ushort> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vsubw_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> SubtractWideningLower(Vector128<uint> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vsubw_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> SubtractWideningLower(Vector128<ulong> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vsubl_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> SubtractWideningLower(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "vsubl_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> SubtractWideningLower(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vsubl_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> SubtractWideningLower(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vsubl_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> SubtractWideningLower(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "vsubl_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> SubtractWideningLower(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "vsubl_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> SubtractWideningLower(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "vsubl_high_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> SubtractWideningUpper(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vsubl_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> SubtractWideningUpper(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vsubw_high_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> SubtractWideningUpper(Vector128<short> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vsubw_high_s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> SubtractWideningUpper(Vector128<int> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vsubl_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> SubtractWideningUpper(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vsubw_high_s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> SubtractWideningUpper(Vector128<long> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vsubl_high_s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> SubtractWideningUpper(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vsubw_high_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> SubtractWideningUpper(Vector128<ushort> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "vsubl_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> SubtractWideningUpper(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vsubw_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> SubtractWideningUpper(Vector128<uint> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "vsubl_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> SubtractWideningUpper(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vsubw_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> SubtractWideningUpper(Vector128<ulong> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "vqtbl1_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> VectorTableLookup(Vector128<byte> table, Vector64<byte> byteIndexes);

		[NativeExtern(NativeTarget.C, "il2x_vqtbl1_s8__s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> VectorTableLookup(Vector128<sbyte> table, Vector64<sbyte> byteIndexes);

		[NativeExtern(NativeTarget.C, "il2x_vqtbl2_u8", Header = "il2x_simd.h")]
		private static extern Vector64<byte> Lookup2(Vector128<byte> table1, Vector128<byte> table2, Vector64<byte> byteIndexes);

		public static Vector64<byte> VectorTableLookup((Vector128<byte>, Vector128<byte>) table, Vector64<byte> byteIndexes)
		{
			return Lookup2(table.Item1, table.Item2, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "il2x_vqtbl2_s8", Header = "il2x_simd.h")]
		private static extern Vector64<sbyte> Lookup2(Vector128<sbyte> table1, Vector128<sbyte> table2, Vector64<sbyte> byteIndexes);

		public static Vector64<sbyte> VectorTableLookup((Vector128<sbyte>, Vector128<sbyte>) table, Vector64<sbyte> byteIndexes)
		{
			return Lookup2(table.Item1, table.Item2, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "il2x_vqtbl3_u8", Header = "il2x_simd.h")]
		private static extern Vector64<byte> Lookup3(Vector128<byte> table1, Vector128<byte> table2, Vector128<byte> table3, Vector64<byte> byteIndexes);

		public static Vector64<byte> VectorTableLookup((Vector128<byte>, Vector128<byte>, Vector128<byte>) table, Vector64<byte> byteIndexes)
		{
			return Lookup3(table.Item1, table.Item2, table.Item3, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "il2x_vqtbl3_s8", Header = "il2x_simd.h")]
		private static extern Vector64<sbyte> Lookup3(Vector128<sbyte> table1, Vector128<sbyte> table2, Vector128<sbyte> table3, Vector64<sbyte> byteIndexes);

		public static Vector64<sbyte> VectorTableLookup((Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>) table, Vector64<sbyte> byteIndexes)
		{
			return Lookup3(table.Item1, table.Item2, table.Item3, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "il2x_vqtbl4_u8", Header = "il2x_simd.h")]
		private static extern Vector64<byte> Lookup4(Vector128<byte> table1, Vector128<byte> table2, Vector128<byte> table3, Vector128<byte> table4, Vector64<byte> byteIndexes);

		public static Vector64<byte> VectorTableLookup((Vector128<byte>, Vector128<byte>, Vector128<byte>, Vector128<byte>) table, Vector64<byte> byteIndexes)
		{
			return Lookup4(table.Item1, table.Item2, table.Item3, table.Item4, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "il2x_vqtbl4_s8", Header = "il2x_simd.h")]
		private static extern Vector64<sbyte> Lookup4(Vector128<sbyte> table1, Vector128<sbyte> table2, Vector128<sbyte> table3, Vector128<sbyte> table4, Vector64<sbyte> byteIndexes);

		public static Vector64<sbyte> VectorTableLookup((Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>) table, Vector64<sbyte> byteIndexes)
		{
			return Lookup4(table.Item1, table.Item2, table.Item3, table.Item4, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "vqtbx1_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> VectorTableLookupExtension(Vector64<byte> defaultValues, Vector128<byte> table, Vector64<byte> byteIndexes);

		[NativeExtern(NativeTarget.C, "il2x_vqtbx2_u8", Header = "il2x_simd.h")]
		private static extern Vector64<byte> LookupExtension2(Vector64<byte> defaultValues, Vector128<byte> table1, Vector128<byte> table2, Vector64<byte> byteIndexes);

		public static Vector64<byte> VectorTableLookupExtension(Vector64<byte> defaultValues, (Vector128<byte>, Vector128<byte>) table, Vector64<byte> byteIndexes)
		{
			return LookupExtension2(defaultValues, table.Item1, table.Item2, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "il2x_vqtbx3_u8", Header = "il2x_simd.h")]
		private static extern Vector64<byte> LookupExtension3(Vector64<byte> defaultValues, Vector128<byte> table1, Vector128<byte> table2, Vector128<byte> table3, Vector64<byte> byteIndexes);

		public static Vector64<byte> VectorTableLookupExtension(Vector64<byte> defaultValues, (Vector128<byte>, Vector128<byte>, Vector128<byte>) table, Vector64<byte> byteIndexes)
		{
			return LookupExtension3(defaultValues, table.Item1, table.Item2, table.Item3, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "il2x_vqtbx4_u8", Header = "il2x_simd.h")]
		private static extern Vector64<byte> LookupExtension4(Vector64<byte> defaultValues, Vector128<byte> table1, Vector128<byte> table2, Vector128<byte> table3, Vector128<byte> table4, Vector64<byte> byteIndexes);

		public static Vector64<byte> VectorTableLookupExtension(Vector64<byte> defaultValues, (Vector128<byte>, Vector128<byte>, Vector128<byte>, Vector128<byte>) table, Vector64<byte> byteIndexes)
		{
			return LookupExtension4(defaultValues, table.Item1, table.Item2, table.Item3, table.Item4, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "il2x_vqtbx1_s8__s8_s8_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> VectorTableLookupExtension(Vector64<sbyte> defaultValues, Vector128<sbyte> table, Vector64<sbyte> byteIndexes);

		[NativeExtern(NativeTarget.C, "il2x_vqtbx2_s8", Header = "il2x_simd.h")]
		private static extern Vector64<sbyte> LookupExtension2(Vector64<sbyte> defaultValues, Vector128<sbyte> table1, Vector128<sbyte> table2, Vector64<sbyte> byteIndexes);

		public static Vector64<sbyte> VectorTableLookupExtension(Vector64<sbyte> defaultValues, (Vector128<sbyte>, Vector128<sbyte>) table, Vector64<sbyte> byteIndexes)
		{
			return LookupExtension2(defaultValues, table.Item1, table.Item2, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "il2x_vqtbx3_s8", Header = "il2x_simd.h")]
		private static extern Vector64<sbyte> LookupExtension3(Vector64<sbyte> defaultValues, Vector128<sbyte> table1, Vector128<sbyte> table2, Vector128<sbyte> table3, Vector64<sbyte> byteIndexes);

		public static Vector64<sbyte> VectorTableLookupExtension(Vector64<sbyte> defaultValues, (Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>) table, Vector64<sbyte> byteIndexes)
		{
			return LookupExtension3(defaultValues, table.Item1, table.Item2, table.Item3, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "il2x_vqtbx4_s8", Header = "il2x_simd.h")]
		private static extern Vector64<sbyte> LookupExtension4(Vector64<sbyte> defaultValues, Vector128<sbyte> table1, Vector128<sbyte> table2, Vector128<sbyte> table3, Vector128<sbyte> table4, Vector64<sbyte> byteIndexes);

		public static Vector64<sbyte> VectorTableLookupExtension(Vector64<sbyte> defaultValues, (Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>) table, Vector64<sbyte> byteIndexes)
		{
			return LookupExtension4(defaultValues, table.Item1, table.Item2, table.Item3, table.Item4, byteIndexes);
		}

		[NativeExtern(NativeTarget.C, "veor_u8", Header = "il2x_simd.h")]
		public static extern Vector64<byte> Xor(Vector64<byte> left, Vector64<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_veor_u64__f64_f64", Header = "il2x_simd.h")]
		public static extern Vector64<double> Xor(Vector64<double> left, Vector64<double> right);

		[NativeExtern(NativeTarget.C, "veor_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> Xor(Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "veor_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> Xor(Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "veor_s64", Header = "il2x_simd.h")]
		public static extern Vector64<long> Xor(Vector64<long> left, Vector64<long> right);

		[NativeExtern(NativeTarget.C, "veor_s8", Header = "il2x_simd.h")]
		public static extern Vector64<sbyte> Xor(Vector64<sbyte> left, Vector64<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_veor_u32__f32_f32", Header = "il2x_simd.h")]
		public static extern Vector64<float> Xor(Vector64<float> left, Vector64<float> right);

		[NativeExtern(NativeTarget.C, "veor_u16", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> Xor(Vector64<ushort> left, Vector64<ushort> right);

		[NativeExtern(NativeTarget.C, "veor_u32", Header = "il2x_simd.h")]
		public static extern Vector64<uint> Xor(Vector64<uint> left, Vector64<uint> right);

		[NativeExtern(NativeTarget.C, "veor_u64", Header = "il2x_simd.h")]
		public static extern Vector64<ulong> Xor(Vector64<ulong> left, Vector64<ulong> right);

		[NativeExtern(NativeTarget.C, "vmovl_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ZeroExtendWideningLower(Vector64<byte> value);

		[NativeExtern(NativeTarget.C, "il2x_vmovl_u16__s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> ZeroExtendWideningLower(Vector64<short> value);

		[NativeExtern(NativeTarget.C, "il2x_vmovl_u32__s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> ZeroExtendWideningLower(Vector64<int> value);

		[NativeExtern(NativeTarget.C, "il2x_vmovl_u8__s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> ZeroExtendWideningLower(Vector64<sbyte> value);

		[NativeExtern(NativeTarget.C, "vmovl_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ZeroExtendWideningLower(Vector64<ushort> value);

		[NativeExtern(NativeTarget.C, "vmovl_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ZeroExtendWideningLower(Vector64<uint> value);

		[NativeExtern(NativeTarget.C, "vmovl_high_u8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ZeroExtendWideningUpper(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "il2x_vmovl_high_u16__s16", Header = "il2x_simd.h")]
		public static extern Vector128<int> ZeroExtendWideningUpper(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "il2x_vmovl_high_u32__s32", Header = "il2x_simd.h")]
		public static extern Vector128<long> ZeroExtendWideningUpper(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "il2x_vmovl_high_u8__s8", Header = "il2x_simd.h")]
		public static extern Vector128<short> ZeroExtendWideningUpper(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "vmovl_high_u16", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ZeroExtendWideningUpper(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "vmovl_high_u32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ZeroExtendWideningUpper(Vector128<uint> value);

		public new abstract partial class Arm64
		{
			[NativeExtern(NativeTarget.C, "il2x_vcagtq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> AbsoluteCompareGreaterThan(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcageq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> AbsoluteCompareGreaterThanOrEqual(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcage_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> AbsoluteCompareGreaterThanOrEqualScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcages_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> AbsoluteCompareGreaterThanOrEqualScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "il2x_vcagt_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> AbsoluteCompareGreaterThanScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcagts_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> AbsoluteCompareGreaterThanScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "il2x_vcaltq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> AbsoluteCompareLessThan(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcaleq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> AbsoluteCompareLessThanOrEqual(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcale_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> AbsoluteCompareLessThanOrEqualScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcales_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> AbsoluteCompareLessThanOrEqualScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "il2x_vcalt_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> AbsoluteCompareLessThanScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcalts_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> AbsoluteCompareLessThanScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vabd_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> AbsoluteDifferenceScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vabds_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> AbsoluteDifferenceScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vqabsq_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> AbsSaturate(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "il2x_vqabsh_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> AbsSaturateScalar(Vector64<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vqabss_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> AbsSaturateScalar(Vector64<int> value);

			[NativeExtern(NativeTarget.C, "il2x_vqabsd_s64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<long> AbsSaturateScalar(Vector64<long> value);

			[NativeExtern(NativeTarget.C, "il2x_vqabsb_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> AbsSaturateScalar(Vector64<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_vabs_s64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> AbsScalar(Vector64<long> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddvq_u8__u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> AddAcross(Vector128<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddvq_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> AddAcross(Vector128<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddvq_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> AddAcross(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddvq_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> AddAcross(Vector128<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddvq_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> AddAcross(Vector128<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddvq_u32__u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> AddAcross(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddv_u8__u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> AddAcross(Vector64<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddv_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> AddAcross(Vector64<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddv_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> AddAcross(Vector64<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddv_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> AddAcross(Vector64<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddlvq_u8__u8", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> AddAcrossWidening(Vector128<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddlvq_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<int> AddAcrossWidening(Vector128<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddlvq_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<long> AddAcrossWidening(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddlvq_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<short> AddAcrossWidening(Vector128<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddlvq_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<uint> AddAcrossWidening(Vector128<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddlvq_u32__u32", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> AddAcrossWidening(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddlv_u8__u8", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> AddAcrossWidening(Vector64<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddlv_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<int> AddAcrossWidening(Vector64<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddlv_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<short> AddAcrossWidening(Vector64<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_vaddlv_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<uint> AddAcrossWidening(Vector64<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_vpaddd_f64__f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> AddPairwiseScalar(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "il2x_vpaddd_s64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<long> AddPairwiseScalar(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "il2x_vpaddd_u64__u64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> AddPairwiseScalar(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "il2x_vpadds_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> AddPairwiseScalar(Vector64<float> value);

			[NativeExtern(NativeTarget.C, "vsqaddq_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> AddSaturate(Vector128<byte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "vuqaddq_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> AddSaturate(Vector128<short> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "vuqaddq_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> AddSaturate(Vector128<int> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "vuqaddq_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> AddSaturate(Vector128<long> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "vuqaddq_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> AddSaturate(Vector128<sbyte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "vsqaddq_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> AddSaturate(Vector128<ushort> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "vsqaddq_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> AddSaturate(Vector128<uint> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "vsqaddq_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> AddSaturate(Vector128<ulong> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vsqadd_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> AddSaturate(Vector64<byte> left, Vector64<sbyte> right);

			[NativeExtern(NativeTarget.C, "vuqadd_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> AddSaturate(Vector64<short> left, Vector64<ushort> right);

			[NativeExtern(NativeTarget.C, "vuqadd_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> AddSaturate(Vector64<int> left, Vector64<uint> right);

			[NativeExtern(NativeTarget.C, "vuqadd_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> AddSaturate(Vector64<sbyte> left, Vector64<byte> right);

			[NativeExtern(NativeTarget.C, "vsqadd_u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> AddSaturate(Vector64<ushort> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "vsqadd_u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> AddSaturate(Vector64<uint> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "il2x_vqaddb_u8__u8_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> AddSaturateScalar(Vector64<byte> left, Vector64<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_vsqaddb_u8__u8_s8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> AddSaturateScalar(Vector64<byte> left, Vector64<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_vqaddh_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> AddSaturateScalar(Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "il2x_vuqaddh_s16__s16_u16", Header = "il2x_simd.h")]
			public static extern Vector64<short> AddSaturateScalar(Vector64<short> left, Vector64<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_vqadds_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> AddSaturateScalar(Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "il2x_vuqadds_s32__s32_u32", Header = "il2x_simd.h")]
			public static extern Vector64<int> AddSaturateScalar(Vector64<int> left, Vector64<uint> right);

			[NativeExtern(NativeTarget.C, "vuqadd_s64", Header = "il2x_simd.h")]
			public static extern Vector64<long> AddSaturateScalar(Vector64<long> left, Vector64<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vuqaddb_s8__s8_u8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> AddSaturateScalar(Vector64<sbyte> left, Vector64<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_vqaddb_s8__s8_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> AddSaturateScalar(Vector64<sbyte> left, Vector64<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_vsqaddh_u16__u16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> AddSaturateScalar(Vector64<ushort> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "il2x_vqaddh_u16__u16_u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> AddSaturateScalar(Vector64<ushort> left, Vector64<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_vsqadds_u32__u32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> AddSaturateScalar(Vector64<uint> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "il2x_vqadds_u32__u32_u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> AddSaturateScalar(Vector64<uint> left, Vector64<uint> right);

			[NativeExtern(NativeTarget.C, "vsqadd_u64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> AddSaturateScalar(Vector64<ulong> left, Vector64<long> right);

			[NativeExtern(NativeTarget.C, "il2x_vceq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> CompareEqualScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vceq_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector64<long> CompareEqualScalar(Vector64<long> left, Vector64<long> right);

			[NativeExtern(NativeTarget.C, "il2x_vceqs_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> CompareEqualScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vceq_u64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> CompareEqualScalar(Vector64<ulong> left, Vector64<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vcge_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> CompareGreaterThanOrEqualScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcge_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector64<long> CompareGreaterThanOrEqualScalar(Vector64<long> left, Vector64<long> right);

			[NativeExtern(NativeTarget.C, "il2x_vcges_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> CompareGreaterThanOrEqualScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vcge_u64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> CompareGreaterThanOrEqualScalar(Vector64<ulong> left, Vector64<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vcgt_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> CompareGreaterThanScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcgt_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector64<long> CompareGreaterThanScalar(Vector64<long> left, Vector64<long> right);

			[NativeExtern(NativeTarget.C, "il2x_vcgts_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> CompareGreaterThanScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vcgt_u64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> CompareGreaterThanScalar(Vector64<ulong> left, Vector64<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vcle_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> CompareLessThanOrEqualScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vcle_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector64<long> CompareLessThanOrEqualScalar(Vector64<long> left, Vector64<long> right);

			[NativeExtern(NativeTarget.C, "il2x_vcles_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> CompareLessThanOrEqualScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vcle_u64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> CompareLessThanOrEqualScalar(Vector64<ulong> left, Vector64<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vclt_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> CompareLessThanScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vclt_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector64<long> CompareLessThanScalar(Vector64<long> left, Vector64<long> right);

			[NativeExtern(NativeTarget.C, "il2x_vclts_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> CompareLessThanScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vclt_u64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> CompareLessThanScalar(Vector64<ulong> left, Vector64<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vtstq_u64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> CompareTest(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vtstq_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareTest(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "vtstq_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareTest(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_vtst_u64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> CompareTestScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vtst_s64__s64_s64", Header = "il2x_simd.h")]
			public static extern Vector64<long> CompareTestScalar(Vector64<long> left, Vector64<long> right);

			[NativeExtern(NativeTarget.C, "vtst_u64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> CompareTestScalar(Vector64<ulong> left, Vector64<ulong> right);

			[NativeExtern(NativeTarget.C, "vcvt_f64_f32", Header = "il2x_simd.h")]
			public static extern Vector128<double> ConvertToDouble(Vector64<float> value);

			[NativeExtern(NativeTarget.C, "vcvt_f64_s64", Header = "il2x_simd.h")]
			public static extern Vector64<double> ConvertToDoubleScalar(Vector64<long> value);

			[NativeExtern(NativeTarget.C, "vcvt_f64_u64", Header = "il2x_simd.h")]
			public static extern Vector64<double> ConvertToDoubleScalar(Vector64<ulong> value);

			[NativeExtern(NativeTarget.C, "vcvt_high_f64_f32", Header = "il2x_simd.h")]
			public static extern Vector128<double> ConvertToDoubleUpper(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "vcvtaq_s64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ConvertToInt64RoundAwayFromZero(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvta_s64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<long> ConvertToInt64RoundAwayFromZeroScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "vcvtn_s64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<long> ConvertToInt64RoundToEvenScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "vcvtmq_s64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ConvertToInt64RoundToNegativeInfinity(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvtm_s64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<long> ConvertToInt64RoundToNegativeInfinityScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "vcvtpq_s64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ConvertToInt64RoundToPositiveInfinity(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvtp_s64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<long> ConvertToInt64RoundToPositiveInfinityScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "vcvt_s64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<long> ConvertToInt64RoundToZeroScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "vcvt_f32_f64", Header = "il2x_simd.h")]
			public static extern Vector64<float> ConvertToSingleLower(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvtx_f32_f64", Header = "il2x_simd.h")]
			public static extern Vector64<float> ConvertToSingleRoundToOddLower(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvtx_high_f32_f64", Header = "il2x_simd.h")]
			public static extern Vector128<float> ConvertToSingleRoundToOddUpper(Vector64<float> lower, Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvt_high_f32_f64", Header = "il2x_simd.h")]
			public static extern Vector128<float> ConvertToSingleUpper(Vector64<float> lower, Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvtaq_u64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ConvertToUInt64RoundAwayFromZero(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvta_u64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> ConvertToUInt64RoundAwayFromZeroScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "vcvtnq_u64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ConvertToUInt64RoundToEven(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvtn_u64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> ConvertToUInt64RoundToEvenScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "vcvtmq_u64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ConvertToUInt64RoundToNegativeInfinity(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvtm_u64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> ConvertToUInt64RoundToNegativeInfinityScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "vcvtpq_u64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ConvertToUInt64RoundToPositiveInfinity(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "vcvtp_u64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> ConvertToUInt64RoundToPositiveInfinityScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "vcvt_u64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<ulong> ConvertToUInt64RoundToZeroScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "vdiv_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> Divide(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vdupq_laneq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> DuplicateSelectedScalarToVector128(Vector128<double> value, [ConstantExpected(Max = (byte)1)] byte index);

			[NativeExtern(NativeTarget.C, "vdupq_laneq_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> DuplicateSelectedScalarToVector128(Vector128<long> value, [ConstantExpected(Max = (byte)1)] byte index);

			[NativeExtern(NativeTarget.C, "vdupq_laneq_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> DuplicateSelectedScalarToVector128(Vector128<ulong> value, [ConstantExpected(Max = (byte)1)] byte index);

			[NativeExtern(NativeTarget.C, "il2x_vqmovnh_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ExtractNarrowingSaturateScalar(Vector64<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vqmovns_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<short> ExtractNarrowingSaturateScalar(Vector64<int> value);

			[NativeExtern(NativeTarget.C, "il2x_vqmovnd_s64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<int> ExtractNarrowingSaturateScalar(Vector64<long> value);

			[NativeExtern(NativeTarget.C, "il2x_vqmovnh_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ExtractNarrowingSaturateScalar(Vector64<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_vqmovns_u32__u32", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ExtractNarrowingSaturateScalar(Vector64<uint> value);

			[NativeExtern(NativeTarget.C, "il2x_vqmovnd_u64__u64", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ExtractNarrowingSaturateScalar(Vector64<ulong> value);

			[NativeExtern(NativeTarget.C, "il2x_vqmovunh_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ExtractNarrowingSaturateUnsignedScalar(Vector64<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vqmovuns_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ExtractNarrowingSaturateUnsignedScalar(Vector64<int> value);

			[NativeExtern(NativeTarget.C, "il2x_vqmovund_s64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ExtractNarrowingSaturateUnsignedScalar(Vector64<long> value);

			[NativeExtern(NativeTarget.C, "il2x_vfmaq_n_f64__f64_f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> FusedMultiplyAddByScalar(Vector128<double> addend, Vector128<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vfmaq_n_f32__f32_f32_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> FusedMultiplyAddByScalar(Vector128<float> addend, Vector128<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "il2x_vfma_n_f32__f32_f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> FusedMultiplyAddByScalar(Vector64<float> addend, Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vfmaq_laneq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> FusedMultiplyAddBySelectedScalar(Vector128<double> addend, Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vfmaq_laneq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> FusedMultiplyAddBySelectedScalar(Vector128<float> addend, Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vfmaq_lane_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> FusedMultiplyAddBySelectedScalar(Vector128<float> addend, Vector128<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vfma_laneq_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> FusedMultiplyAddBySelectedScalar(Vector64<float> addend, Vector64<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vfma_lane_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> FusedMultiplyAddBySelectedScalar(Vector64<float> addend, Vector64<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vfmad_laneq_f64__f64_f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> FusedMultiplyAddScalarBySelectedScalar(Vector64<double> addend, Vector64<double> left, Vector128<double> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vfmas_laneq_f32__f32_f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> FusedMultiplyAddScalarBySelectedScalar(Vector64<float> addend, Vector64<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vfmas_lane_f32__f32_f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> FusedMultiplyAddScalarBySelectedScalar(Vector64<float> addend, Vector64<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vfmsq_n_f64__f64_f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> FusedMultiplySubtractByScalar(Vector128<double> minuend, Vector128<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vfmsq_n_f32__f32_f32_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> FusedMultiplySubtractByScalar(Vector128<float> minuend, Vector128<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "il2x_vfms_n_f32__f32_f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> FusedMultiplySubtractByScalar(Vector64<float> minuend, Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vfmsq_laneq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> FusedMultiplySubtractBySelectedScalar(Vector128<double> minuend, Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vfmsq_laneq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> FusedMultiplySubtractBySelectedScalar(Vector128<float> minuend, Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vfmsq_lane_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> FusedMultiplySubtractBySelectedScalar(Vector128<float> minuend, Vector128<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vfms_laneq_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> FusedMultiplySubtractBySelectedScalar(Vector64<float> minuend, Vector64<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vfms_lane_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> FusedMultiplySubtractBySelectedScalar(Vector64<float> minuend, Vector64<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vfmsd_laneq_f64__f64_f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> FusedMultiplySubtractScalarBySelectedScalar(Vector64<double> minuend, Vector64<double> left, Vector128<double> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vfmss_laneq_f32__f32_f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> FusedMultiplySubtractScalarBySelectedScalar(Vector64<float> minuend, Vector64<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vfmss_lane_f32__f32_f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> FusedMultiplySubtractScalarBySelectedScalar(Vector64<float> minuend, Vector64<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_laneq_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> InsertSelectedScalar(Vector128<byte> result, [ConstantExpected(Max = (byte)15)] byte resultIndex, Vector128<byte> value, [ConstantExpected(Max = (byte)15)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_lane_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> InsertSelectedScalar(Vector128<byte> result, [ConstantExpected(Max = (byte)15)] byte resultIndex, Vector64<byte> value, [ConstantExpected(Max = (byte)7)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_laneq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> InsertSelectedScalar(Vector128<double> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector128<double> value, [ConstantExpected(Max = (byte)1)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_laneq_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> InsertSelectedScalar(Vector128<short> result, [ConstantExpected(Max = (byte)7)] byte resultIndex, Vector128<short> value, [ConstantExpected(Max = (byte)7)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_lane_s16", Header = "il2x_simd.h")]
			public static extern Vector128<short> InsertSelectedScalar(Vector128<short> result, [ConstantExpected(Max = (byte)7)] byte resultIndex, Vector64<short> value, [ConstantExpected(Max = (byte)3)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_laneq_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> InsertSelectedScalar(Vector128<int> result, [ConstantExpected(Max = (byte)3)] byte resultIndex, Vector128<int> value, [ConstantExpected(Max = (byte)3)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_lane_s32", Header = "il2x_simd.h")]
			public static extern Vector128<int> InsertSelectedScalar(Vector128<int> result, [ConstantExpected(Max = (byte)3)] byte resultIndex, Vector64<int> value, [ConstantExpected(Max = (byte)1)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_laneq_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> InsertSelectedScalar(Vector128<long> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector128<long> value, [ConstantExpected(Max = (byte)1)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_laneq_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> InsertSelectedScalar(Vector128<sbyte> result, [ConstantExpected(Max = (byte)15)] byte resultIndex, Vector128<sbyte> value, [ConstantExpected(Max = (byte)15)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_lane_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> InsertSelectedScalar(Vector128<sbyte> result, [ConstantExpected(Max = (byte)15)] byte resultIndex, Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_laneq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> InsertSelectedScalar(Vector128<float> result, [ConstantExpected(Max = (byte)3)] byte resultIndex, Vector128<float> value, [ConstantExpected(Max = (byte)3)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_lane_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> InsertSelectedScalar(Vector128<float> result, [ConstantExpected(Max = (byte)3)] byte resultIndex, Vector64<float> value, [ConstantExpected(Max = (byte)1)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_laneq_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> InsertSelectedScalar(Vector128<ushort> result, [ConstantExpected(Max = (byte)7)] byte resultIndex, Vector128<ushort> value, [ConstantExpected(Max = (byte)7)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_lane_u16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> InsertSelectedScalar(Vector128<ushort> result, [ConstantExpected(Max = (byte)7)] byte resultIndex, Vector64<ushort> value, [ConstantExpected(Max = (byte)3)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_laneq_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> InsertSelectedScalar(Vector128<uint> result, [ConstantExpected(Max = (byte)3)] byte resultIndex, Vector128<uint> value, [ConstantExpected(Max = (byte)3)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_lane_u32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> InsertSelectedScalar(Vector128<uint> result, [ConstantExpected(Max = (byte)3)] byte resultIndex, Vector64<uint> value, [ConstantExpected(Max = (byte)1)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopyq_laneq_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> InsertSelectedScalar(Vector128<ulong> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector128<ulong> value, [ConstantExpected(Max = (byte)1)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_laneq_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> InsertSelectedScalar(Vector64<byte> result, [ConstantExpected(Max = (byte)7)] byte resultIndex, Vector128<byte> value, [ConstantExpected(Max = (byte)15)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_lane_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> InsertSelectedScalar(Vector64<byte> result, [ConstantExpected(Max = (byte)7)] byte resultIndex, Vector64<byte> value, [ConstantExpected(Max = (byte)7)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_laneq_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> InsertSelectedScalar(Vector64<short> result, [ConstantExpected(Max = (byte)3)] byte resultIndex, Vector128<short> value, [ConstantExpected(Max = (byte)7)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_lane_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> InsertSelectedScalar(Vector64<short> result, [ConstantExpected(Max = (byte)3)] byte resultIndex, Vector64<short> value, [ConstantExpected(Max = (byte)3)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_laneq_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> InsertSelectedScalar(Vector64<int> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector128<int> value, [ConstantExpected(Max = (byte)3)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_lane_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> InsertSelectedScalar(Vector64<int> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector64<int> value, [ConstantExpected(Max = (byte)1)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_laneq_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> InsertSelectedScalar(Vector64<sbyte> result, [ConstantExpected(Max = (byte)7)] byte resultIndex, Vector128<sbyte> value, [ConstantExpected(Max = (byte)15)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_lane_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> InsertSelectedScalar(Vector64<sbyte> result, [ConstantExpected(Max = (byte)7)] byte resultIndex, Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_laneq_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> InsertSelectedScalar(Vector64<float> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector128<float> value, [ConstantExpected(Max = (byte)3)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_lane_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> InsertSelectedScalar(Vector64<float> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector64<float> value, [ConstantExpected(Max = (byte)1)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_laneq_u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> InsertSelectedScalar(Vector64<ushort> result, [ConstantExpected(Max = (byte)3)] byte resultIndex, Vector128<ushort> value, [ConstantExpected(Max = (byte)7)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_lane_u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> InsertSelectedScalar(Vector64<ushort> result, [ConstantExpected(Max = (byte)3)] byte resultIndex, Vector64<ushort> value, [ConstantExpected(Max = (byte)3)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_laneq_u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> InsertSelectedScalar(Vector64<uint> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector128<uint> value, [ConstantExpected(Max = (byte)3)] byte valueIndex);

			[NativeExtern(NativeTarget.C, "vcopy_lane_u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> InsertSelectedScalar(Vector64<uint> result, [ConstantExpected(Max = (byte)1)] byte resultIndex, Vector64<uint> value, [ConstantExpected(Max = (byte)1)] byte valueIndex);

			public static (Vector128<byte> Value1, Vector128<byte> Value2) Load2xVector128(byte* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 16));
			}

			public static (Vector128<double> Value1, Vector128<double> Value2) Load2xVector128(double* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2));
			}

			public static (Vector128<short> Value1, Vector128<short> Value2) Load2xVector128(short* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 8));
			}

			public static (Vector128<int> Value1, Vector128<int> Value2) Load2xVector128(int* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4));
			}

			public static (Vector128<long> Value1, Vector128<long> Value2) Load2xVector128(long* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2));
			}

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2) Load2xVector128(sbyte* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 16));
			}

			public static (Vector128<float> Value1, Vector128<float> Value2) Load2xVector128(float* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4));
			}

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2) Load2xVector128(ushort* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 8));
			}

			public static (Vector128<uint> Value1, Vector128<uint> Value2) Load2xVector128(uint* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4));
			}

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2) Load2xVector128(ulong* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2));
			}

			[NativeExtern(NativeTarget.C, "il2x_vld2q_u8", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip2(byte* address, Vector128<byte>* value1, Vector128<byte>* value2);

			public static (Vector128<byte> Value1, Vector128<byte> Value2) Load2xVector128AndUnzip(byte* address)
			{
				Vector128<byte> value1, value2;
				LoadAndUnzip2(address, &value1, &value2);
				return (value1, value2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld2q_f64", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip2(double* address, Vector128<double>* value1, Vector128<double>* value2);

			public static (Vector128<double> Value1, Vector128<double> Value2) Load2xVector128AndUnzip(double* address)
			{
				Vector128<double> value1, value2;
				LoadAndUnzip2(address, &value1, &value2);
				return (value1, value2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld2q_s16", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip2(short* address, Vector128<short>* value1, Vector128<short>* value2);

			public static (Vector128<short> Value1, Vector128<short> Value2) Load2xVector128AndUnzip(short* address)
			{
				Vector128<short> value1, value2;
				LoadAndUnzip2(address, &value1, &value2);
				return (value1, value2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld2q_s32", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip2(int* address, Vector128<int>* value1, Vector128<int>* value2);

			public static (Vector128<int> Value1, Vector128<int> Value2) Load2xVector128AndUnzip(int* address)
			{
				Vector128<int> value1, value2;
				LoadAndUnzip2(address, &value1, &value2);
				return (value1, value2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld2q_s64", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip2(long* address, Vector128<long>* value1, Vector128<long>* value2);

			public static (Vector128<long> Value1, Vector128<long> Value2) Load2xVector128AndUnzip(long* address)
			{
				Vector128<long> value1, value2;
				LoadAndUnzip2(address, &value1, &value2);
				return (value1, value2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld2q_s8", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip2(sbyte* address, Vector128<sbyte>* value1, Vector128<sbyte>* value2);

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2) Load2xVector128AndUnzip(sbyte* address)
			{
				Vector128<sbyte> value1, value2;
				LoadAndUnzip2(address, &value1, &value2);
				return (value1, value2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld2q_f32", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip2(float* address, Vector128<float>* value1, Vector128<float>* value2);

			public static (Vector128<float> Value1, Vector128<float> Value2) Load2xVector128AndUnzip(float* address)
			{
				Vector128<float> value1, value2;
				LoadAndUnzip2(address, &value1, &value2);
				return (value1, value2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld2q_u16", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip2(ushort* address, Vector128<ushort>* value1, Vector128<ushort>* value2);

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2) Load2xVector128AndUnzip(ushort* address)
			{
				Vector128<ushort> value1, value2;
				LoadAndUnzip2(address, &value1, &value2);
				return (value1, value2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld2q_u32", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip2(uint* address, Vector128<uint>* value1, Vector128<uint>* value2);

			public static (Vector128<uint> Value1, Vector128<uint> Value2) Load2xVector128AndUnzip(uint* address)
			{
				Vector128<uint> value1, value2;
				LoadAndUnzip2(address, &value1, &value2);
				return (value1, value2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld2q_u64", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip2(ulong* address, Vector128<ulong>* value1, Vector128<ulong>* value2);

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2) Load2xVector128AndUnzip(ulong* address)
			{
				Vector128<ulong> value1, value2;
				LoadAndUnzip2(address, &value1, &value2);
				return (value1, value2);
			}

			public static (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3) Load3xVector128(byte* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 16), AdvSimd.LoadVector128(address + 32));
			}

			public static (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3) Load3xVector128(double* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2), AdvSimd.LoadVector128(address + 4));
			}

			public static (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3) Load3xVector128(short* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 8), AdvSimd.LoadVector128(address + 16));
			}

			public static (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3) Load3xVector128(int* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4), AdvSimd.LoadVector128(address + 8));
			}

			public static (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3) Load3xVector128(long* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2), AdvSimd.LoadVector128(address + 4));
			}

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3) Load3xVector128(sbyte* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 16), AdvSimd.LoadVector128(address + 32));
			}

			public static (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3) Load3xVector128(float* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4), AdvSimd.LoadVector128(address + 8));
			}

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3) Load3xVector128(ushort* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 8), AdvSimd.LoadVector128(address + 16));
			}

			public static (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3) Load3xVector128(uint* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4), AdvSimd.LoadVector128(address + 8));
			}

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3) Load3xVector128(ulong* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2), AdvSimd.LoadVector128(address + 4));
			}

			[NativeExtern(NativeTarget.C, "il2x_vld3q_u8", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip3(byte* address, Vector128<byte>* value1, Vector128<byte>* value2, Vector128<byte>* value3);

			public static (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3) Load3xVector128AndUnzip(byte* address)
			{
				Vector128<byte> value1, value2, value3;
				LoadAndUnzip3(address, &value1, &value2, &value3);
				return (value1, value2, value3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld3q_f64", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip3(double* address, Vector128<double>* value1, Vector128<double>* value2, Vector128<double>* value3);

			public static (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3) Load3xVector128AndUnzip(double* address)
			{
				Vector128<double> value1, value2, value3;
				LoadAndUnzip3(address, &value1, &value2, &value3);
				return (value1, value2, value3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld3q_s16", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip3(short* address, Vector128<short>* value1, Vector128<short>* value2, Vector128<short>* value3);

			public static (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3) Load3xVector128AndUnzip(short* address)
			{
				Vector128<short> value1, value2, value3;
				LoadAndUnzip3(address, &value1, &value2, &value3);
				return (value1, value2, value3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld3q_s32", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip3(int* address, Vector128<int>* value1, Vector128<int>* value2, Vector128<int>* value3);

			public static (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3) Load3xVector128AndUnzip(int* address)
			{
				Vector128<int> value1, value2, value3;
				LoadAndUnzip3(address, &value1, &value2, &value3);
				return (value1, value2, value3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld3q_s64", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip3(long* address, Vector128<long>* value1, Vector128<long>* value2, Vector128<long>* value3);

			public static (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3) Load3xVector128AndUnzip(long* address)
			{
				Vector128<long> value1, value2, value3;
				LoadAndUnzip3(address, &value1, &value2, &value3);
				return (value1, value2, value3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld3q_s8", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip3(sbyte* address, Vector128<sbyte>* value1, Vector128<sbyte>* value2, Vector128<sbyte>* value3);

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3) Load3xVector128AndUnzip(sbyte* address)
			{
				Vector128<sbyte> value1, value2, value3;
				LoadAndUnzip3(address, &value1, &value2, &value3);
				return (value1, value2, value3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld3q_f32", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip3(float* address, Vector128<float>* value1, Vector128<float>* value2, Vector128<float>* value3);

			public static (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3) Load3xVector128AndUnzip(float* address)
			{
				Vector128<float> value1, value2, value3;
				LoadAndUnzip3(address, &value1, &value2, &value3);
				return (value1, value2, value3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld3q_u16", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip3(ushort* address, Vector128<ushort>* value1, Vector128<ushort>* value2, Vector128<ushort>* value3);

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3) Load3xVector128AndUnzip(ushort* address)
			{
				Vector128<ushort> value1, value2, value3;
				LoadAndUnzip3(address, &value1, &value2, &value3);
				return (value1, value2, value3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld3q_u32", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip3(uint* address, Vector128<uint>* value1, Vector128<uint>* value2, Vector128<uint>* value3);

			public static (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3) Load3xVector128AndUnzip(uint* address)
			{
				Vector128<uint> value1, value2, value3;
				LoadAndUnzip3(address, &value1, &value2, &value3);
				return (value1, value2, value3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld3q_u64", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip3(ulong* address, Vector128<ulong>* value1, Vector128<ulong>* value2, Vector128<ulong>* value3);

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3) Load3xVector128AndUnzip(ulong* address)
			{
				Vector128<ulong> value1, value2, value3;
				LoadAndUnzip3(address, &value1, &value2, &value3);
				return (value1, value2, value3);
			}

			public static (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3, Vector128<byte> Value4) Load4xVector128(byte* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 16), AdvSimd.LoadVector128(address + 32), AdvSimd.LoadVector128(address + 48));
			}

			public static (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3, Vector128<double> Value4) Load4xVector128(double* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2), AdvSimd.LoadVector128(address + 4), AdvSimd.LoadVector128(address + 6));
			}

			public static (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3, Vector128<short> Value4) Load4xVector128(short* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 8), AdvSimd.LoadVector128(address + 16), AdvSimd.LoadVector128(address + 24));
			}

			public static (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3, Vector128<int> Value4) Load4xVector128(int* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4), AdvSimd.LoadVector128(address + 8), AdvSimd.LoadVector128(address + 12));
			}

			public static (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3, Vector128<long> Value4) Load4xVector128(long* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2), AdvSimd.LoadVector128(address + 4), AdvSimd.LoadVector128(address + 6));
			}

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3, Vector128<sbyte> Value4) Load4xVector128(sbyte* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 16), AdvSimd.LoadVector128(address + 32), AdvSimd.LoadVector128(address + 48));
			}

			public static (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3, Vector128<float> Value4) Load4xVector128(float* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4), AdvSimd.LoadVector128(address + 8), AdvSimd.LoadVector128(address + 12));
			}

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3, Vector128<ushort> Value4) Load4xVector128(ushort* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 8), AdvSimd.LoadVector128(address + 16), AdvSimd.LoadVector128(address + 24));
			}

			public static (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3, Vector128<uint> Value4) Load4xVector128(uint* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4), AdvSimd.LoadVector128(address + 8), AdvSimd.LoadVector128(address + 12));
			}

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3, Vector128<ulong> Value4) Load4xVector128(ulong* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2), AdvSimd.LoadVector128(address + 4), AdvSimd.LoadVector128(address + 6));
			}

			[NativeExtern(NativeTarget.C, "il2x_vld4q_u8", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip4(byte* address, Vector128<byte>* value1, Vector128<byte>* value2, Vector128<byte>* value3, Vector128<byte>* value4);

			public static (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3, Vector128<byte> Value4) Load4xVector128AndUnzip(byte* address)
			{
				Vector128<byte> value1, value2, value3, value4;
				LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
				return (value1, value2, value3, value4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld4q_f64", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip4(double* address, Vector128<double>* value1, Vector128<double>* value2, Vector128<double>* value3, Vector128<double>* value4);

			public static (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3, Vector128<double> Value4) Load4xVector128AndUnzip(double* address)
			{
				Vector128<double> value1, value2, value3, value4;
				LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
				return (value1, value2, value3, value4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld4q_s16", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip4(short* address, Vector128<short>* value1, Vector128<short>* value2, Vector128<short>* value3, Vector128<short>* value4);

			public static (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3, Vector128<short> Value4) Load4xVector128AndUnzip(short* address)
			{
				Vector128<short> value1, value2, value3, value4;
				LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
				return (value1, value2, value3, value4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld4q_s32", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip4(int* address, Vector128<int>* value1, Vector128<int>* value2, Vector128<int>* value3, Vector128<int>* value4);

			public static (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3, Vector128<int> Value4) Load4xVector128AndUnzip(int* address)
			{
				Vector128<int> value1, value2, value3, value4;
				LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
				return (value1, value2, value3, value4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld4q_s64", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip4(long* address, Vector128<long>* value1, Vector128<long>* value2, Vector128<long>* value3, Vector128<long>* value4);

			public static (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3, Vector128<long> Value4) Load4xVector128AndUnzip(long* address)
			{
				Vector128<long> value1, value2, value3, value4;
				LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
				return (value1, value2, value3, value4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld4q_s8", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip4(sbyte* address, Vector128<sbyte>* value1, Vector128<sbyte>* value2, Vector128<sbyte>* value3, Vector128<sbyte>* value4);

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3, Vector128<sbyte> Value4) Load4xVector128AndUnzip(sbyte* address)
			{
				Vector128<sbyte> value1, value2, value3, value4;
				LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
				return (value1, value2, value3, value4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld4q_f32", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip4(float* address, Vector128<float>* value1, Vector128<float>* value2, Vector128<float>* value3, Vector128<float>* value4);

			public static (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3, Vector128<float> Value4) Load4xVector128AndUnzip(float* address)
			{
				Vector128<float> value1, value2, value3, value4;
				LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
				return (value1, value2, value3, value4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld4q_u16", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip4(ushort* address, Vector128<ushort>* value1, Vector128<ushort>* value2, Vector128<ushort>* value3, Vector128<ushort>* value4);

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3, Vector128<ushort> Value4) Load4xVector128AndUnzip(ushort* address)
			{
				Vector128<ushort> value1, value2, value3, value4;
				LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
				return (value1, value2, value3, value4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld4q_u32", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip4(uint* address, Vector128<uint>* value1, Vector128<uint>* value2, Vector128<uint>* value3, Vector128<uint>* value4);

			public static (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3, Vector128<uint> Value4) Load4xVector128AndUnzip(uint* address)
			{
				Vector128<uint> value1, value2, value3, value4;
				LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
				return (value1, value2, value3, value4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vld4q_u64", Header = "il2x_simd.h")]
			private static extern void LoadAndUnzip4(ulong* address, Vector128<ulong>* value1, Vector128<ulong>* value2, Vector128<ulong>* value3, Vector128<ulong>* value4);

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3, Vector128<ulong> Value4) Load4xVector128AndUnzip(ulong* address)
			{
				Vector128<ulong> value1, value2, value3, value4;
				LoadAndUnzip4(address, &value1, &value2, &value3, &value4);
				return (value1, value2, value3, value4);
			}

			public static (Vector128<byte> Value1, Vector128<byte> Value2) LoadAndInsertScalar((Vector128<byte>, Vector128<byte>) values, [ConstantExpected(Max = (byte)15)] byte index, byte* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
			}

			public static (Vector128<double> Value1, Vector128<double> Value2) LoadAndInsertScalar((Vector128<double>, Vector128<double>) values, [ConstantExpected(Max = (byte)1)] byte index, double* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
			}

			public static (Vector128<short> Value1, Vector128<short> Value2) LoadAndInsertScalar((Vector128<short>, Vector128<short>) values, [ConstantExpected(Max = (byte)7)] byte index, short* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
			}

			public static (Vector128<int> Value1, Vector128<int> Value2) LoadAndInsertScalar((Vector128<int>, Vector128<int>) values, [ConstantExpected(Max = (byte)3)] byte index, int* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
			}

			public static (Vector128<long> Value1, Vector128<long> Value2) LoadAndInsertScalar((Vector128<long>, Vector128<long>) values, [ConstantExpected(Max = (byte)1)] byte index, long* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
			}

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2) LoadAndInsertScalar((Vector128<sbyte>, Vector128<sbyte>) values, [ConstantExpected(Max = (byte)15)] byte index, sbyte* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
			}

			public static (Vector128<float> Value1, Vector128<float> Value2) LoadAndInsertScalar((Vector128<float>, Vector128<float>) values, [ConstantExpected(Max = (byte)3)] byte index, float* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
			}

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2) LoadAndInsertScalar((Vector128<ushort>, Vector128<ushort>) values, [ConstantExpected(Max = (byte)7)] byte index, ushort* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
			}

			public static (Vector128<uint> Value1, Vector128<uint> Value2) LoadAndInsertScalar((Vector128<uint>, Vector128<uint>) values, [ConstantExpected(Max = (byte)3)] byte index, uint* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
			}

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2) LoadAndInsertScalar((Vector128<ulong>, Vector128<ulong>) values, [ConstantExpected(Max = (byte)1)] byte index, ulong* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]));
			}

			public static (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3) LoadAndInsertScalar((Vector128<byte>, Vector128<byte>, Vector128<byte>) values, [ConstantExpected(Max = (byte)15)] byte index, byte* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
			}

			public static (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3) LoadAndInsertScalar((Vector128<double>, Vector128<double>, Vector128<double>) values, [ConstantExpected(Max = (byte)1)] byte index, double* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
			}

			public static (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3) LoadAndInsertScalar((Vector128<short>, Vector128<short>, Vector128<short>) values, [ConstantExpected(Max = (byte)7)] byte index, short* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
			}

			public static (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3) LoadAndInsertScalar((Vector128<int>, Vector128<int>, Vector128<int>) values, [ConstantExpected(Max = (byte)3)] byte index, int* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
			}

			public static (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3) LoadAndInsertScalar((Vector128<long>, Vector128<long>, Vector128<long>) values, [ConstantExpected(Max = (byte)1)] byte index, long* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
			}

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3) LoadAndInsertScalar((Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>) values, [ConstantExpected(Max = (byte)15)] byte index, sbyte* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
			}

			public static (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3) LoadAndInsertScalar((Vector128<float>, Vector128<float>, Vector128<float>) values, [ConstantExpected(Max = (byte)3)] byte index, float* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
			}

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3) LoadAndInsertScalar((Vector128<ushort>, Vector128<ushort>, Vector128<ushort>) values, [ConstantExpected(Max = (byte)7)] byte index, ushort* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
			}

			public static (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3) LoadAndInsertScalar((Vector128<uint>, Vector128<uint>, Vector128<uint>) values, [ConstantExpected(Max = (byte)3)] byte index, uint* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
			}

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3) LoadAndInsertScalar((Vector128<ulong>, Vector128<ulong>, Vector128<ulong>) values, [ConstantExpected(Max = (byte)1)] byte index, ulong* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]));
			}

			public static (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3, Vector128<byte> Value4) LoadAndInsertScalar((Vector128<byte>, Vector128<byte>, Vector128<byte>, Vector128<byte>) values, [ConstantExpected(Max = (byte)15)] byte index, byte* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
			}

			public static (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3, Vector128<double> Value4) LoadAndInsertScalar((Vector128<double>, Vector128<double>, Vector128<double>, Vector128<double>) values, [ConstantExpected(Max = (byte)1)] byte index, double* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
			}

			public static (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3, Vector128<short> Value4) LoadAndInsertScalar((Vector128<short>, Vector128<short>, Vector128<short>, Vector128<short>) values, [ConstantExpected(Max = (byte)7)] byte index, short* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
			}

			public static (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3, Vector128<int> Value4) LoadAndInsertScalar((Vector128<int>, Vector128<int>, Vector128<int>, Vector128<int>) values, [ConstantExpected(Max = (byte)3)] byte index, int* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
			}

			public static (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3, Vector128<long> Value4) LoadAndInsertScalar((Vector128<long>, Vector128<long>, Vector128<long>, Vector128<long>) values, [ConstantExpected(Max = (byte)1)] byte index, long* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
			}

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3, Vector128<sbyte> Value4) LoadAndInsertScalar((Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>) values, [ConstantExpected(Max = (byte)15)] byte index, sbyte* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
			}

			public static (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3, Vector128<float> Value4) LoadAndInsertScalar((Vector128<float>, Vector128<float>, Vector128<float>, Vector128<float>) values, [ConstantExpected(Max = (byte)3)] byte index, float* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
			}

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3, Vector128<ushort> Value4) LoadAndInsertScalar((Vector128<ushort>, Vector128<ushort>, Vector128<ushort>, Vector128<ushort>) values, [ConstantExpected(Max = (byte)7)] byte index, ushort* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
			}

			public static (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3, Vector128<uint> Value4) LoadAndInsertScalar((Vector128<uint>, Vector128<uint>, Vector128<uint>, Vector128<uint>) values, [ConstantExpected(Max = (byte)3)] byte index, uint* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
			}

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3, Vector128<ulong> Value4) LoadAndInsertScalar((Vector128<ulong>, Vector128<ulong>, Vector128<ulong>, Vector128<ulong>) values, [ConstantExpected(Max = (byte)1)] byte index, ulong* address)
			{
				return (values.Item1.WithElement(index, address[0]), values.Item2.WithElement(index, address[1]), values.Item3.WithElement(index, address[2]), values.Item4.WithElement(index, address[3]));
			}

			[NativeExtern(NativeTarget.C, "vld1q_dup_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> LoadAndReplicateToVector128(double* address);

			[NativeExtern(NativeTarget.C, "vld1q_dup_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> LoadAndReplicateToVector128(long* address);

			[NativeExtern(NativeTarget.C, "vld1q_dup_u64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> LoadAndReplicateToVector128(ulong* address);

			public static (Vector128<byte> Value1, Vector128<byte> Value2) LoadAndReplicateToVector128x2(byte* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]));
			}

			public static (Vector128<double> Value1, Vector128<double> Value2) LoadAndReplicateToVector128x2(double* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]));
			}

			public static (Vector128<short> Value1, Vector128<short> Value2) LoadAndReplicateToVector128x2(short* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]));
			}

			public static (Vector128<int> Value1, Vector128<int> Value2) LoadAndReplicateToVector128x2(int* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]));
			}

			public static (Vector128<long> Value1, Vector128<long> Value2) LoadAndReplicateToVector128x2(long* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]));
			}

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2) LoadAndReplicateToVector128x2(sbyte* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]));
			}

			public static (Vector128<float> Value1, Vector128<float> Value2) LoadAndReplicateToVector128x2(float* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]));
			}

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2) LoadAndReplicateToVector128x2(ushort* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]));
			}

			public static (Vector128<uint> Value1, Vector128<uint> Value2) LoadAndReplicateToVector128x2(uint* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]));
			}

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2) LoadAndReplicateToVector128x2(ulong* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]));
			}

			public static (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3) LoadAndReplicateToVector128x3(byte* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]));
			}

			public static (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3) LoadAndReplicateToVector128x3(double* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]));
			}

			public static (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3) LoadAndReplicateToVector128x3(short* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]));
			}

			public static (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3) LoadAndReplicateToVector128x3(int* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]));
			}

			public static (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3) LoadAndReplicateToVector128x3(long* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]));
			}

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3) LoadAndReplicateToVector128x3(sbyte* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]));
			}

			public static (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3) LoadAndReplicateToVector128x3(float* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]));
			}

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3) LoadAndReplicateToVector128x3(ushort* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]));
			}

			public static (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3) LoadAndReplicateToVector128x3(uint* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]));
			}

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3) LoadAndReplicateToVector128x3(ulong* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]));
			}

			public static (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3, Vector128<byte> Value4) LoadAndReplicateToVector128x4(byte* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]), Vector128.Create(address[3]));
			}

			public static (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3, Vector128<double> Value4) LoadAndReplicateToVector128x4(double* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]), Vector128.Create(address[3]));
			}

			public static (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3, Vector128<short> Value4) LoadAndReplicateToVector128x4(short* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]), Vector128.Create(address[3]));
			}

			public static (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3, Vector128<int> Value4) LoadAndReplicateToVector128x4(int* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]), Vector128.Create(address[3]));
			}

			public static (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3, Vector128<long> Value4) LoadAndReplicateToVector128x4(long* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]), Vector128.Create(address[3]));
			}

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3, Vector128<sbyte> Value4) LoadAndReplicateToVector128x4(sbyte* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]), Vector128.Create(address[3]));
			}

			public static (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3, Vector128<float> Value4) LoadAndReplicateToVector128x4(float* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]), Vector128.Create(address[3]));
			}

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3, Vector128<ushort> Value4) LoadAndReplicateToVector128x4(ushort* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]), Vector128.Create(address[3]));
			}

			public static (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3, Vector128<uint> Value4) LoadAndReplicateToVector128x4(uint* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]), Vector128.Create(address[3]));
			}

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3, Vector128<ulong> Value4) LoadAndReplicateToVector128x4(ulong* address)
			{
				return (Vector128.Create(address[0]), Vector128.Create(address[1]), Vector128.Create(address[2]), Vector128.Create(address[3]));
			}

			public static (Vector64<int> Value1, Vector64<int> Value2) LoadPairScalarVector64(int* address)
			{
				return (Vector64.CreateScalar(address[0]), Vector64.CreateScalar(address[1]));
			}

			public static (Vector64<float> Value1, Vector64<float> Value2) LoadPairScalarVector64(float* address)
			{
				return (Vector64.CreateScalar(address[0]), Vector64.CreateScalar(address[1]));
			}

			public static (Vector64<uint> Value1, Vector64<uint> Value2) LoadPairScalarVector64(uint* address)
			{
				return (Vector64.CreateScalar(address[0]), Vector64.CreateScalar(address[1]));
			}

			public static (Vector64<int> Value1, Vector64<int> Value2) LoadPairScalarVector64NonTemporal(int* address)
			{
				return (Vector64.CreateScalar(address[0]), Vector64.CreateScalar(address[1]));
			}

			public static (Vector64<float> Value1, Vector64<float> Value2) LoadPairScalarVector64NonTemporal(float* address)
			{
				return (Vector64.CreateScalar(address[0]), Vector64.CreateScalar(address[1]));
			}

			public static (Vector64<uint> Value1, Vector64<uint> Value2) LoadPairScalarVector64NonTemporal(uint* address)
			{
				return (Vector64.CreateScalar(address[0]), Vector64.CreateScalar(address[1]));
			}

			public static (Vector128<byte> Value1, Vector128<byte> Value2) LoadPairVector128(byte* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 16));
			}

			public static (Vector128<double> Value1, Vector128<double> Value2) LoadPairVector128(double* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2));
			}

			public static (Vector128<short> Value1, Vector128<short> Value2) LoadPairVector128(short* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 8));
			}

			public static (Vector128<int> Value1, Vector128<int> Value2) LoadPairVector128(int* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4));
			}

			public static (Vector128<long> Value1, Vector128<long> Value2) LoadPairVector128(long* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2));
			}

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2) LoadPairVector128(sbyte* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 16));
			}

			public static (Vector128<float> Value1, Vector128<float> Value2) LoadPairVector128(float* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4));
			}

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2) LoadPairVector128(ushort* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 8));
			}

			public static (Vector128<uint> Value1, Vector128<uint> Value2) LoadPairVector128(uint* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4));
			}

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2) LoadPairVector128(ulong* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2));
			}

			public static (Vector128<byte> Value1, Vector128<byte> Value2) LoadPairVector128NonTemporal(byte* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 16));
			}

			public static (Vector128<double> Value1, Vector128<double> Value2) LoadPairVector128NonTemporal(double* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2));
			}

			public static (Vector128<short> Value1, Vector128<short> Value2) LoadPairVector128NonTemporal(short* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 8));
			}

			public static (Vector128<int> Value1, Vector128<int> Value2) LoadPairVector128NonTemporal(int* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4));
			}

			public static (Vector128<long> Value1, Vector128<long> Value2) LoadPairVector128NonTemporal(long* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2));
			}

			public static (Vector128<sbyte> Value1, Vector128<sbyte> Value2) LoadPairVector128NonTemporal(sbyte* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 16));
			}

			public static (Vector128<float> Value1, Vector128<float> Value2) LoadPairVector128NonTemporal(float* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4));
			}

			public static (Vector128<ushort> Value1, Vector128<ushort> Value2) LoadPairVector128NonTemporal(ushort* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 8));
			}

			public static (Vector128<uint> Value1, Vector128<uint> Value2) LoadPairVector128NonTemporal(uint* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 4));
			}

			public static (Vector128<ulong> Value1, Vector128<ulong> Value2) LoadPairVector128NonTemporal(ulong* address)
			{
				return (AdvSimd.LoadVector128(address), AdvSimd.LoadVector128(address + 2));
			}

			public static (Vector64<byte> Value1, Vector64<byte> Value2) LoadPairVector64(byte* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 8));
			}

			public static (Vector64<double> Value1, Vector64<double> Value2) LoadPairVector64(double* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 1));
			}

			public static (Vector64<short> Value1, Vector64<short> Value2) LoadPairVector64(short* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 4));
			}

			public static (Vector64<int> Value1, Vector64<int> Value2) LoadPairVector64(int* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2));
			}

			public static (Vector64<long> Value1, Vector64<long> Value2) LoadPairVector64(long* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 1));
			}

			public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2) LoadPairVector64(sbyte* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 8));
			}

			public static (Vector64<float> Value1, Vector64<float> Value2) LoadPairVector64(float* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2));
			}

			public static (Vector64<ushort> Value1, Vector64<ushort> Value2) LoadPairVector64(ushort* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 4));
			}

			public static (Vector64<uint> Value1, Vector64<uint> Value2) LoadPairVector64(uint* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2));
			}

			public static (Vector64<ulong> Value1, Vector64<ulong> Value2) LoadPairVector64(ulong* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 1));
			}

			public static (Vector64<byte> Value1, Vector64<byte> Value2) LoadPairVector64NonTemporal(byte* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 8));
			}

			public static (Vector64<double> Value1, Vector64<double> Value2) LoadPairVector64NonTemporal(double* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 1));
			}

			public static (Vector64<short> Value1, Vector64<short> Value2) LoadPairVector64NonTemporal(short* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 4));
			}

			public static (Vector64<int> Value1, Vector64<int> Value2) LoadPairVector64NonTemporal(int* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2));
			}

			public static (Vector64<long> Value1, Vector64<long> Value2) LoadPairVector64NonTemporal(long* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 1));
			}

			public static (Vector64<sbyte> Value1, Vector64<sbyte> Value2) LoadPairVector64NonTemporal(sbyte* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 8));
			}

			public static (Vector64<float> Value1, Vector64<float> Value2) LoadPairVector64NonTemporal(float* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2));
			}

			public static (Vector64<ushort> Value1, Vector64<ushort> Value2) LoadPairVector64NonTemporal(ushort* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 4));
			}

			public static (Vector64<uint> Value1, Vector64<uint> Value2) LoadPairVector64NonTemporal(uint* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 2));
			}

			public static (Vector64<ulong> Value1, Vector64<ulong> Value2) LoadPairVector64NonTemporal(ulong* address)
			{
				return (AdvSimd.LoadVector64(address), AdvSimd.LoadVector64(address + 1));
			}

			[NativeExtern(NativeTarget.C, "il2x_vmaxvq_u8__u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> MaxAcross(Vector128<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_vmaxvq_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MaxAcross(Vector128<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vmaxvq_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MaxAcross(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "il2x_vmaxvq_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> MaxAcross(Vector128<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_vmaxvq_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MaxAcross(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "il2x_vmaxvq_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> MaxAcross(Vector128<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_vmaxvq_u32__u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> MaxAcross(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "il2x_vmaxv_u8__u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> MaxAcross(Vector64<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_vmaxv_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MaxAcross(Vector64<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vmaxv_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> MaxAcross(Vector64<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_vmaxv_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> MaxAcross(Vector64<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_vmaxnmvq_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MaxNumberAcross(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "vpmaxnmq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> MaxNumberPairwise(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vpmaxnmq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> MaxNumberPairwise(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vpmaxnm_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MaxNumberPairwise(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "il2x_vpmaxnmqd_f64__f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> MaxNumberPairwiseScalar(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "il2x_vpmaxnms_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MaxNumberPairwiseScalar(Vector64<float> value);

			[NativeExtern(NativeTarget.C, "il2x_vpmaxqd_f64__f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> MaxPairwiseScalar(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "il2x_vpmaxs_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MaxPairwiseScalar(Vector64<float> value);

			[NativeExtern(NativeTarget.C, "vmax_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> MaxScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vmax_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MaxScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "il2x_vminvq_u8__u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> MinAcross(Vector128<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_vminvq_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MinAcross(Vector128<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vminvq_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MinAcross(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "il2x_vminvq_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> MinAcross(Vector128<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_vminvq_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MinAcross(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "il2x_vminvq_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> MinAcross(Vector128<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_vminvq_u32__u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> MinAcross(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "il2x_vminv_u8__u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> MinAcross(Vector64<byte> value);

			[NativeExtern(NativeTarget.C, "il2x_vminv_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MinAcross(Vector64<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vminv_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> MinAcross(Vector64<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_vminv_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> MinAcross(Vector64<ushort> value);

			[NativeExtern(NativeTarget.C, "il2x_vminnmvq_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MinNumberAcross(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "vpminnmq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> MinNumberPairwise(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vpminnmq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> MinNumberPairwise(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vpminnm_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MinNumberPairwise(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "il2x_vpminnmqd_f64__f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> MinNumberPairwiseScalar(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "il2x_vpminnms_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MinNumberPairwiseScalar(Vector64<float> value);

			[NativeExtern(NativeTarget.C, "il2x_vpminqd_f64__f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> MinPairwiseScalar(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "il2x_vpmins_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MinPairwiseScalar(Vector64<float> value);

			[NativeExtern(NativeTarget.C, "vmin_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> MinScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vmin_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MinScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "il2x_vmulq_n_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> MultiplyByScalar(Vector128<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "vmulq_laneq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> MultiplyBySelectedScalar(Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmulhh_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyDoublingSaturateHighScalar(Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "il2x_vqdmulhs_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingSaturateHighScalar(Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "il2x_vqdmulhh_laneq_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyDoublingScalarBySelectedScalarSaturateHigh(Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmulhh_lane_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyDoublingScalarBySelectedScalarSaturateHigh(Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmulhs_laneq_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingScalarBySelectedScalarSaturateHigh(Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmulhs_lane_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingScalarBySelectedScalarSaturateHigh(Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlalh_s16__s32_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingWideningAndAddSaturateScalar(Vector64<int> addend, Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlals_s32__s64_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<long> MultiplyDoublingWideningAndAddSaturateScalar(Vector64<long> addend, Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlslh_s16__s32_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingWideningAndSubtractSaturateScalar(Vector64<int> minuend, Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlsls_s32__s64_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<long> MultiplyDoublingWideningAndSubtractSaturateScalar(Vector64<long> minuend, Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "il2x_vqdmullh_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingWideningSaturateScalar(Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "il2x_vqdmulls_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<long> MultiplyDoublingWideningSaturateScalar(Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "il2x_vqdmullh_laneq_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingWideningSaturateScalarBySelectedScalar(Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmullh_lane_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingWideningSaturateScalarBySelectedScalar(Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmulls_laneq_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<long> MultiplyDoublingWideningSaturateScalarBySelectedScalar(Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmulls_lane_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<long> MultiplyDoublingWideningSaturateScalarBySelectedScalar(Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlalh_laneq_s16__s32_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingWideningScalarBySelectedScalarAndAddSaturate(Vector64<int> addend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlalh_lane_s16__s32_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingWideningScalarBySelectedScalarAndAddSaturate(Vector64<int> addend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlals_laneq_s32__s64_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<long> MultiplyDoublingWideningScalarBySelectedScalarAndAddSaturate(Vector64<long> addend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlals_lane_s32__s64_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<long> MultiplyDoublingWideningScalarBySelectedScalarAndAddSaturate(Vector64<long> addend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlslh_laneq_s16__s32_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingWideningScalarBySelectedScalarAndSubtractSaturate(Vector64<int> minuend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlslh_lane_s16__s32_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyDoublingWideningScalarBySelectedScalarAndSubtractSaturate(Vector64<int> minuend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlsls_laneq_s32__s64_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<long> MultiplyDoublingWideningScalarBySelectedScalarAndSubtractSaturate(Vector64<long> minuend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqdmlsls_lane_s32__s64_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<long> MultiplyDoublingWideningScalarBySelectedScalarAndSubtractSaturate(Vector64<long> minuend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vmulxq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> MultiplyExtended(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "vmulxq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> MultiplyExtended(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "vmulx_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MultiplyExtended(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "il2x_vmulxq_lane_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> MultiplyExtendedByScalar(Vector128<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "vmulxq_laneq_f64", Header = "il2x_simd.h")]
			public static extern Vector128<double> MultiplyExtendedBySelectedScalar(Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vmulxq_laneq_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> MultiplyExtendedBySelectedScalar(Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vmulxq_lane_f32", Header = "il2x_simd.h")]
			public static extern Vector128<float> MultiplyExtendedBySelectedScalar(Vector128<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vmulx_laneq_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MultiplyExtendedBySelectedScalar(Vector64<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vmulx_lane_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MultiplyExtendedBySelectedScalar(Vector64<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vmulx_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> MultiplyExtendedScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vmulxs_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MultiplyExtendedScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "il2x_vmulxd_laneq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> MultiplyExtendedScalarBySelectedScalar(Vector64<double> left, Vector128<double> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vmulxs_laneq_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MultiplyExtendedScalarBySelectedScalar(Vector64<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vmulxs_lane_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> MultiplyExtendedScalarBySelectedScalar(Vector64<float> left, Vector64<float> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmulhh_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyRoundedDoublingSaturateHighScalar(Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmulhs_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyRoundedDoublingSaturateHighScalar(Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmulhh_laneq_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyRoundedDoublingScalarBySelectedScalarSaturateHigh(Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmulhh_lane_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyRoundedDoublingScalarBySelectedScalarSaturateHigh(Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmulhs_laneq_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyRoundedDoublingScalarBySelectedScalarSaturateHigh(Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmulhs_lane_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyRoundedDoublingScalarBySelectedScalarSaturateHigh(Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vmuld_laneq_f64__f64_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> MultiplyScalarBySelectedScalar(Vector64<double> left, Vector128<double> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "vqnegq_s64", Header = "il2x_simd.h")]
			public static extern Vector128<long> NegateSaturate(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "il2x_vqnegh_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> NegateSaturateScalar(Vector64<short> value);

			[NativeExtern(NativeTarget.C, "il2x_vqnegs_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> NegateSaturateScalar(Vector64<int> value);

			[NativeExtern(NativeTarget.C, "il2x_vqnegd_s64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<long> NegateSaturateScalar(Vector64<long> value);

			[NativeExtern(NativeTarget.C, "il2x_vqnegb_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> NegateSaturateScalar(Vector64<sbyte> value);

			[NativeExtern(NativeTarget.C, "vneg_s64", Header = "il2x_simd.h")]
			public static extern Vector64<long> NegateScalar(Vector64<long> value);

			[NativeExtern(NativeTarget.C, "vrecpe_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> ReciprocalEstimateScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "il2x_vrecpes_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> ReciprocalEstimateScalar(Vector64<float> value);

			[NativeExtern(NativeTarget.C, "il2x_vrecpxd_f64__f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> ReciprocalExponentScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "il2x_vrecpxs_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> ReciprocalExponentScalar(Vector64<float> value);

			[NativeExtern(NativeTarget.C, "vrsqrte_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> ReciprocalSquareRootEstimateScalar(Vector64<double> value);

			[NativeExtern(NativeTarget.C, "il2x_vrsqrtes_f32__f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> ReciprocalSquareRootEstimateScalar(Vector64<float> value);

			[NativeExtern(NativeTarget.C, "vrsqrts_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> ReciprocalSquareRootStepScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vrsqrtss_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> ReciprocalSquareRootStepScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vrecps_f64", Header = "il2x_simd.h")]
			public static extern Vector64<double> ReciprocalStepScalar(Vector64<double> left, Vector64<double> right);

			[NativeExtern(NativeTarget.C, "il2x_vrecpss_f32__f32_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> ReciprocalStepScalar(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vrbit_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ReverseElementBits(Vector64<byte> value);

			[NativeExtern(NativeTarget.C, "vrbit_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ReverseElementBits(Vector64<sbyte> value);

			[NativeExtern(NativeTarget.C, "il2x_vqrshlh_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> ShiftArithmeticRoundedSaturateScalar(Vector64<short> value, Vector64<short> count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshls_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> ShiftArithmeticRoundedSaturateScalar(Vector64<int> value, Vector64<int> count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshlb_s8__s8_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ShiftArithmeticRoundedSaturateScalar(Vector64<sbyte> value, Vector64<sbyte> count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlh_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> ShiftArithmeticSaturateScalar(Vector64<short> value, Vector64<short> count);

			[NativeExtern(NativeTarget.C, "il2x_vqshls_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> ShiftArithmeticSaturateScalar(Vector64<int> value, Vector64<int> count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlb_s8__s8_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ShiftArithmeticSaturateScalar(Vector64<sbyte> value, Vector64<sbyte> count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlb_n_u8__u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ShiftLeftLogicalSaturateScalar(Vector64<byte> value, [ConstantExpected(Max = (byte)7)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlh_n_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> ShiftLeftLogicalSaturateScalar(Vector64<short> value, [ConstantExpected(Max = (byte)15)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshls_n_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> ShiftLeftLogicalSaturateScalar(Vector64<int> value, [ConstantExpected(Max = (byte)31)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlb_n_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ShiftLeftLogicalSaturateScalar(Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlh_n_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ShiftLeftLogicalSaturateScalar(Vector64<ushort> value, [ConstantExpected(Max = (byte)15)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshls_n_u32__u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ShiftLeftLogicalSaturateScalar(Vector64<uint> value, [ConstantExpected(Max = (byte)31)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshluh_n_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ShiftLeftLogicalSaturateUnsignedScalar(Vector64<short> value, [ConstantExpected(Max = (byte)15)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlus_n_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ShiftLeftLogicalSaturateUnsignedScalar(Vector64<int> value, [ConstantExpected(Max = (byte)31)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlub_n_s8__s8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ShiftLeftLogicalSaturateUnsignedScalar(Vector64<sbyte> value, [ConstantExpected(Max = (byte)7)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshlb_u8__u8_s8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ShiftLogicalRoundedSaturateScalar(Vector64<byte> value, Vector64<sbyte> count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshlh_u16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> ShiftLogicalRoundedSaturateScalar(Vector64<short> value, Vector64<short> count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshls_u32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> ShiftLogicalRoundedSaturateScalar(Vector64<int> value, Vector64<int> count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshlb_u8__s8_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ShiftLogicalRoundedSaturateScalar(Vector64<sbyte> value, Vector64<sbyte> count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshlh_u16__u16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ShiftLogicalRoundedSaturateScalar(Vector64<ushort> value, Vector64<short> count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshls_u32__u32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ShiftLogicalRoundedSaturateScalar(Vector64<uint> value, Vector64<int> count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlb_u8__u8_s8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ShiftLogicalSaturateScalar(Vector64<byte> value, Vector64<sbyte> count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlh_u16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> ShiftLogicalSaturateScalar(Vector64<short> value, Vector64<short> count);

			[NativeExtern(NativeTarget.C, "il2x_vqshls_u32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> ShiftLogicalSaturateScalar(Vector64<int> value, Vector64<int> count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlb_u8__s8_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ShiftLogicalSaturateScalar(Vector64<sbyte> value, Vector64<sbyte> count);

			[NativeExtern(NativeTarget.C, "il2x_vqshlh_u16__u16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ShiftLogicalSaturateScalar(Vector64<ushort> value, Vector64<short> count);

			[NativeExtern(NativeTarget.C, "il2x_vqshls_u32__u32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ShiftLogicalSaturateScalar(Vector64<uint> value, Vector64<int> count);

			[NativeExtern(NativeTarget.C, "il2x_vqshrnh_n_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ShiftRightArithmeticNarrowingSaturateScalar(Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshrns_n_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<short> ShiftRightArithmeticNarrowingSaturateScalar(Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshrnd_n_s64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<int> ShiftRightArithmeticNarrowingSaturateScalar(Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshrunh_n_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ShiftRightArithmeticNarrowingSaturateUnsignedScalar(Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshruns_n_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ShiftRightArithmeticNarrowingSaturateUnsignedScalar(Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshrund_n_s64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ShiftRightArithmeticNarrowingSaturateUnsignedScalar(Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshrnh_n_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ShiftRightArithmeticRoundedNarrowingSaturateScalar(Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshrns_n_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<short> ShiftRightArithmeticRoundedNarrowingSaturateScalar(Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshrnd_n_s64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<int> ShiftRightArithmeticRoundedNarrowingSaturateScalar(Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshrunh_n_s16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedScalar(Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshruns_n_s32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedScalar(Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshrund_n_s64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ShiftRightArithmeticRoundedNarrowingSaturateUnsignedScalar(Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshrnh_n_u16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ShiftRightLogicalNarrowingSaturateScalar(Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshrns_n_u32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<short> ShiftRightLogicalNarrowingSaturateScalar(Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshrnd_n_u64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<int> ShiftRightLogicalNarrowingSaturateScalar(Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshrnh_n_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ShiftRightLogicalNarrowingSaturateScalar(Vector64<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshrns_n_u32__u32", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ShiftRightLogicalNarrowingSaturateScalar(Vector64<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqshrnd_n_u64__u64", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ShiftRightLogicalNarrowingSaturateScalar(Vector64<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshrnh_n_u16__s16", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ShiftRightLogicalRoundedNarrowingSaturateScalar(Vector64<short> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshrns_n_u32__s32", Header = "il2x_simd.h")]
			public static extern Vector64<short> ShiftRightLogicalRoundedNarrowingSaturateScalar(Vector64<int> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshrnd_n_u64__s64", Header = "il2x_simd.h")]
			public static extern Vector64<int> ShiftRightLogicalRoundedNarrowingSaturateScalar(Vector64<long> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshrnh_n_u16__u16", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ShiftRightLogicalRoundedNarrowingSaturateScalar(Vector64<ushort> value, [ConstantExpected(Min = (byte)1, Max = (byte)8)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshrns_n_u32__u32", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ShiftRightLogicalRoundedNarrowingSaturateScalar(Vector64<uint> value, [ConstantExpected(Min = (byte)1, Max = (byte)16)] byte count);

			[NativeExtern(NativeTarget.C, "il2x_vqrshrnd_n_u64__u64", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ShiftRightLogicalRoundedNarrowingSaturateScalar(Vector64<ulong> value, [ConstantExpected(Min = (byte)1, Max = (byte)32)] byte count);

			[NativeExtern(NativeTarget.C, "vsqrt_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> Sqrt(Vector64<float> value);

			public static void Store(byte* address, (Vector128<byte> Value1, Vector128<byte> Value2) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 16, value.Item2);
			}

			public static void Store(byte* address, (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 16, value.Item2);
				AdvSimd.Store(address + 32, value.Item3);
			}

			public static void Store(byte* address, (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3, Vector128<byte> Value4) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 16, value.Item2);
				AdvSimd.Store(address + 32, value.Item3);
				AdvSimd.Store(address + 48, value.Item4);
			}

			public static void Store(double* address, (Vector128<double> Value1, Vector128<double> Value2) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 2, value.Item2);
			}

			public static void Store(double* address, (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 2, value.Item2);
				AdvSimd.Store(address + 4, value.Item3);
			}

			public static void Store(double* address, (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3, Vector128<double> Value4) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 2, value.Item2);
				AdvSimd.Store(address + 4, value.Item3);
				AdvSimd.Store(address + 6, value.Item4);
			}

			public static void Store(short* address, (Vector128<short> Value1, Vector128<short> Value2) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 8, value.Item2);
			}

			public static void Store(short* address, (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 8, value.Item2);
				AdvSimd.Store(address + 16, value.Item3);
			}

			public static void Store(short* address, (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3, Vector128<short> Value4) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 8, value.Item2);
				AdvSimd.Store(address + 16, value.Item3);
				AdvSimd.Store(address + 24, value.Item4);
			}

			public static void Store(int* address, (Vector128<int> Value1, Vector128<int> Value2) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 4, value.Item2);
			}

			public static void Store(int* address, (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 4, value.Item2);
				AdvSimd.Store(address + 8, value.Item3);
			}

			public static void Store(int* address, (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3, Vector128<int> Value4) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 4, value.Item2);
				AdvSimd.Store(address + 8, value.Item3);
				AdvSimd.Store(address + 12, value.Item4);
			}

			public static void Store(long* address, (Vector128<long> Value1, Vector128<long> Value2) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 2, value.Item2);
			}

			public static void Store(long* address, (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 2, value.Item2);
				AdvSimd.Store(address + 4, value.Item3);
			}

			public static void Store(long* address, (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3, Vector128<long> Value4) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 2, value.Item2);
				AdvSimd.Store(address + 4, value.Item3);
				AdvSimd.Store(address + 6, value.Item4);
			}

			public static void Store(sbyte* address, (Vector128<sbyte> Value1, Vector128<sbyte> Value2) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 16, value.Item2);
			}

			public static void Store(sbyte* address, (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 16, value.Item2);
				AdvSimd.Store(address + 32, value.Item3);
			}

			public static void Store(sbyte* address, (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3, Vector128<sbyte> Value4) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 16, value.Item2);
				AdvSimd.Store(address + 32, value.Item3);
				AdvSimd.Store(address + 48, value.Item4);
			}

			public static void Store(float* address, (Vector128<float> Value1, Vector128<float> Value2) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 4, value.Item2);
			}

			public static void Store(float* address, (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 4, value.Item2);
				AdvSimd.Store(address + 8, value.Item3);
			}

			public static void Store(float* address, (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3, Vector128<float> Value4) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 4, value.Item2);
				AdvSimd.Store(address + 8, value.Item3);
				AdvSimd.Store(address + 12, value.Item4);
			}

			public static void Store(ushort* address, (Vector128<ushort> Value1, Vector128<ushort> Value2) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 8, value.Item2);
			}

			public static void Store(ushort* address, (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 8, value.Item2);
				AdvSimd.Store(address + 16, value.Item3);
			}

			public static void Store(ushort* address, (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3, Vector128<ushort> Value4) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 8, value.Item2);
				AdvSimd.Store(address + 16, value.Item3);
				AdvSimd.Store(address + 24, value.Item4);
			}

			public static void Store(uint* address, (Vector128<uint> Value1, Vector128<uint> Value2) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 4, value.Item2);
			}

			public static void Store(uint* address, (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 4, value.Item2);
				AdvSimd.Store(address + 8, value.Item3);
			}

			public static void Store(uint* address, (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3, Vector128<uint> Value4) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 4, value.Item2);
				AdvSimd.Store(address + 8, value.Item3);
				AdvSimd.Store(address + 12, value.Item4);
			}

			public static void Store(ulong* address, (Vector128<ulong> Value1, Vector128<ulong> Value2) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 2, value.Item2);
			}

			public static void Store(ulong* address, (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 2, value.Item2);
				AdvSimd.Store(address + 4, value.Item3);
			}

			public static void Store(ulong* address, (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3, Vector128<ulong> Value4) value)
			{
				AdvSimd.Store(address, value.Item1);
				AdvSimd.Store(address + 2, value.Item2);
				AdvSimd.Store(address + 4, value.Item3);
				AdvSimd.Store(address + 6, value.Item4);
			}

			public static void StorePair(byte* address, Vector128<byte> value1, Vector128<byte> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 16, value2);
			}

			public static void StorePair(byte* address, Vector64<byte> value1, Vector64<byte> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 8, value2);
			}

			public static void StorePair(double* address, Vector128<double> value1, Vector128<double> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePair(double* address, Vector64<double> value1, Vector64<double> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 1, value2);
			}

			public static void StorePair(short* address, Vector128<short> value1, Vector128<short> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 8, value2);
			}

			public static void StorePair(short* address, Vector64<short> value1, Vector64<short> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 4, value2);
			}

			public static void StorePair(int* address, Vector128<int> value1, Vector128<int> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 4, value2);
			}

			public static void StorePair(int* address, Vector64<int> value1, Vector64<int> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePair(long* address, Vector128<long> value1, Vector128<long> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePair(long* address, Vector64<long> value1, Vector64<long> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 1, value2);
			}

			public static void StorePair(sbyte* address, Vector128<sbyte> value1, Vector128<sbyte> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 16, value2);
			}

			public static void StorePair(sbyte* address, Vector64<sbyte> value1, Vector64<sbyte> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 8, value2);
			}

			public static void StorePair(float* address, Vector128<float> value1, Vector128<float> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 4, value2);
			}

			public static void StorePair(float* address, Vector64<float> value1, Vector64<float> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePair(ushort* address, Vector128<ushort> value1, Vector128<ushort> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 8, value2);
			}

			public static void StorePair(ushort* address, Vector64<ushort> value1, Vector64<ushort> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 4, value2);
			}

			public static void StorePair(uint* address, Vector128<uint> value1, Vector128<uint> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 4, value2);
			}

			public static void StorePair(uint* address, Vector64<uint> value1, Vector64<uint> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePair(ulong* address, Vector128<ulong> value1, Vector128<ulong> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePair(ulong* address, Vector64<ulong> value1, Vector64<ulong> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 1, value2);
			}

			public static void StorePairNonTemporal(byte* address, Vector128<byte> value1, Vector128<byte> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 16, value2);
			}

			public static void StorePairNonTemporal(byte* address, Vector64<byte> value1, Vector64<byte> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 8, value2);
			}

			public static void StorePairNonTemporal(double* address, Vector128<double> value1, Vector128<double> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePairNonTemporal(double* address, Vector64<double> value1, Vector64<double> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 1, value2);
			}

			public static void StorePairNonTemporal(short* address, Vector128<short> value1, Vector128<short> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 8, value2);
			}

			public static void StorePairNonTemporal(short* address, Vector64<short> value1, Vector64<short> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 4, value2);
			}

			public static void StorePairNonTemporal(int* address, Vector128<int> value1, Vector128<int> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 4, value2);
			}

			public static void StorePairNonTemporal(int* address, Vector64<int> value1, Vector64<int> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePairNonTemporal(long* address, Vector128<long> value1, Vector128<long> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePairNonTemporal(long* address, Vector64<long> value1, Vector64<long> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 1, value2);
			}

			public static void StorePairNonTemporal(sbyte* address, Vector128<sbyte> value1, Vector128<sbyte> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 16, value2);
			}

			public static void StorePairNonTemporal(sbyte* address, Vector64<sbyte> value1, Vector64<sbyte> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 8, value2);
			}

			public static void StorePairNonTemporal(float* address, Vector128<float> value1, Vector128<float> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 4, value2);
			}

			public static void StorePairNonTemporal(float* address, Vector64<float> value1, Vector64<float> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePairNonTemporal(ushort* address, Vector128<ushort> value1, Vector128<ushort> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 8, value2);
			}

			public static void StorePairNonTemporal(ushort* address, Vector64<ushort> value1, Vector64<ushort> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 4, value2);
			}

			public static void StorePairNonTemporal(uint* address, Vector128<uint> value1, Vector128<uint> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 4, value2);
			}

			public static void StorePairNonTemporal(uint* address, Vector64<uint> value1, Vector64<uint> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePairNonTemporal(ulong* address, Vector128<ulong> value1, Vector128<ulong> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 2, value2);
			}

			public static void StorePairNonTemporal(ulong* address, Vector64<ulong> value1, Vector64<ulong> value2)
			{
				AdvSimd.Store(address, value1);
				AdvSimd.Store(address + 1, value2);
			}

			public static void StorePairScalar(int* address, Vector64<int> value1, Vector64<int> value2)
			{
				address[0] = value1.ToScalar();
				address[1] = value2.ToScalar();
			}

			public static void StorePairScalar(float* address, Vector64<float> value1, Vector64<float> value2)
			{
				address[0] = value1.ToScalar();
				address[1] = value2.ToScalar();
			}

			public static void StorePairScalar(uint* address, Vector64<uint> value1, Vector64<uint> value2)
			{
				address[0] = value1.ToScalar();
				address[1] = value2.ToScalar();
			}

			public static void StorePairScalarNonTemporal(int* address, Vector64<int> value1, Vector64<int> value2)
			{
				address[0] = value1.ToScalar();
				address[1] = value2.ToScalar();
			}

			public static void StorePairScalarNonTemporal(float* address, Vector64<float> value1, Vector64<float> value2)
			{
				address[0] = value1.ToScalar();
				address[1] = value2.ToScalar();
			}

			public static void StorePairScalarNonTemporal(uint* address, Vector64<uint> value1, Vector64<uint> value2)
			{
				address[0] = value1.ToScalar();
				address[1] = value2.ToScalar();
			}

			public static void StoreSelectedScalar(byte* address, (Vector128<byte> value1, Vector128<byte> value2) value, [ConstantExpected(Max = (byte)15)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
			}

			public static void StoreSelectedScalar(byte* address, (Vector128<byte> value1, Vector128<byte> value2, Vector128<byte> value3) value, [ConstantExpected(Max = (byte)15)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
			}

			public static void StoreSelectedScalar(byte* address, (Vector128<byte> value1, Vector128<byte> value2, Vector128<byte> value3, Vector128<byte> value4) value, [ConstantExpected(Max = (byte)15)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
				address[3] = value.Item4.GetElement(index);
			}

			public static void StoreSelectedScalar(double* address, (Vector128<double> value1, Vector128<double> value2) value, [ConstantExpected(Max = (byte)1)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
			}

			public static void StoreSelectedScalar(double* address, (Vector128<double> value1, Vector128<double> value2, Vector128<double> value3) value, [ConstantExpected(Max = (byte)1)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
			}

			public static void StoreSelectedScalar(double* address, (Vector128<double> value1, Vector128<double> value2, Vector128<double> value3, Vector128<double> value4) value, [ConstantExpected(Max = (byte)1)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
				address[3] = value.Item4.GetElement(index);
			}

			public static void StoreSelectedScalar(short* address, (Vector128<short> value1, Vector128<short> value2) value, [ConstantExpected(Max = (byte)7)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
			}

			public static void StoreSelectedScalar(short* address, (Vector128<short> value1, Vector128<short> value2, Vector128<short> value3) value, [ConstantExpected(Max = (byte)7)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
			}

			public static void StoreSelectedScalar(short* address, (Vector128<short> value1, Vector128<short> value2, Vector128<short> value3, Vector128<short> value4) value, [ConstantExpected(Max = (byte)7)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
				address[3] = value.Item4.GetElement(index);
			}

			public static void StoreSelectedScalar(int* address, (Vector128<int> value1, Vector128<int> value2) value, [ConstantExpected(Max = (byte)3)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
			}

			public static void StoreSelectedScalar(int* address, (Vector128<int> value1, Vector128<int> value2, Vector128<int> value3) value, [ConstantExpected(Max = (byte)3)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
			}

			public static void StoreSelectedScalar(int* address, (Vector128<int> value1, Vector128<int> value2, Vector128<int> value3, Vector128<int> value4) value, [ConstantExpected(Max = (byte)3)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
				address[3] = value.Item4.GetElement(index);
			}

			public static void StoreSelectedScalar(long* address, (Vector128<long> value1, Vector128<long> value2) value, [ConstantExpected(Max = (byte)1)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
			}

			public static void StoreSelectedScalar(long* address, (Vector128<long> value1, Vector128<long> value2, Vector128<long> value3) value, [ConstantExpected(Max = (byte)1)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
			}

			public static void StoreSelectedScalar(long* address, (Vector128<long> value1, Vector128<long> value2, Vector128<long> value3, Vector128<long> value4) value, [ConstantExpected(Max = (byte)1)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
				address[3] = value.Item4.GetElement(index);
			}

			public static void StoreSelectedScalar(sbyte* address, (Vector128<sbyte> value1, Vector128<sbyte> value2) value, [ConstantExpected(Max = (byte)15)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
			}

			public static void StoreSelectedScalar(sbyte* address, (Vector128<sbyte> value1, Vector128<sbyte> value2, Vector128<sbyte> value3) value, [ConstantExpected(Max = (byte)15)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
			}

			public static void StoreSelectedScalar(sbyte* address, (Vector128<sbyte> value1, Vector128<sbyte> value2, Vector128<sbyte> value3, Vector128<sbyte> value4) value, [ConstantExpected(Max = (byte)15)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
				address[3] = value.Item4.GetElement(index);
			}

			public static void StoreSelectedScalar(float* address, (Vector128<float> value1, Vector128<float> value2) value, [ConstantExpected(Max = (byte)3)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
			}

			public static void StoreSelectedScalar(float* address, (Vector128<float> value1, Vector128<float> value2, Vector128<float> value3) value, [ConstantExpected(Max = (byte)3)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
			}

			public static void StoreSelectedScalar(float* address, (Vector128<float> value1, Vector128<float> value2, Vector128<float> value3, Vector128<float> value4) value, [ConstantExpected(Max = (byte)3)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
				address[3] = value.Item4.GetElement(index);
			}

			public static void StoreSelectedScalar(ushort* address, (Vector128<ushort> value1, Vector128<ushort> value2) value, [ConstantExpected(Max = (byte)7)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
			}

			public static void StoreSelectedScalar(ushort* address, (Vector128<ushort> value1, Vector128<ushort> value2, Vector128<ushort> value3) value, [ConstantExpected(Max = (byte)7)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
			}

			public static void StoreSelectedScalar(ushort* address, (Vector128<ushort> value1, Vector128<ushort> value2, Vector128<ushort> value3, Vector128<ushort> value4) value, [ConstantExpected(Max = (byte)7)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
				address[3] = value.Item4.GetElement(index);
			}

			public static void StoreSelectedScalar(uint* address, (Vector128<uint> value1, Vector128<uint> value2) value, [ConstantExpected(Max = (byte)3)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
			}

			public static void StoreSelectedScalar(uint* address, (Vector128<uint> value1, Vector128<uint> value2, Vector128<uint> value3) value, [ConstantExpected(Max = (byte)3)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
			}

			public static void StoreSelectedScalar(uint* address, (Vector128<uint> value1, Vector128<uint> value2, Vector128<uint> value3, Vector128<uint> value4) value, [ConstantExpected(Max = (byte)3)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
				address[3] = value.Item4.GetElement(index);
			}

			public static void StoreSelectedScalar(ulong* address, (Vector128<ulong> value1, Vector128<ulong> value2) value, [ConstantExpected(Max = (byte)1)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
			}

			public static void StoreSelectedScalar(ulong* address, (Vector128<ulong> value1, Vector128<ulong> value2, Vector128<ulong> value3) value, [ConstantExpected(Max = (byte)1)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
			}

			public static void StoreSelectedScalar(ulong* address, (Vector128<ulong> value1, Vector128<ulong> value2, Vector128<ulong> value3, Vector128<ulong> value4) value, [ConstantExpected(Max = (byte)1)] byte index)
			{
				address[0] = value.Item1.GetElement(index);
				address[1] = value.Item2.GetElement(index);
				address[2] = value.Item3.GetElement(index);
				address[3] = value.Item4.GetElement(index);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst2q_u8", Header = "il2x_simd.h")]
			private static extern void StoreAndZip2(byte* address, Vector128<byte> value1, Vector128<byte> value2);

			public static void StoreVectorAndZip(byte* address, (Vector128<byte> Value1, Vector128<byte> Value2) value)
			{
				StoreAndZip2(address, value.Item1, value.Item2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst3q_u8", Header = "il2x_simd.h")]
			private static extern void StoreAndZip3(byte* address, Vector128<byte> value1, Vector128<byte> value2, Vector128<byte> value3);

			public static void StoreVectorAndZip(byte* address, (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3) value)
			{
				StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst4q_u8", Header = "il2x_simd.h")]
			private static extern void StoreAndZip4(byte* address, Vector128<byte> value1, Vector128<byte> value2, Vector128<byte> value3, Vector128<byte> value4);

			public static void StoreVectorAndZip(byte* address, (Vector128<byte> Value1, Vector128<byte> Value2, Vector128<byte> Value3, Vector128<byte> Value4) value)
			{
				StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst2q_f64", Header = "il2x_simd.h")]
			private static extern void StoreAndZip2(double* address, Vector128<double> value1, Vector128<double> value2);

			public static void StoreVectorAndZip(double* address, (Vector128<double> Value1, Vector128<double> Value2) value)
			{
				StoreAndZip2(address, value.Item1, value.Item2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst3q_f64", Header = "il2x_simd.h")]
			private static extern void StoreAndZip3(double* address, Vector128<double> value1, Vector128<double> value2, Vector128<double> value3);

			public static void StoreVectorAndZip(double* address, (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3) value)
			{
				StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst4q_f64", Header = "il2x_simd.h")]
			private static extern void StoreAndZip4(double* address, Vector128<double> value1, Vector128<double> value2, Vector128<double> value3, Vector128<double> value4);

			public static void StoreVectorAndZip(double* address, (Vector128<double> Value1, Vector128<double> Value2, Vector128<double> Value3, Vector128<double> Value4) value)
			{
				StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst2q_s16", Header = "il2x_simd.h")]
			private static extern void StoreAndZip2(short* address, Vector128<short> value1, Vector128<short> value2);

			public static void StoreVectorAndZip(short* address, (Vector128<short> Value1, Vector128<short> Value2) value)
			{
				StoreAndZip2(address, value.Item1, value.Item2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst3q_s16", Header = "il2x_simd.h")]
			private static extern void StoreAndZip3(short* address, Vector128<short> value1, Vector128<short> value2, Vector128<short> value3);

			public static void StoreVectorAndZip(short* address, (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3) value)
			{
				StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst4q_s16", Header = "il2x_simd.h")]
			private static extern void StoreAndZip4(short* address, Vector128<short> value1, Vector128<short> value2, Vector128<short> value3, Vector128<short> value4);

			public static void StoreVectorAndZip(short* address, (Vector128<short> Value1, Vector128<short> Value2, Vector128<short> Value3, Vector128<short> Value4) value)
			{
				StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst2q_s32", Header = "il2x_simd.h")]
			private static extern void StoreAndZip2(int* address, Vector128<int> value1, Vector128<int> value2);

			public static void StoreVectorAndZip(int* address, (Vector128<int> Value1, Vector128<int> Value2) value)
			{
				StoreAndZip2(address, value.Item1, value.Item2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst3q_s32", Header = "il2x_simd.h")]
			private static extern void StoreAndZip3(int* address, Vector128<int> value1, Vector128<int> value2, Vector128<int> value3);

			public static void StoreVectorAndZip(int* address, (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3) value)
			{
				StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst4q_s32", Header = "il2x_simd.h")]
			private static extern void StoreAndZip4(int* address, Vector128<int> value1, Vector128<int> value2, Vector128<int> value3, Vector128<int> value4);

			public static void StoreVectorAndZip(int* address, (Vector128<int> Value1, Vector128<int> Value2, Vector128<int> Value3, Vector128<int> Value4) value)
			{
				StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst2q_s64", Header = "il2x_simd.h")]
			private static extern void StoreAndZip2(long* address, Vector128<long> value1, Vector128<long> value2);

			public static void StoreVectorAndZip(long* address, (Vector128<long> Value1, Vector128<long> Value2) value)
			{
				StoreAndZip2(address, value.Item1, value.Item2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst3q_s64", Header = "il2x_simd.h")]
			private static extern void StoreAndZip3(long* address, Vector128<long> value1, Vector128<long> value2, Vector128<long> value3);

			public static void StoreVectorAndZip(long* address, (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3) value)
			{
				StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst4q_s64", Header = "il2x_simd.h")]
			private static extern void StoreAndZip4(long* address, Vector128<long> value1, Vector128<long> value2, Vector128<long> value3, Vector128<long> value4);

			public static void StoreVectorAndZip(long* address, (Vector128<long> Value1, Vector128<long> Value2, Vector128<long> Value3, Vector128<long> Value4) value)
			{
				StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst2q_s8", Header = "il2x_simd.h")]
			private static extern void StoreAndZip2(sbyte* address, Vector128<sbyte> value1, Vector128<sbyte> value2);

			public static void StoreVectorAndZip(sbyte* address, (Vector128<sbyte> Value1, Vector128<sbyte> Value2) value)
			{
				StoreAndZip2(address, value.Item1, value.Item2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst3q_s8", Header = "il2x_simd.h")]
			private static extern void StoreAndZip3(sbyte* address, Vector128<sbyte> value1, Vector128<sbyte> value2, Vector128<sbyte> value3);

			public static void StoreVectorAndZip(sbyte* address, (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3) value)
			{
				StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst4q_s8", Header = "il2x_simd.h")]
			private static extern void StoreAndZip4(sbyte* address, Vector128<sbyte> value1, Vector128<sbyte> value2, Vector128<sbyte> value3, Vector128<sbyte> value4);

			public static void StoreVectorAndZip(sbyte* address, (Vector128<sbyte> Value1, Vector128<sbyte> Value2, Vector128<sbyte> Value3, Vector128<sbyte> Value4) value)
			{
				StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst2q_f32", Header = "il2x_simd.h")]
			private static extern void StoreAndZip2(float* address, Vector128<float> value1, Vector128<float> value2);

			public static void StoreVectorAndZip(float* address, (Vector128<float> Value1, Vector128<float> Value2) value)
			{
				StoreAndZip2(address, value.Item1, value.Item2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst3q_f32", Header = "il2x_simd.h")]
			private static extern void StoreAndZip3(float* address, Vector128<float> value1, Vector128<float> value2, Vector128<float> value3);

			public static void StoreVectorAndZip(float* address, (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3) value)
			{
				StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst4q_f32", Header = "il2x_simd.h")]
			private static extern void StoreAndZip4(float* address, Vector128<float> value1, Vector128<float> value2, Vector128<float> value3, Vector128<float> value4);

			public static void StoreVectorAndZip(float* address, (Vector128<float> Value1, Vector128<float> Value2, Vector128<float> Value3, Vector128<float> Value4) value)
			{
				StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst2q_u16", Header = "il2x_simd.h")]
			private static extern void StoreAndZip2(ushort* address, Vector128<ushort> value1, Vector128<ushort> value2);

			public static void StoreVectorAndZip(ushort* address, (Vector128<ushort> Value1, Vector128<ushort> Value2) value)
			{
				StoreAndZip2(address, value.Item1, value.Item2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst3q_u16", Header = "il2x_simd.h")]
			private static extern void StoreAndZip3(ushort* address, Vector128<ushort> value1, Vector128<ushort> value2, Vector128<ushort> value3);

			public static void StoreVectorAndZip(ushort* address, (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3) value)
			{
				StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst4q_u16", Header = "il2x_simd.h")]
			private static extern void StoreAndZip4(ushort* address, Vector128<ushort> value1, Vector128<ushort> value2, Vector128<ushort> value3, Vector128<ushort> value4);

			public static void StoreVectorAndZip(ushort* address, (Vector128<ushort> Value1, Vector128<ushort> Value2, Vector128<ushort> Value3, Vector128<ushort> Value4) value)
			{
				StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst2q_u32", Header = "il2x_simd.h")]
			private static extern void StoreAndZip2(uint* address, Vector128<uint> value1, Vector128<uint> value2);

			public static void StoreVectorAndZip(uint* address, (Vector128<uint> Value1, Vector128<uint> Value2) value)
			{
				StoreAndZip2(address, value.Item1, value.Item2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst3q_u32", Header = "il2x_simd.h")]
			private static extern void StoreAndZip3(uint* address, Vector128<uint> value1, Vector128<uint> value2, Vector128<uint> value3);

			public static void StoreVectorAndZip(uint* address, (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3) value)
			{
				StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst4q_u32", Header = "il2x_simd.h")]
			private static extern void StoreAndZip4(uint* address, Vector128<uint> value1, Vector128<uint> value2, Vector128<uint> value3, Vector128<uint> value4);

			public static void StoreVectorAndZip(uint* address, (Vector128<uint> Value1, Vector128<uint> Value2, Vector128<uint> Value3, Vector128<uint> Value4) value)
			{
				StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst2q_u64", Header = "il2x_simd.h")]
			private static extern void StoreAndZip2(ulong* address, Vector128<ulong> value1, Vector128<ulong> value2);

			public static void StoreVectorAndZip(ulong* address, (Vector128<ulong> Value1, Vector128<ulong> Value2) value)
			{
				StoreAndZip2(address, value.Item1, value.Item2);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst3q_u64", Header = "il2x_simd.h")]
			private static extern void StoreAndZip3(ulong* address, Vector128<ulong> value1, Vector128<ulong> value2, Vector128<ulong> value3);

			public static void StoreVectorAndZip(ulong* address, (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3) value)
			{
				StoreAndZip3(address, value.Item1, value.Item2, value.Item3);
			}

			[NativeExtern(NativeTarget.C, "il2x_vst4q_u64", Header = "il2x_simd.h")]
			private static extern void StoreAndZip4(ulong* address, Vector128<ulong> value1, Vector128<ulong> value2, Vector128<ulong> value3, Vector128<ulong> value4);

			public static void StoreVectorAndZip(ulong* address, (Vector128<ulong> Value1, Vector128<ulong> Value2, Vector128<ulong> Value3, Vector128<ulong> Value4) value)
			{
				StoreAndZip4(address, value.Item1, value.Item2, value.Item3, value.Item4);
			}

			[NativeExtern(NativeTarget.C, "il2x_vqsubb_u8__u8_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> SubtractSaturateScalar(Vector64<byte> left, Vector64<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_vqsubh_s16__s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> SubtractSaturateScalar(Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "il2x_vqsubs_s32__s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> SubtractSaturateScalar(Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "il2x_vqsubb_s8__s8_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> SubtractSaturateScalar(Vector64<sbyte> left, Vector64<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_vqsubh_u16__u16_u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> SubtractSaturateScalar(Vector64<ushort> left, Vector64<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_vqsubs_u32__u32_u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> SubtractSaturateScalar(Vector64<uint> left, Vector64<uint> right);

			[NativeExtern(NativeTarget.C, "vtrn1_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> TransposeEven(Vector64<byte> left, Vector64<byte> right);

			[NativeExtern(NativeTarget.C, "vtrn1_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> TransposeEven(Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "vtrn1_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> TransposeEven(Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "vtrn1_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> TransposeEven(Vector64<sbyte> left, Vector64<sbyte> right);

			[NativeExtern(NativeTarget.C, "vtrn1_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> TransposeEven(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vtrn1_u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> TransposeEven(Vector64<ushort> left, Vector64<ushort> right);

			[NativeExtern(NativeTarget.C, "vtrn1_u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> TransposeEven(Vector64<uint> left, Vector64<uint> right);

			[NativeExtern(NativeTarget.C, "vtrn2_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> TransposeOdd(Vector64<byte> left, Vector64<byte> right);

			[NativeExtern(NativeTarget.C, "vtrn2_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> TransposeOdd(Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "vtrn2_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> TransposeOdd(Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "vtrn2_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> TransposeOdd(Vector64<sbyte> left, Vector64<sbyte> right);

			[NativeExtern(NativeTarget.C, "vtrn2_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> TransposeOdd(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vtrn2_u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> TransposeOdd(Vector64<ushort> left, Vector64<ushort> right);

			[NativeExtern(NativeTarget.C, "vtrn2_u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> TransposeOdd(Vector64<uint> left, Vector64<uint> right);

			[NativeExtern(NativeTarget.C, "vuzp1_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> UnzipEven(Vector64<byte> left, Vector64<byte> right);

			[NativeExtern(NativeTarget.C, "vuzp1_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> UnzipEven(Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "vuzp1_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> UnzipEven(Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "vuzp1_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> UnzipEven(Vector64<sbyte> left, Vector64<sbyte> right);

			[NativeExtern(NativeTarget.C, "vuzp1_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> UnzipEven(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vuzp1_u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> UnzipEven(Vector64<ushort> left, Vector64<ushort> right);

			[NativeExtern(NativeTarget.C, "vuzp1_u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> UnzipEven(Vector64<uint> left, Vector64<uint> right);

			[NativeExtern(NativeTarget.C, "vuzp2_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> UnzipOdd(Vector64<byte> left, Vector64<byte> right);

			[NativeExtern(NativeTarget.C, "vuzp2_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> UnzipOdd(Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "vuzp2_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> UnzipOdd(Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "vuzp2_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> UnzipOdd(Vector64<sbyte> left, Vector64<sbyte> right);

			[NativeExtern(NativeTarget.C, "vuzp2_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> UnzipOdd(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vuzp2_u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> UnzipOdd(Vector64<ushort> left, Vector64<ushort> right);

			[NativeExtern(NativeTarget.C, "vuzp2_u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> UnzipOdd(Vector64<uint> left, Vector64<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_vqtbl2q_u8", Header = "il2x_simd.h")]
			private static extern Vector128<byte> Lookup2(Vector128<byte> table1, Vector128<byte> table2, Vector128<byte> byteIndexes);

			public static Vector128<byte> VectorTableLookup((Vector128<byte>, Vector128<byte>) table, Vector128<byte> byteIndexes)
			{
				return Lookup2(table.Item1, table.Item2, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "il2x_vqtbl2q_s8", Header = "il2x_simd.h")]
			private static extern Vector128<sbyte> Lookup2(Vector128<sbyte> table1, Vector128<sbyte> table2, Vector128<sbyte> byteIndexes);

			public static Vector128<sbyte> VectorTableLookup((Vector128<sbyte>, Vector128<sbyte>) table, Vector128<sbyte> byteIndexes)
			{
				return Lookup2(table.Item1, table.Item2, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "il2x_vqtbl3q_u8", Header = "il2x_simd.h")]
			private static extern Vector128<byte> Lookup3(Vector128<byte> table1, Vector128<byte> table2, Vector128<byte> table3, Vector128<byte> byteIndexes);

			public static Vector128<byte> VectorTableLookup((Vector128<byte>, Vector128<byte>, Vector128<byte>) table, Vector128<byte> byteIndexes)
			{
				return Lookup3(table.Item1, table.Item2, table.Item3, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "il2x_vqtbl3q_s8", Header = "il2x_simd.h")]
			private static extern Vector128<sbyte> Lookup3(Vector128<sbyte> table1, Vector128<sbyte> table2, Vector128<sbyte> table3, Vector128<sbyte> byteIndexes);

			public static Vector128<sbyte> VectorTableLookup((Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>) table, Vector128<sbyte> byteIndexes)
			{
				return Lookup3(table.Item1, table.Item2, table.Item3, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "il2x_vqtbl4q_u8", Header = "il2x_simd.h")]
			private static extern Vector128<byte> Lookup4(Vector128<byte> table1, Vector128<byte> table2, Vector128<byte> table3, Vector128<byte> table4, Vector128<byte> byteIndexes);

			public static Vector128<byte> VectorTableLookup((Vector128<byte>, Vector128<byte>, Vector128<byte>, Vector128<byte>) table, Vector128<byte> byteIndexes)
			{
				return Lookup4(table.Item1, table.Item2, table.Item3, table.Item4, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "il2x_vqtbl4q_s8", Header = "il2x_simd.h")]
			private static extern Vector128<sbyte> Lookup4(Vector128<sbyte> table1, Vector128<sbyte> table2, Vector128<sbyte> table3, Vector128<sbyte> table4, Vector128<sbyte> byteIndexes);

			public static Vector128<sbyte> VectorTableLookup((Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>) table, Vector128<sbyte> byteIndexes)
			{
				return Lookup4(table.Item1, table.Item2, table.Item3, table.Item4, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "vqtbx1q_u8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> VectorTableLookupExtension(Vector128<byte> defaultValues, Vector128<byte> table, Vector128<byte> byteIndexes);

			[NativeExtern(NativeTarget.C, "il2x_vqtbx2q_u8", Header = "il2x_simd.h")]
			private static extern Vector128<byte> LookupExtension2(Vector128<byte> defaultValues, Vector128<byte> table1, Vector128<byte> table2, Vector128<byte> byteIndexes);

			public static Vector128<byte> VectorTableLookupExtension(Vector128<byte> defaultValues, (Vector128<byte>, Vector128<byte>) table, Vector128<byte> byteIndexes)
			{
				return LookupExtension2(defaultValues, table.Item1, table.Item2, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "il2x_vqtbx3q_u8", Header = "il2x_simd.h")]
			private static extern Vector128<byte> LookupExtension3(Vector128<byte> defaultValues, Vector128<byte> table1, Vector128<byte> table2, Vector128<byte> table3, Vector128<byte> byteIndexes);

			public static Vector128<byte> VectorTableLookupExtension(Vector128<byte> defaultValues, (Vector128<byte>, Vector128<byte>, Vector128<byte>) table, Vector128<byte> byteIndexes)
			{
				return LookupExtension3(defaultValues, table.Item1, table.Item2, table.Item3, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "il2x_vqtbx4q_u8", Header = "il2x_simd.h")]
			private static extern Vector128<byte> LookupExtension4(Vector128<byte> defaultValues, Vector128<byte> table1, Vector128<byte> table2, Vector128<byte> table3, Vector128<byte> table4, Vector128<byte> byteIndexes);

			public static Vector128<byte> VectorTableLookupExtension(Vector128<byte> defaultValues, (Vector128<byte>, Vector128<byte>, Vector128<byte>, Vector128<byte>) table, Vector128<byte> byteIndexes)
			{
				return LookupExtension4(defaultValues, table.Item1, table.Item2, table.Item3, table.Item4, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "il2x_vqtbx1q_s8__s8_s8_s8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> VectorTableLookupExtension(Vector128<sbyte> defaultValues, Vector128<sbyte> table, Vector128<sbyte> byteIndexes);

			[NativeExtern(NativeTarget.C, "il2x_vqtbx2q_s8", Header = "il2x_simd.h")]
			private static extern Vector128<sbyte> LookupExtension2(Vector128<sbyte> defaultValues, Vector128<sbyte> table1, Vector128<sbyte> table2, Vector128<sbyte> byteIndexes);

			public static Vector128<sbyte> VectorTableLookupExtension(Vector128<sbyte> defaultValues, (Vector128<sbyte>, Vector128<sbyte>) table, Vector128<sbyte> byteIndexes)
			{
				return LookupExtension2(defaultValues, table.Item1, table.Item2, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "il2x_vqtbx3q_s8", Header = "il2x_simd.h")]
			private static extern Vector128<sbyte> LookupExtension3(Vector128<sbyte> defaultValues, Vector128<sbyte> table1, Vector128<sbyte> table2, Vector128<sbyte> table3, Vector128<sbyte> byteIndexes);

			public static Vector128<sbyte> VectorTableLookupExtension(Vector128<sbyte> defaultValues, (Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>) table, Vector128<sbyte> byteIndexes)
			{
				return LookupExtension3(defaultValues, table.Item1, table.Item2, table.Item3, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "il2x_vqtbx4q_s8", Header = "il2x_simd.h")]
			private static extern Vector128<sbyte> LookupExtension4(Vector128<sbyte> defaultValues, Vector128<sbyte> table1, Vector128<sbyte> table2, Vector128<sbyte> table3, Vector128<sbyte> table4, Vector128<sbyte> byteIndexes);

			public static Vector128<sbyte> VectorTableLookupExtension(Vector128<sbyte> defaultValues, (Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>, Vector128<sbyte>) table, Vector128<sbyte> byteIndexes)
			{
				return LookupExtension4(defaultValues, table.Item1, table.Item2, table.Item3, table.Item4, byteIndexes);
			}

			[NativeExtern(NativeTarget.C, "vzip2_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ZipHigh(Vector64<byte> left, Vector64<byte> right);

			[NativeExtern(NativeTarget.C, "vzip2_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> ZipHigh(Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "vzip2_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> ZipHigh(Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "vzip2_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ZipHigh(Vector64<sbyte> left, Vector64<sbyte> right);

			[NativeExtern(NativeTarget.C, "vzip2_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> ZipHigh(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vzip2_u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ZipHigh(Vector64<ushort> left, Vector64<ushort> right);

			[NativeExtern(NativeTarget.C, "vzip2_u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ZipHigh(Vector64<uint> left, Vector64<uint> right);

			[NativeExtern(NativeTarget.C, "vzip1_u8", Header = "il2x_simd.h")]
			public static extern Vector64<byte> ZipLow(Vector64<byte> left, Vector64<byte> right);

			[NativeExtern(NativeTarget.C, "vzip1_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> ZipLow(Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "vzip1_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> ZipLow(Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "vzip1_s8", Header = "il2x_simd.h")]
			public static extern Vector64<sbyte> ZipLow(Vector64<sbyte> left, Vector64<sbyte> right);

			[NativeExtern(NativeTarget.C, "vzip1_f32", Header = "il2x_simd.h")]
			public static extern Vector64<float> ZipLow(Vector64<float> left, Vector64<float> right);

			[NativeExtern(NativeTarget.C, "vzip1_u16", Header = "il2x_simd.h")]
			public static extern Vector64<ushort> ZipLow(Vector64<ushort> left, Vector64<ushort> right);

			[NativeExtern(NativeTarget.C, "vzip1_u32", Header = "il2x_simd.h")]
			public static extern Vector64<uint> ZipLow(Vector64<uint> left, Vector64<uint> right);
		}
	}
}
