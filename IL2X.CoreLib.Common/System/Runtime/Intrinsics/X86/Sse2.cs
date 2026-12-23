using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>SSE2: 128 bit vectors of double precision numbers and of integers.</summary>
	[InstructionSet(InstructionSet.Sse2)]
	public abstract unsafe class Sse2 : Sse
	{
		internal Sse2() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_add_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Add(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Subtract(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_mul_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Multiply(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_div_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Divide(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_and_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> And(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_or_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Or(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_xor_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Xor(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_andnot_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> AndNot(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_min_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Min(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_max_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Max(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_add_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> AddScalar(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> SubtractScalar(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_mul_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplyScalar(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_div_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> DivideScalar(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_min_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MinScalar(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_max_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MaxScalar(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_sqrt_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Sqrt(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_sqrt_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> SqrtScalar(Vector128<double> upper, Vector128<double> value);

		public static Vector128<double> SqrtScalar(Vector128<double> value) => SqrtScalar(value, value);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpneq_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareNotEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmplt_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareLessThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmple_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareLessThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpgt_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareGreaterThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpge_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareGreaterThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnlt_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareNotLessThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnle_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareNotLessThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpngt_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareNotGreaterThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnge_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareNotGreaterThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpord_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareOrdered(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpunord_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareUnordered(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpneq_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarNotEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmplt_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarLessThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmple_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarLessThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpgt_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarGreaterThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpge_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarGreaterThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnlt_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarNotLessThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnle_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarNotLessThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpngt_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarNotGreaterThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpnge_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarNotGreaterThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpord_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarOrdered(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpunord_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CompareScalarUnordered(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_comieq_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_comineq_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedNotEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_comilt_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedLessThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_comile_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedLessThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_comigt_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedGreaterThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_comige_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarOrderedGreaterThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomieq_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomineq_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedNotEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomilt_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedLessThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomile_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedLessThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomigt_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedGreaterThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_ucomige_sd", Header = "il2x_simd.h")]
		public static extern bool CompareScalarUnorderedGreaterThanOrEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_add_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Add(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_add_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Add(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_add_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Add(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_add_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Add(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_add_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Add(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_add_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Add(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_add_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> Add(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_add_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Add(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Subtract(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Subtract(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Subtract(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Subtract(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Subtract(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Subtract(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> Subtract(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_sub_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Subtract(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_adds_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> AddSaturate(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_adds_epu8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> AddSaturate(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_adds_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> AddSaturate(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_adds_epu16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AddSaturate(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_subs_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> SubtractSaturate(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_subs_epu8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> SubtractSaturate(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_subs_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> SubtractSaturate(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_subs_epu16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> SubtractSaturate(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_and_si128", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> And(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_and_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> And(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_and_si128", Header = "il2x_simd.h")]
		public static extern Vector128<short> And(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_and_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> And(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_and_si128", Header = "il2x_simd.h")]
		public static extern Vector128<int> And(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_and_si128", Header = "il2x_simd.h")]
		public static extern Vector128<uint> And(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_and_si128", Header = "il2x_simd.h")]
		public static extern Vector128<long> And(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_and_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> And(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_or_si128", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Or(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_or_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Or(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_or_si128", Header = "il2x_simd.h")]
		public static extern Vector128<short> Or(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_or_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Or(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_or_si128", Header = "il2x_simd.h")]
		public static extern Vector128<int> Or(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_or_si128", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Or(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_or_si128", Header = "il2x_simd.h")]
		public static extern Vector128<long> Or(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_or_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Or(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_xor_si128", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Xor(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_xor_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Xor(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_xor_si128", Header = "il2x_simd.h")]
		public static extern Vector128<short> Xor(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_xor_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Xor(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_xor_si128", Header = "il2x_simd.h")]
		public static extern Vector128<int> Xor(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_xor_si128", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Xor(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_xor_si128", Header = "il2x_simd.h")]
		public static extern Vector128<long> Xor(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_xor_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Xor(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_andnot_si128", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> AndNot(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_andnot_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> AndNot(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_andnot_si128", Header = "il2x_simd.h")]
		public static extern Vector128<short> AndNot(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_andnot_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> AndNot(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_andnot_si128", Header = "il2x_simd.h")]
		public static extern Vector128<int> AndNot(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_andnot_si128", Header = "il2x_simd.h")]
		public static extern Vector128<uint> AndNot(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_andnot_si128", Header = "il2x_simd.h")]
		public static extern Vector128<long> AndNot(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_andnot_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> AndNot(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_avg_epu8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Average(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_avg_epu16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Average(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> CompareEqual(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> CompareEqual(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> CompareEqual(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> CompareEqual(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> CompareEqual(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> CompareEqual(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpgt_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> CompareGreaterThan(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpgt_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> CompareGreaterThan(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpgt_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> CompareGreaterThan(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_cmplt_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> CompareLessThan(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_cmplt_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> CompareLessThan(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_cmplt_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> CompareLessThan(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_cvtsd_si32", Header = "il2x_simd.h")]
		public static extern int ConvertToInt32(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtsi128_si32", Header = "il2x_simd.h")]
		public static extern int ConvertToInt32(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtsi128_si32", Header = "il2x_simd.h")]
		public static extern uint ConvertToUInt32(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "_mm_cvttsd_si32", Header = "il2x_simd.h")]
		public static extern int ConvertToInt32WithTruncation(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtps_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtpd_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_cvttps_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32WithTruncation(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_cvttpd_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32WithTruncation(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepi32_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertToVector128Single(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtpd_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertToVector128Single(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepi32_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ConvertToVector128Double(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtps_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ConvertToVector128Double(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtsi32_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ConvertScalarToVector128Double(Vector128<double> upper, int value);

		[NativeExtern(NativeTarget.C, "_mm_cvtss_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ConvertScalarToVector128Double(Vector128<double> upper, Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtsd_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertScalarToVector128Single(Vector128<float> upper, Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtsi32_si128", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertScalarToVector128Int32(int value);

		[NativeExtern(NativeTarget.C, "_mm_cvtsi32_si128", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ConvertScalarToVector128UInt32(uint value);

		[NativeExtern(NativeTarget.C, "_mm_extract_epi16", Header = "il2x_simd.h")]
		public static extern ushort Extract(Vector128<ushort> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm_insert_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Insert(Vector128<short> value, short data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm_insert_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Insert(Vector128<ushort> value, ushort data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm_loadu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> LoadVector128(sbyte* address);

		[NativeExtern(NativeTarget.C, "_mm_loadu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> LoadVector128(byte* address);

		[NativeExtern(NativeTarget.C, "_mm_loadu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<short> LoadVector128(short* address);

		[NativeExtern(NativeTarget.C, "_mm_loadu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> LoadVector128(ushort* address);

		[NativeExtern(NativeTarget.C, "_mm_loadu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<int> LoadVector128(int* address);

		[NativeExtern(NativeTarget.C, "_mm_loadu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<uint> LoadVector128(uint* address);

		[NativeExtern(NativeTarget.C, "_mm_loadu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<long> LoadVector128(long* address);

		[NativeExtern(NativeTarget.C, "_mm_loadu_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> LoadVector128(ulong* address);

		[NativeExtern(NativeTarget.C, "_mm_loadu_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> LoadVector128(double* address);

		[NativeExtern(NativeTarget.C, "_mm_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> LoadAlignedVector128(sbyte* address);

		[NativeExtern(NativeTarget.C, "_mm_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> LoadAlignedVector128(byte* address);

		[NativeExtern(NativeTarget.C, "_mm_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<short> LoadAlignedVector128(short* address);

		[NativeExtern(NativeTarget.C, "_mm_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> LoadAlignedVector128(ushort* address);

		[NativeExtern(NativeTarget.C, "_mm_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<int> LoadAlignedVector128(int* address);

		[NativeExtern(NativeTarget.C, "_mm_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<uint> LoadAlignedVector128(uint* address);

		[NativeExtern(NativeTarget.C, "_mm_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<long> LoadAlignedVector128(long* address);

		[NativeExtern(NativeTarget.C, "_mm_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> LoadAlignedVector128(ulong* address);

		[NativeExtern(NativeTarget.C, "_mm_load_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> LoadAlignedVector128(double* address);

		[NativeExtern(NativeTarget.C, "_mm_load_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> LoadScalarVector128(double* address);

		[NativeExtern(NativeTarget.C, "_mm_loadl_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> LoadScalarVector128(long* address);

		[NativeExtern(NativeTarget.C, "_mm_loadl_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> LoadScalarVector128(ulong* address);

		[NativeExtern(NativeTarget.C, "_mm_loadh_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> LoadHigh(Vector128<double> lower, double* address);

		[NativeExtern(NativeTarget.C, "_mm_loadl_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> LoadLow(Vector128<double> upper, double* address);

		[NativeExtern(NativeTarget.C, "_mm_storeu_si128", Header = "il2x_simd.h")]
		public static extern void Store(sbyte* address, Vector128<sbyte> source);

		[NativeExtern(NativeTarget.C, "_mm_storeu_si128", Header = "il2x_simd.h")]
		public static extern void Store(byte* address, Vector128<byte> source);

		[NativeExtern(NativeTarget.C, "_mm_storeu_si128", Header = "il2x_simd.h")]
		public static extern void Store(short* address, Vector128<short> source);

		[NativeExtern(NativeTarget.C, "_mm_storeu_si128", Header = "il2x_simd.h")]
		public static extern void Store(ushort* address, Vector128<ushort> source);

		[NativeExtern(NativeTarget.C, "_mm_storeu_si128", Header = "il2x_simd.h")]
		public static extern void Store(int* address, Vector128<int> source);

		[NativeExtern(NativeTarget.C, "_mm_storeu_si128", Header = "il2x_simd.h")]
		public static extern void Store(uint* address, Vector128<uint> source);

		[NativeExtern(NativeTarget.C, "_mm_storeu_si128", Header = "il2x_simd.h")]
		public static extern void Store(long* address, Vector128<long> source);

		[NativeExtern(NativeTarget.C, "_mm_storeu_si128", Header = "il2x_simd.h")]
		public static extern void Store(ulong* address, Vector128<ulong> source);

		[NativeExtern(NativeTarget.C, "_mm_storeu_pd", Header = "il2x_simd.h")]
		public static extern void Store(double* address, Vector128<double> source);

		[NativeExtern(NativeTarget.C, "_mm_store_si128", Header = "il2x_simd.h")]
		public static extern void StoreAligned(sbyte* address, Vector128<sbyte> source);

		[NativeExtern(NativeTarget.C, "_mm_store_si128", Header = "il2x_simd.h")]
		public static extern void StoreAligned(byte* address, Vector128<byte> source);

		[NativeExtern(NativeTarget.C, "_mm_store_si128", Header = "il2x_simd.h")]
		public static extern void StoreAligned(short* address, Vector128<short> source);

		[NativeExtern(NativeTarget.C, "_mm_store_si128", Header = "il2x_simd.h")]
		public static extern void StoreAligned(ushort* address, Vector128<ushort> source);

		[NativeExtern(NativeTarget.C, "_mm_store_si128", Header = "il2x_simd.h")]
		public static extern void StoreAligned(int* address, Vector128<int> source);

		[NativeExtern(NativeTarget.C, "_mm_store_si128", Header = "il2x_simd.h")]
		public static extern void StoreAligned(uint* address, Vector128<uint> source);

		[NativeExtern(NativeTarget.C, "_mm_store_si128", Header = "il2x_simd.h")]
		public static extern void StoreAligned(long* address, Vector128<long> source);

		[NativeExtern(NativeTarget.C, "_mm_store_si128", Header = "il2x_simd.h")]
		public static extern void StoreAligned(ulong* address, Vector128<ulong> source);

		[NativeExtern(NativeTarget.C, "_mm_store_pd", Header = "il2x_simd.h")]
		public static extern void StoreAligned(double* address, Vector128<double> source);

		[NativeExtern(NativeTarget.C, "_mm_stream_si128", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(sbyte* address, Vector128<sbyte> source);

		[NativeExtern(NativeTarget.C, "_mm_stream_si128", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(byte* address, Vector128<byte> source);

		[NativeExtern(NativeTarget.C, "_mm_stream_si128", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(short* address, Vector128<short> source);

		[NativeExtern(NativeTarget.C, "_mm_stream_si128", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(ushort* address, Vector128<ushort> source);

		[NativeExtern(NativeTarget.C, "_mm_stream_si128", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(int* address, Vector128<int> source);

		[NativeExtern(NativeTarget.C, "_mm_stream_si128", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(uint* address, Vector128<uint> source);

		[NativeExtern(NativeTarget.C, "_mm_stream_si128", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(long* address, Vector128<long> source);

		[NativeExtern(NativeTarget.C, "_mm_stream_si128", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(ulong* address, Vector128<ulong> source);

		[NativeExtern(NativeTarget.C, "_mm_stream_pd", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(double* address, Vector128<double> source);

		[NativeExtern(NativeTarget.C, "_mm_store_sd", Header = "il2x_simd.h")]
		public static extern void StoreScalar(double* address, Vector128<double> source);

		[NativeExtern(NativeTarget.C, "_mm_storel_epi64", Header = "il2x_simd.h")]
		public static extern void StoreScalar(long* address, Vector128<long> source);

		[NativeExtern(NativeTarget.C, "_mm_storel_epi64", Header = "il2x_simd.h")]
		public static extern void StoreScalar(ulong* address, Vector128<ulong> source);

		[NativeExtern(NativeTarget.C, "_mm_storeh_pd", Header = "il2x_simd.h")]
		public static extern void StoreHigh(double* address, Vector128<double> source);

		[NativeExtern(NativeTarget.C, "_mm_storel_pd", Header = "il2x_simd.h")]
		public static extern void StoreLow(double* address, Vector128<double> source);

		[NativeExtern(NativeTarget.C, "_mm_stream_si32", Header = "il2x_simd.h")]
		public static extern void StoreNonTemporal(int* address, int value);

		[NativeExtern(NativeTarget.C, "_mm_stream_si32", Header = "il2x_simd.h")]
		public static extern void StoreNonTemporal(uint* address, uint value);

		[NativeExtern(NativeTarget.C, "_mm_lfence", Header = "il2x_simd.h")]
		public static extern void LoadFence();

		[NativeExtern(NativeTarget.C, "_mm_mfence", Header = "il2x_simd.h")]
		public static extern void MemoryFence();

		[NativeExtern(NativeTarget.C, "_mm_max_epu8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Max(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_max_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Max(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_min_epu8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Min(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_min_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Min(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_movemask_epi8", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm_movemask_epi8", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "_mm_movemask_pd", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_move_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MoveScalar(Vector128<double> upper, Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_move_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> MoveScalar(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "_mm_move_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> MoveScalar(Vector128<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm_mul_epu32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> Multiply(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_mulhi_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyHigh(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_mulhi_epu16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyHigh(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_mullo_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyLow(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_mullo_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultiplyLow(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_madd_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyAddAdjacent(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_packs_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> PackSignedSaturate(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_packs_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<short> PackSignedSaturate(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_packus_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<byte> PackUnsignedSaturate(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_slli_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLeftLogical(Vector128<short> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_sll_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLeftLogical(Vector128<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "_mm_slli_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLeftLogical(Vector128<ushort> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_sll_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLeftLogical(Vector128<ushort> value, Vector128<ushort> count);

		[NativeExtern(NativeTarget.C, "_mm_slli_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLeftLogical(Vector128<int> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_sll_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLeftLogical(Vector128<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "_mm_slli_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLeftLogical(Vector128<uint> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_sll_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLeftLogical(Vector128<uint> value, Vector128<uint> count);

		[NativeExtern(NativeTarget.C, "_mm_slli_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLeftLogical(Vector128<long> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_sll_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLeftLogical(Vector128<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "_mm_slli_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLeftLogical(Vector128<ulong> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_sll_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLeftLogical(Vector128<ulong> value, Vector128<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm_srli_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightLogical(Vector128<short> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_srl_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightLogical(Vector128<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "_mm_srli_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightLogical(Vector128<ushort> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_srl_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightLogical(Vector128<ushort> value, Vector128<ushort> count);

		[NativeExtern(NativeTarget.C, "_mm_srli_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightLogical(Vector128<int> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_srl_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightLogical(Vector128<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "_mm_srli_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightLogical(Vector128<uint> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_srl_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightLogical(Vector128<uint> value, Vector128<uint> count);

		[NativeExtern(NativeTarget.C, "_mm_srli_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightLogical(Vector128<long> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_srl_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightLogical(Vector128<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "_mm_srli_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftRightLogical(Vector128<ulong> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_srl_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftRightLogical(Vector128<ulong> value, Vector128<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm_srai_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightArithmetic(Vector128<short> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_sra_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightArithmetic(Vector128<short> value, Vector128<short> count);

		[NativeExtern(NativeTarget.C, "_mm_srai_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightArithmetic(Vector128<int> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm_sra_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightArithmetic(Vector128<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "_mm_slli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftLeftLogical128BitLane(Vector128<sbyte> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_slli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftLeftLogical128BitLane(Vector128<byte> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_slli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftLeftLogical128BitLane(Vector128<short> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_slli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftLeftLogical128BitLane(Vector128<ushort> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_slli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftLeftLogical128BitLane(Vector128<int> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_slli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftLeftLogical128BitLane(Vector128<uint> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_slli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftLeftLogical128BitLane(Vector128<long> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_slli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftLeftLogical128BitLane(Vector128<ulong> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_srli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ShiftRightLogical128BitLane(Vector128<sbyte> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_srli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ShiftRightLogical128BitLane(Vector128<byte> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_srli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShiftRightLogical128BitLane(Vector128<short> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_srli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShiftRightLogical128BitLane(Vector128<ushort> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_srli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<int> ShiftRightLogical128BitLane(Vector128<int> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_srli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ShiftRightLogical128BitLane(Vector128<uint> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_srli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<long> ShiftRightLogical128BitLane(Vector128<long> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_srli_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ShiftRightLogical128BitLane(Vector128<ulong> value, [ConstantExpected] byte numBytes);

		[NativeExtern(NativeTarget.C, "_mm_shuffle_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Shuffle(Vector128<int> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_shuffle_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Shuffle(Vector128<uint> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_shuffle_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Shuffle(Vector128<double> left, Vector128<double> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_shufflehi_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShuffleHigh(Vector128<short> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_shufflehi_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShuffleHigh(Vector128<ushort> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_shufflelo_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ShuffleLow(Vector128<short> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_shufflelo_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ShuffleLow(Vector128<ushort> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_sad_epu8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> SumAbsoluteDifferences(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_unpackhi_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> UnpackHigh(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_unpackhi_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> UnpackHigh(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_unpackhi_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> UnpackHigh(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_unpackhi_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> UnpackHigh(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_unpackhi_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> UnpackHigh(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_unpackhi_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> UnpackHigh(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_unpackhi_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> UnpackHigh(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_unpackhi_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> UnpackHigh(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_unpackhi_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> UnpackHigh(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_unpacklo_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> UnpackLow(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_unpacklo_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> UnpackLow(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_unpacklo_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> UnpackLow(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_unpacklo_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> UnpackLow(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_unpacklo_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> UnpackLow(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_unpacklo_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> UnpackLow(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_unpacklo_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> UnpackLow(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_unpacklo_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> UnpackLow(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_unpacklo_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> UnpackLow(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_set1_pd", Header = "il2x_simd.h")]
		internal static extern Vector128<double> SetAllVector128(double value);

		[NativeExtern(NativeTarget.C, "_mm_setr_pd", Header = "il2x_simd.h")]
		internal static extern Vector128<double> SetVector128(double e0, double e1);

		[NativeExtern(NativeTarget.C, "_mm_cvtsd_f64", Header = "il2x_simd.h")]
		internal static extern double ToScalar(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_set1_epi8", Header = "il2x_simd.h")]
		internal static extern Vector128<sbyte> SetAllVector128(sbyte value);

		[NativeExtern(NativeTarget.C, "_mm_set1_epi16", Header = "il2x_simd.h")]
		internal static extern Vector128<short> SetAllVector128(short value);

		[NativeExtern(NativeTarget.C, "_mm_set1_epi32", Header = "il2x_simd.h")]
		internal static extern Vector128<int> SetAllVector128(int value);

		[NativeExtern(NativeTarget.C, "_mm_set1_epi64x", Header = "il2x_simd.h")]
		internal static extern Vector128<long> SetAllVector128(long value);

		[NativeExtern(NativeTarget.C, "_mm_setr_epi8", Header = "il2x_simd.h")]
		internal static extern Vector128<sbyte> SetVector128(sbyte e0, sbyte e1, sbyte e2, sbyte e3, sbyte e4, sbyte e5, sbyte e6, sbyte e7, sbyte e8, sbyte e9, sbyte e10, sbyte e11, sbyte e12, sbyte e13, sbyte e14, sbyte e15);

		[NativeExtern(NativeTarget.C, "_mm_setr_epi16", Header = "il2x_simd.h")]
		internal static extern Vector128<short> SetVector128(short e0, short e1, short e2, short e3, short e4, short e5, short e6, short e7);

		[NativeExtern(NativeTarget.C, "_mm_setr_epi32", Header = "il2x_simd.h")]
		internal static extern Vector128<int> SetVector128(int e0, int e1, int e2, int e3);

		[NativeExtern(NativeTarget.C, "_mm_set_epi64x", Header = "il2x_simd.h")]
		internal static extern Vector128<long> SetVector128Reversed(long e1, long e0);

		[NativeExtern(NativeTarget.C, "il2x_mm_loadu_si32", Header = "il2x_simd.h")]
		public static extern Vector128<int> LoadScalarVector128(int* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_loadu_si32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> LoadScalarVector128(uint* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_maskmoveu_si128", Header = "il2x_simd.h")]
		public static extern void MaskMove(Vector128<byte> source, Vector128<byte> mask, byte* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_maskmoveu_si128", Header = "il2x_simd.h")]
		public static extern void MaskMove(Vector128<sbyte> source, Vector128<sbyte> mask, sbyte* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_storeu_si32", Header = "il2x_simd.h")]
		public static extern void StoreScalar(int* address, Vector128<int> source);

		[NativeExtern(NativeTarget.C, "il2x_mm_storeu_si32", Header = "il2x_simd.h")]
		public static extern void StoreScalar(uint* address, Vector128<uint> source);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Sse2, Is64Bit = true)]
		public new abstract class X64 : Sse.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm_cvtsd_si64", Header = "il2x_simd.h")]
			public static extern long ConvertToInt64(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsi128_si64", Header = "il2x_simd.h")]
			public static extern long ConvertToInt64(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsi128_si64", Header = "il2x_simd.h")]
			public static extern ulong ConvertToUInt64(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_cvttsd_si64", Header = "il2x_simd.h")]
			public static extern long ConvertToInt64WithTruncation(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsi64_sd", Header = "il2x_simd.h")]
			public static extern Vector128<double> ConvertScalarToVector128Double(Vector128<double> upper, long value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsi64_si128", Header = "il2x_simd.h")]
			public static extern Vector128<long> ConvertScalarToVector128Int64(long value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsi64_si128", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ConvertScalarToVector128UInt64(ulong value);

			[NativeExtern(NativeTarget.C, "_mm_stream_si64", Header = "il2x_simd.h")]
			public static extern void StoreNonTemporal(long* address, long value);

			[NativeExtern(NativeTarget.C, "_mm_stream_si64", Header = "il2x_simd.h")]
			public static extern void StoreNonTemporal(ulong* address, ulong value);
		}
	}
}
