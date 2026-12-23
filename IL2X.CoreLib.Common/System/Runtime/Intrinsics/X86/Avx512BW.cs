using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>AVX-512 BW: 512 bit vectors of 8 and 16 bit integers.</summary>
	[InstructionSet(InstructionSet.Avx512BW)]
	public abstract unsafe class Avx512BW : Avx512F
	{
		internal Avx512BW() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm512_abs_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> Abs(Vector512<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm512_abs_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> Abs(Vector512<short> value);

		[NativeExtern(NativeTarget.C, "_mm512_add_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> Add(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_add_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> Add(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_add_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> Add(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_add_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> Add(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_sub_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> Subtract(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_sub_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> Subtract(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_sub_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> Subtract(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_sub_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> Subtract(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_adds_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> AddSaturate(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_adds_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> AddSaturate(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_adds_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> AddSaturate(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_adds_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> AddSaturate(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_subs_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> SubtractSaturate(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_subs_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> SubtractSaturate(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_subs_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> SubtractSaturate(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_subs_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> SubtractSaturate(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_max_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> Max(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_max_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> Max(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_max_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> Max(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_max_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> Max(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_min_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> Min(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_min_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> Min(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_min_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> Min(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_min_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> Min(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_avg_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> Average(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_avg_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> Average(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_mulhi_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> MultiplyHigh(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_mulhi_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> MultiplyHigh(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_mulhrs_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> MultiplyHighRoundScale(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_mullo_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> MultiplyLow(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_mullo_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> MultiplyLow(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_madd_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<int> MultiplyAddAdjacent(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_maddubs_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> MultiplyAddAdjacent(Vector512<byte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_packs_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> PackSignedSaturate(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_packs_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<short> PackSignedSaturate(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_packus_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<byte> PackUnsignedSaturate(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_packus_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> PackUnsignedSaturate(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpeq_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> CompareEqual(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpeq_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> CompareEqual(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpeq_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> CompareEqual(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpeq_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> CompareEqual(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpgt_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> CompareGreaterThan(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpgt_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> CompareGreaterThan(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpgt_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> CompareGreaterThan(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpgt_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> CompareGreaterThan(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpge_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> CompareGreaterThanOrEqual(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpge_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> CompareGreaterThanOrEqual(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpge_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> CompareGreaterThanOrEqual(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpge_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> CompareGreaterThanOrEqual(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmplt_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> CompareLessThan(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmplt_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> CompareLessThan(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmplt_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> CompareLessThan(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmplt_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> CompareLessThan(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmple_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> CompareLessThanOrEqual(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmple_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> CompareLessThanOrEqual(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmple_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> CompareLessThanOrEqual(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmple_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> CompareLessThanOrEqual(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpneq_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> CompareNotEqual(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpneq_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> CompareNotEqual(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpneq_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> CompareNotEqual(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpneq_epu16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> CompareNotEqual(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_blendv_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> BlendVariable(Vector512<sbyte> left, Vector512<sbyte> right, Vector512<sbyte> mask);

		[NativeExtern(NativeTarget.C, "il2x_mm512_blendv_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> BlendVariable(Vector512<byte> left, Vector512<byte> right, Vector512<byte> mask);

		[NativeExtern(NativeTarget.C, "il2x_mm512_blendv_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> BlendVariable(Vector512<short> left, Vector512<short> right, Vector512<short> mask);

		[NativeExtern(NativeTarget.C, "il2x_mm512_blendv_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> BlendVariable(Vector512<ushort> left, Vector512<ushort> right, Vector512<ushort> mask);

		[NativeExtern(NativeTarget.C, "_mm512_slli_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ShiftLeftLogical(Vector512<short> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_sll_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ShiftLeftLogical(Vector512<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "_mm512_sllv_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ShiftLeftLogicalVariable(Vector512<short> value, Vector512<ushort> count);

		[NativeExtern(NativeTarget.C, "_mm512_slli_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ShiftLeftLogical(Vector512<ushort> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_sll_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ShiftLeftLogical(Vector512<ushort> value, Vector128<ushort> count);

		[NativeExtern(NativeTarget.C, "_mm512_sllv_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ShiftLeftLogicalVariable(Vector512<ushort> value, Vector512<ushort> count);

		[NativeExtern(NativeTarget.C, "_mm512_srli_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ShiftRightLogical(Vector512<short> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_srl_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ShiftRightLogical(Vector512<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "_mm512_srlv_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ShiftRightLogicalVariable(Vector512<short> value, Vector512<ushort> count);

		[NativeExtern(NativeTarget.C, "_mm512_srli_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ShiftRightLogical(Vector512<ushort> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_srl_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ShiftRightLogical(Vector512<ushort> value, Vector128<ushort> count);

		[NativeExtern(NativeTarget.C, "_mm512_srlv_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ShiftRightLogicalVariable(Vector512<ushort> value, Vector512<ushort> count);

		[NativeExtern(NativeTarget.C, "_mm512_srai_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ShiftRightArithmetic(Vector512<short> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_sra_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ShiftRightArithmetic(Vector512<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "_mm512_srav_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ShiftRightArithmeticVariable(Vector512<short> value, Vector512<ushort> count);

		[NativeExtern(NativeTarget.C, "_mm512_bslli_epi128", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> ShiftLeftLogical128BitLane(Vector512<sbyte> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm512_bsrli_epi128", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> ShiftRightLogical128BitLane(Vector512<sbyte> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm512_shuffle_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> Shuffle(Vector512<sbyte> value, Vector512<sbyte> mask);

		[NativeExtern(NativeTarget.C, "_mm512_alignr_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> AlignRight(Vector512<sbyte> left, Vector512<sbyte> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm512_bslli_epi128", Header = "il2x_simd.h")]
		public static extern Vector512<byte> ShiftLeftLogical128BitLane(Vector512<byte> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm512_bsrli_epi128", Header = "il2x_simd.h")]
		public static extern Vector512<byte> ShiftRightLogical128BitLane(Vector512<byte> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm512_shuffle_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> Shuffle(Vector512<byte> value, Vector512<byte> mask);

		[NativeExtern(NativeTarget.C, "_mm512_alignr_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> AlignRight(Vector512<byte> left, Vector512<byte> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm512_shufflehi_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ShuffleHigh(Vector512<short> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_shufflelo_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ShuffleLow(Vector512<short> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_shufflehi_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ShuffleHigh(Vector512<ushort> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_shufflelo_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ShuffleLow(Vector512<ushort> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_sad_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> SumAbsoluteDifferences(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpackhi_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> UnpackHigh(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpackhi_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> UnpackHigh(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpackhi_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> UnpackHigh(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpackhi_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> UnpackHigh(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpacklo_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> UnpackLow(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpacklo_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> UnpackLow(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpacklo_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> UnpackLow(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpacklo_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> UnpackLow(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_broadcastb_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> BroadcastScalarToVector512(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm512_broadcastb_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> BroadcastScalarToVector512(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "_mm512_broadcastw_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> BroadcastScalarToVector512(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "_mm512_broadcastw_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> BroadcastScalarToVector512(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi8_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ConvertToVector512Int16(Vector256<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu8_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> ConvertToVector512Int16(Vector256<byte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi8_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ConvertToVector512UInt16(Vector256<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu8_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> ConvertToVector512UInt16(Vector256<byte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi16_epi8", Header = "il2x_simd.h")]
		public static extern Vector256<byte> ConvertToVector256Byte(Vector512<short> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi16_epi8", Header = "il2x_simd.h")]
		public static extern Vector256<byte> ConvertToVector256Byte(Vector512<ushort> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi16_epi8", Header = "il2x_simd.h")]
		public static extern Vector256<sbyte> ConvertToVector256SByte(Vector512<short> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi16_epi8", Header = "il2x_simd.h")]
		public static extern Vector256<sbyte> ConvertToVector256SByte(Vector512<ushort> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtsepi16_epi8", Header = "il2x_simd.h")]
		public static extern Vector256<sbyte> ConvertToVector256SByteWithSaturation(Vector512<short> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtusepi16_epi8", Header = "il2x_simd.h")]
		public static extern Vector256<byte> ConvertToVector256ByteWithSaturation(Vector512<ushort> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_permutexvar_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> PermuteVar32x16(Vector512<short> left, Vector512<short> control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_permutexvar_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> PermuteVar32x16(Vector512<ushort> left, Vector512<ushort> control);

		[NativeExtern(NativeTarget.C, "_mm512_permutex2var_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> PermuteVar32x16x2(Vector512<short> lower, Vector512<short> indices, Vector512<short> upper);

		[NativeExtern(NativeTarget.C, "_mm512_permutex2var_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> PermuteVar32x16x2(Vector512<ushort> lower, Vector512<ushort> indices, Vector512<ushort> upper);

		public static new Vector512<byte> LoadVector512(byte* address) => Avx512F.LoadVector512(address);

		public static new Vector512<short> LoadVector512(short* address) => Avx512F.LoadVector512(address);

		public static new Vector512<sbyte> LoadVector512(sbyte* address) => Avx512F.LoadVector512(address);

		public static new Vector512<ushort> LoadVector512(ushort* address) => Avx512F.LoadVector512(address);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_loadu_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<byte> MaskLoad(byte* address, Vector512<byte> mask, Vector512<byte> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_loadu_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<short> MaskLoad(short* address, Vector512<short> mask, Vector512<short> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_loadu_epi8", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> MaskLoad(sbyte* address, Vector512<sbyte> mask, Vector512<sbyte> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_loadu_epi16", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> MaskLoad(ushort* address, Vector512<ushort> mask, Vector512<ushort> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_storeu_epi8", Header = "il2x_simd.h")]
		public static extern void MaskStore(byte* address, Vector512<byte> mask, Vector512<byte> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_storeu_epi16", Header = "il2x_simd.h")]
		public static extern void MaskStore(short* address, Vector512<short> mask, Vector512<short> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_storeu_epi8", Header = "il2x_simd.h")]
		public static extern void MaskStore(sbyte* address, Vector512<sbyte> mask, Vector512<sbyte> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_storeu_epi16", Header = "il2x_simd.h")]
		public static extern void MaskStore(ushort* address, Vector512<ushort> mask, Vector512<ushort> source);

		[NativeExtern(NativeTarget.C, "il2x_mm256_movemask_epi8_k", Header = "il2x_simd.h")]
		public static new extern int MoveMask(Vector256<byte> value);

		[NativeExtern(NativeTarget.C, "il2x_mm256_movemask_epi8_k", Header = "il2x_simd.h")]
		public static new extern int MoveMask(Vector256<sbyte> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_movemask_epi8_k", Header = "il2x_simd.h")]
		public static extern long MoveMask(Vector512<byte> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_movemask_epi16_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector512<short> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_movemask_epi8_k", Header = "il2x_simd.h")]
		public static extern long MoveMask(Vector512<sbyte> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_movemask_epi16_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector512<ushort> value);

		public static new void Store(byte* address, Vector512<byte> source) => Avx512F.Store(address, source);

		public static new void Store(short* address, Vector512<short> source) => Avx512F.Store(address, source);

		public static new void Store(sbyte* address, Vector512<sbyte> source) => Avx512F.Store(address, source);

		public static new void Store(ushort* address, Vector512<ushort> source) => Avx512F.Store(address, source);

		[NativeExtern(NativeTarget.C, "_mm512_dbsad_epu8", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> SumAbsoluteDifferencesInBlock32(Vector512<byte> left, Vector512<byte> right, [ConstantExpected] byte control);

		/// <summary>The instructions on 128 and 256 bit vectors (AVX-512 VL), which IL2X always has together with the ones on 512 bit vectors.</summary>
		[InstructionSet(InstructionSet.Avx512BW)]
		public new abstract class VL : Avx512F.VL
		{
			internal VL() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpeq_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> CompareEqual(Vector256<sbyte> left, Vector256<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpeq_epu8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> CompareEqual(Vector256<byte> left, Vector256<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpeq_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> CompareEqual(Vector256<short> left, Vector256<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpeq_epu16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> CompareEqual(Vector256<ushort> left, Vector256<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpgt_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> CompareGreaterThan(Vector256<sbyte> left, Vector256<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpgt_epu8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> CompareGreaterThan(Vector256<byte> left, Vector256<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpgt_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> CompareGreaterThan(Vector256<short> left, Vector256<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpgt_epu16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> CompareGreaterThan(Vector256<ushort> left, Vector256<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpge_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> CompareGreaterThanOrEqual(Vector256<sbyte> left, Vector256<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpge_epu8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> CompareGreaterThanOrEqual(Vector256<byte> left, Vector256<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpge_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> CompareGreaterThanOrEqual(Vector256<short> left, Vector256<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpge_epu16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> CompareGreaterThanOrEqual(Vector256<ushort> left, Vector256<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmplt_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> CompareLessThan(Vector256<sbyte> left, Vector256<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmplt_epu8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> CompareLessThan(Vector256<byte> left, Vector256<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmplt_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> CompareLessThan(Vector256<short> left, Vector256<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmplt_epu16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> CompareLessThan(Vector256<ushort> left, Vector256<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmple_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> CompareLessThanOrEqual(Vector256<sbyte> left, Vector256<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmple_epu8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> CompareLessThanOrEqual(Vector256<byte> left, Vector256<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmple_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> CompareLessThanOrEqual(Vector256<short> left, Vector256<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmple_epu16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> CompareLessThanOrEqual(Vector256<ushort> left, Vector256<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpneq_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> CompareNotEqual(Vector256<sbyte> left, Vector256<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpneq_epu8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> CompareNotEqual(Vector256<byte> left, Vector256<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpneq_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> CompareNotEqual(Vector256<short> left, Vector256<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpneq_epu16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> CompareNotEqual(Vector256<ushort> left, Vector256<ushort> right);

			[NativeExtern(NativeTarget.C, "_mm256_sllv_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> ShiftLeftLogicalVariable(Vector256<short> value, Vector256<ushort> count);

			[NativeExtern(NativeTarget.C, "_mm256_sllv_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> ShiftLeftLogicalVariable(Vector256<ushort> value, Vector256<ushort> count);

			[NativeExtern(NativeTarget.C, "_mm256_srlv_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> ShiftRightLogicalVariable(Vector256<short> value, Vector256<ushort> count);

			[NativeExtern(NativeTarget.C, "_mm256_srlv_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> ShiftRightLogicalVariable(Vector256<ushort> value, Vector256<ushort> count);

			[NativeExtern(NativeTarget.C, "_mm256_srav_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> ShiftRightArithmeticVariable(Vector256<short> value, Vector256<ushort> count);

			[NativeExtern(NativeTarget.C, "il2x_mm256_permutexvar_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> PermuteVar16x16(Vector256<short> left, Vector256<short> control);

			[NativeExtern(NativeTarget.C, "il2x_mm256_permutexvar_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> PermuteVar16x16(Vector256<ushort> left, Vector256<ushort> control);

			[NativeExtern(NativeTarget.C, "_mm256_permutex2var_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> PermuteVar16x16x2(Vector256<short> lower, Vector256<short> indices, Vector256<short> upper);

			[NativeExtern(NativeTarget.C, "_mm256_permutex2var_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> PermuteVar16x16x2(Vector256<ushort> lower, Vector256<ushort> indices, Vector256<ushort> upper);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector256<short> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector256<ushort> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector256<short> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtusepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128ByteWithSaturation(Vector256<ushort> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtsepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByteWithSaturation(Vector256<short> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpeq_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> CompareEqual(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpeq_epu8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> CompareEqual(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpeq_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> CompareEqual(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpeq_epu16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> CompareEqual(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpgt_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> CompareGreaterThan(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpgt_epu8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> CompareGreaterThan(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpgt_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> CompareGreaterThan(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpgt_epu16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> CompareGreaterThan(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpge_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> CompareGreaterThanOrEqual(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpge_epu8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> CompareGreaterThanOrEqual(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpge_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> CompareGreaterThanOrEqual(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpge_epu16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> CompareGreaterThanOrEqual(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmplt_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> CompareLessThan(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmplt_epu8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> CompareLessThan(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmplt_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> CompareLessThan(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmplt_epu16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> CompareLessThan(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmple_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> CompareLessThanOrEqual(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmple_epu8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> CompareLessThanOrEqual(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmple_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> CompareLessThanOrEqual(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmple_epu16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> CompareLessThanOrEqual(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpneq_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> CompareNotEqual(Vector128<sbyte> left, Vector128<sbyte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpneq_epu8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> CompareNotEqual(Vector128<byte> left, Vector128<byte> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpneq_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> CompareNotEqual(Vector128<short> left, Vector128<short> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpneq_epu16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> CompareNotEqual(Vector128<ushort> left, Vector128<ushort> right);

			[NativeExtern(NativeTarget.C, "_mm_sllv_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ShiftLeftLogicalVariable(Vector128<short> value, Vector128<ushort> count);

			[NativeExtern(NativeTarget.C, "_mm_sllv_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ShiftLeftLogicalVariable(Vector128<ushort> value, Vector128<ushort> count);

			[NativeExtern(NativeTarget.C, "_mm_srlv_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ShiftRightLogicalVariable(Vector128<short> value, Vector128<ushort> count);

			[NativeExtern(NativeTarget.C, "_mm_srlv_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ShiftRightLogicalVariable(Vector128<ushort> value, Vector128<ushort> count);

			[NativeExtern(NativeTarget.C, "_mm_srav_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ShiftRightArithmeticVariable(Vector128<short> value, Vector128<ushort> count);

			[NativeExtern(NativeTarget.C, "il2x_mm_permutexvar_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> PermuteVar8x16(Vector128<short> left, Vector128<short> control);

			[NativeExtern(NativeTarget.C, "il2x_mm_permutexvar_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> PermuteVar8x16(Vector128<ushort> left, Vector128<ushort> control);

			[NativeExtern(NativeTarget.C, "_mm_permutex2var_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> PermuteVar8x16x2(Vector128<short> lower, Vector128<short> indices, Vector128<short> upper);

			[NativeExtern(NativeTarget.C, "_mm_permutex2var_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> PermuteVar8x16x2(Vector128<ushort> lower, Vector128<ushort> indices, Vector128<ushort> upper);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector128<short> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector128<ushort> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector128<short> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtusepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128ByteWithSaturation(Vector128<ushort> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByteWithSaturation(Vector128<short> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_blend_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> BlendVariable(Vector128<byte> left, Vector128<byte> right, Vector128<byte> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_blend_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> BlendVariable(Vector128<short> left, Vector128<short> right, Vector128<short> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_blend_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> BlendVariable(Vector128<sbyte> left, Vector128<sbyte> right, Vector128<sbyte> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_blend_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> BlendVariable(Vector128<ushort> left, Vector128<ushort> right, Vector128<ushort> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_blend_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> BlendVariable(Vector256<byte> left, Vector256<byte> right, Vector256<byte> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_blend_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> BlendVariable(Vector256<short> left, Vector256<short> right, Vector256<short> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_blend_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> BlendVariable(Vector256<sbyte> left, Vector256<sbyte> right, Vector256<sbyte> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_blend_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> BlendVariable(Vector256<ushort> left, Vector256<ushort> right, Vector256<ushort> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_loadu_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> MaskLoad(byte* address, Vector128<byte> mask, Vector128<byte> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_loadu_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<byte> MaskLoad(byte* address, Vector256<byte> mask, Vector256<byte> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_loadu_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> MaskLoad(short* address, Vector128<short> mask, Vector128<short> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_loadu_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<short> MaskLoad(short* address, Vector256<short> mask, Vector256<short> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_loadu_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> MaskLoad(sbyte* address, Vector128<sbyte> mask, Vector128<sbyte> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_loadu_epi8", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> MaskLoad(sbyte* address, Vector256<sbyte> mask, Vector256<sbyte> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_loadu_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> MaskLoad(ushort* address, Vector128<ushort> mask, Vector128<ushort> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_loadu_epi16", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> MaskLoad(ushort* address, Vector256<ushort> mask, Vector256<ushort> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_storeu_epi8", Header = "il2x_simd.h")]
			public static extern void MaskStore(byte* address, Vector128<byte> mask, Vector128<byte> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_storeu_epi8", Header = "il2x_simd.h")]
			public static extern void MaskStore(byte* address, Vector256<byte> mask, Vector256<byte> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_storeu_epi16", Header = "il2x_simd.h")]
			public static extern void MaskStore(short* address, Vector128<short> mask, Vector128<short> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_storeu_epi16", Header = "il2x_simd.h")]
			public static extern void MaskStore(short* address, Vector256<short> mask, Vector256<short> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_storeu_epi8", Header = "il2x_simd.h")]
			public static extern void MaskStore(sbyte* address, Vector128<sbyte> mask, Vector128<sbyte> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_storeu_epi8", Header = "il2x_simd.h")]
			public static extern void MaskStore(sbyte* address, Vector256<sbyte> mask, Vector256<sbyte> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_storeu_epi16", Header = "il2x_simd.h")]
			public static extern void MaskStore(ushort* address, Vector128<ushort> mask, Vector128<ushort> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_storeu_epi16", Header = "il2x_simd.h")]
			public static extern void MaskStore(ushort* address, Vector256<ushort> mask, Vector256<ushort> source);

			[NativeExtern(NativeTarget.C, "_mm_dbsad_epu8", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> SumAbsoluteDifferencesInBlock32(Vector128<byte> left, Vector128<byte> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_dbsad_epu8", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> SumAbsoluteDifferencesInBlock32(Vector256<byte> left, Vector256<byte> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector128<ushort> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi16_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector256<ushort> value);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Avx512BW, Is64Bit = true)]
		public new abstract class X64 : Avx512F.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
