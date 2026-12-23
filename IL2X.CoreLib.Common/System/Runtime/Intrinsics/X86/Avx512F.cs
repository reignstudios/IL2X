using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>AVX-512 Foundation: 512 bit vectors of floating point numbers and of 32 and 64 bit integers.</summary>
	[InstructionSet(InstructionSet.Avx512F)]
	public abstract unsafe class Avx512F : Avx2
	{
		internal Avx512F() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm512_add_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Add(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_sub_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Subtract(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_mul_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Multiply(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_div_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Divide(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_min_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Min(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_max_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Max(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpackhi_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> UnpackHigh(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpacklo_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> UnpackLow(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_scalef_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Scale(Vector512<float> left, Vector512<float> right);

		[NativeExtern(NativeTarget.C, "_mm512_sqrt_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Sqrt(Vector512<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_rcp14_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Reciprocal14(Vector512<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_rsqrt14_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> ReciprocalSqrt14(Vector512<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_getexp_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> GetExponent(Vector512<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_roundscale_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> RoundScale(Vector512<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_fmadd_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplyAdd(Vector512<float> a, Vector512<float> b, Vector512<float> c);

		[NativeExtern(NativeTarget.C, "_mm512_fmsub_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplySubtract(Vector512<float> a, Vector512<float> b, Vector512<float> c);

		[NativeExtern(NativeTarget.C, "_mm512_fnmadd_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplyAddNegated(Vector512<float> a, Vector512<float> b, Vector512<float> c);

		[NativeExtern(NativeTarget.C, "_mm512_fnmsub_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplySubtractNegated(Vector512<float> a, Vector512<float> b, Vector512<float> c);

		[NativeExtern(NativeTarget.C, "_mm512_fmaddsub_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplyAddSubtract(Vector512<float> a, Vector512<float> b, Vector512<float> c);

		[NativeExtern(NativeTarget.C, "_mm512_fmsubadd_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplySubtractAdd(Vector512<float> a, Vector512<float> b, Vector512<float> c);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmp_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Compare(Vector512<float> left, Vector512<float> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

		public static Vector512<float> CompareEqual(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.OrderedEqualNonSignaling);

		public static Vector512<float> CompareNotEqual(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotEqualNonSignaling);

		public static Vector512<float> CompareLessThan(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanSignaling);

		public static Vector512<float> CompareLessThanOrEqual(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanOrEqualSignaling);

		public static Vector512<float> CompareGreaterThan(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanSignaling);

		public static Vector512<float> CompareGreaterThanOrEqual(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanOrEqualSignaling);

		public static Vector512<float> CompareNotLessThan(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanSignaling);

		public static Vector512<float> CompareNotLessThanOrEqual(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanOrEqualSignaling);

		public static Vector512<float> CompareNotGreaterThan(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanSignaling);

		public static Vector512<float> CompareNotGreaterThanOrEqual(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanOrEqualSignaling);

		public static Vector512<float> CompareOrdered(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.OrderedNonSignaling);

		public static Vector512<float> CompareUnordered(Vector512<float> left, Vector512<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNonSignaling);

		[NativeExtern(NativeTarget.C, "il2x_mm512_blendv_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> BlendVariable(Vector512<float> left, Vector512<float> right, Vector512<float> mask);

		[NativeExtern(NativeTarget.C, "_mm512_shuffle_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Shuffle(Vector512<float> left, Vector512<float> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_shuffle_f32x4", Header = "il2x_simd.h")]
		public static extern Vector512<float> Shuffle4x128(Vector512<float> left, Vector512<float> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_loadu_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> LoadVector512(float* address);

		[NativeExtern(NativeTarget.C, "_mm512_load_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> LoadAlignedVector512(float* address);

		[NativeExtern(NativeTarget.C, "_mm512_storeu_ps", Header = "il2x_simd.h")]
		public static extern void Store(float* address, Vector512<float> source);

		[NativeExtern(NativeTarget.C, "_mm512_store_ps", Header = "il2x_simd.h")]
		public static extern void StoreAligned(float* address, Vector512<float> source);

		[NativeExtern(NativeTarget.C, "_mm512_stream_ps", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(float* address, Vector512<float> source);

		[NativeExtern(NativeTarget.C, "_mm512_broadcastss_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> BroadcastScalarToVector512(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_set1_ps", Header = "il2x_simd.h")]
		internal static extern Vector512<float> SetAllVector512(float value);

		[NativeExtern(NativeTarget.C, "_mm512_add_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Add(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_sub_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Subtract(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_mul_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Multiply(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_div_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Divide(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_min_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Min(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_max_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Max(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpackhi_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> UnpackHigh(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpacklo_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> UnpackLow(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_scalef_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Scale(Vector512<double> left, Vector512<double> right);

		[NativeExtern(NativeTarget.C, "_mm512_sqrt_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Sqrt(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_rcp14_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Reciprocal14(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_rsqrt14_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> ReciprocalSqrt14(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_getexp_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> GetExponent(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_roundscale_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> RoundScale(Vector512<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_fmadd_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplyAdd(Vector512<double> a, Vector512<double> b, Vector512<double> c);

		[NativeExtern(NativeTarget.C, "_mm512_fmsub_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplySubtract(Vector512<double> a, Vector512<double> b, Vector512<double> c);

		[NativeExtern(NativeTarget.C, "_mm512_fnmadd_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplyAddNegated(Vector512<double> a, Vector512<double> b, Vector512<double> c);

		[NativeExtern(NativeTarget.C, "_mm512_fnmsub_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplySubtractNegated(Vector512<double> a, Vector512<double> b, Vector512<double> c);

		[NativeExtern(NativeTarget.C, "_mm512_fmaddsub_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplyAddSubtract(Vector512<double> a, Vector512<double> b, Vector512<double> c);

		[NativeExtern(NativeTarget.C, "_mm512_fmsubadd_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplySubtractAdd(Vector512<double> a, Vector512<double> b, Vector512<double> c);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmp_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Compare(Vector512<double> left, Vector512<double> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

		public static Vector512<double> CompareEqual(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.OrderedEqualNonSignaling);

		public static Vector512<double> CompareNotEqual(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotEqualNonSignaling);

		public static Vector512<double> CompareLessThan(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanSignaling);

		public static Vector512<double> CompareLessThanOrEqual(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanOrEqualSignaling);

		public static Vector512<double> CompareGreaterThan(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanSignaling);

		public static Vector512<double> CompareGreaterThanOrEqual(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanOrEqualSignaling);

		public static Vector512<double> CompareNotLessThan(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanSignaling);

		public static Vector512<double> CompareNotLessThanOrEqual(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanOrEqualSignaling);

		public static Vector512<double> CompareNotGreaterThan(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanSignaling);

		public static Vector512<double> CompareNotGreaterThanOrEqual(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanOrEqualSignaling);

		public static Vector512<double> CompareOrdered(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.OrderedNonSignaling);

		public static Vector512<double> CompareUnordered(Vector512<double> left, Vector512<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNonSignaling);

		[NativeExtern(NativeTarget.C, "il2x_mm512_blendv_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> BlendVariable(Vector512<double> left, Vector512<double> right, Vector512<double> mask);

		[NativeExtern(NativeTarget.C, "_mm512_shuffle_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Shuffle(Vector512<double> left, Vector512<double> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_shuffle_f64x2", Header = "il2x_simd.h")]
		public static extern Vector512<double> Shuffle4x128(Vector512<double> left, Vector512<double> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_loadu_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> LoadVector512(double* address);

		[NativeExtern(NativeTarget.C, "_mm512_load_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> LoadAlignedVector512(double* address);

		[NativeExtern(NativeTarget.C, "_mm512_storeu_pd", Header = "il2x_simd.h")]
		public static extern void Store(double* address, Vector512<double> source);

		[NativeExtern(NativeTarget.C, "_mm512_store_pd", Header = "il2x_simd.h")]
		public static extern void StoreAligned(double* address, Vector512<double> source);

		[NativeExtern(NativeTarget.C, "_mm512_stream_pd", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(double* address, Vector512<double> source);

		[NativeExtern(NativeTarget.C, "_mm512_broadcastsd_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> BroadcastScalarToVector512(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_set1_pd", Header = "il2x_simd.h")]
		internal static extern Vector512<double> SetAllVector512(double value);

		[NativeExtern(NativeTarget.C, "_mm512_permute_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Permute4x32(Vector512<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_permute_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Permute2x64(Vector512<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_permutex_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Permute4x64(Vector512<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_permutex_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> Permute4x64(Vector512<long> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_permutex_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Permute4x64(Vector512<ulong> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_permutevar_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> PermuteVar4x32(Vector512<float> left, Vector512<int> control);

		[NativeExtern(NativeTarget.C, "_mm512_permutevar_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> PermuteVar2x64(Vector512<double> left, Vector512<long> control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_permutexvar_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> PermuteVar16x32(Vector512<int> left, Vector512<int> control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_permutexvar_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> PermuteVar16x32(Vector512<uint> left, Vector512<uint> control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_permutexvar_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> PermuteVar16x32(Vector512<float> left, Vector512<int> control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_permutexvar_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> PermuteVar8x64(Vector512<long> value, Vector512<long> control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_permutexvar_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> PermuteVar8x64(Vector512<ulong> value, Vector512<ulong> control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_permutexvar_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> PermuteVar8x64(Vector512<double> value, Vector512<long> control);

		[NativeExtern(NativeTarget.C, "_mm512_permutex2var_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> PermuteVar16x32x2(Vector512<int> lower, Vector512<int> indices, Vector512<int> upper);

		[NativeExtern(NativeTarget.C, "_mm512_permutex2var_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> PermuteVar16x32x2(Vector512<uint> lower, Vector512<uint> indices, Vector512<uint> upper);

		[NativeExtern(NativeTarget.C, "_mm512_permutex2var_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> PermuteVar16x32x2(Vector512<float> lower, Vector512<int> indices, Vector512<float> upper);

		[NativeExtern(NativeTarget.C, "_mm512_permutex2var_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> PermuteVar8x64x2(Vector512<long> lower, Vector512<long> indices, Vector512<long> upper);

		[NativeExtern(NativeTarget.C, "_mm512_permutex2var_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> PermuteVar8x64x2(Vector512<ulong> lower, Vector512<ulong> indices, Vector512<ulong> upper);

		[NativeExtern(NativeTarget.C, "_mm512_permutex2var_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> PermuteVar8x64x2(Vector512<double> lower, Vector512<long> indices, Vector512<double> upper);

		[NativeExtern(NativeTarget.C, "_mm512_moveldup_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> DuplicateEvenIndexed(Vector512<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_movedup_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> DuplicateEvenIndexed(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_movehdup_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> DuplicateOddIndexed(Vector512<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_add_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> Add(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_add_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> Add(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "_mm512_add_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> Add(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "_mm512_add_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Add(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm512_sub_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> Subtract(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_sub_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> Subtract(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "_mm512_sub_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> Subtract(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "_mm512_sub_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Subtract(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm512_and_si512", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> And(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_and_si512", Header = "il2x_simd.h")]
		public static extern Vector512<byte> And(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_and_si512", Header = "il2x_simd.h")]
		public static extern Vector512<short> And(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_and_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> And(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_and_si512", Header = "il2x_simd.h")]
		public static extern Vector512<int> And(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_and_si512", Header = "il2x_simd.h")]
		public static extern Vector512<uint> And(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "_mm512_and_si512", Header = "il2x_simd.h")]
		public static extern Vector512<long> And(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "_mm512_and_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> And(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm512_or_si512", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> Or(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_or_si512", Header = "il2x_simd.h")]
		public static extern Vector512<byte> Or(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_or_si512", Header = "il2x_simd.h")]
		public static extern Vector512<short> Or(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_or_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> Or(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_or_si512", Header = "il2x_simd.h")]
		public static extern Vector512<int> Or(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_or_si512", Header = "il2x_simd.h")]
		public static extern Vector512<uint> Or(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "_mm512_or_si512", Header = "il2x_simd.h")]
		public static extern Vector512<long> Or(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "_mm512_or_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Or(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm512_xor_si512", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> Xor(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_xor_si512", Header = "il2x_simd.h")]
		public static extern Vector512<byte> Xor(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_xor_si512", Header = "il2x_simd.h")]
		public static extern Vector512<short> Xor(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_xor_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> Xor(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_xor_si512", Header = "il2x_simd.h")]
		public static extern Vector512<int> Xor(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_xor_si512", Header = "il2x_simd.h")]
		public static extern Vector512<uint> Xor(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "_mm512_xor_si512", Header = "il2x_simd.h")]
		public static extern Vector512<long> Xor(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "_mm512_xor_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Xor(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm512_andnot_si512", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> AndNot(Vector512<sbyte> left, Vector512<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm512_andnot_si512", Header = "il2x_simd.h")]
		public static extern Vector512<byte> AndNot(Vector512<byte> left, Vector512<byte> right);

		[NativeExtern(NativeTarget.C, "_mm512_andnot_si512", Header = "il2x_simd.h")]
		public static extern Vector512<short> AndNot(Vector512<short> left, Vector512<short> right);

		[NativeExtern(NativeTarget.C, "_mm512_andnot_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> AndNot(Vector512<ushort> left, Vector512<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm512_andnot_si512", Header = "il2x_simd.h")]
		public static extern Vector512<int> AndNot(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_andnot_si512", Header = "il2x_simd.h")]
		public static extern Vector512<uint> AndNot(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "_mm512_andnot_si512", Header = "il2x_simd.h")]
		public static extern Vector512<long> AndNot(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "_mm512_andnot_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> AndNot(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm512_abs_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> Abs(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_abs_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Abs(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_max_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> Max(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_max_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> Max(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "_mm512_max_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> Max(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "_mm512_max_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Max(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm512_min_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> Min(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_min_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> Min(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "_mm512_min_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> Min(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "_mm512_min_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Min(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm512_mullo_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> MultiplyLow(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_mullo_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> MultiplyLow(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "_mm512_mul_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<long> Multiply(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_mul_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Multiply(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpeq_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> CompareEqual(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpeq_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> CompareEqual(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpeq_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> CompareEqual(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpeq_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> CompareEqual(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpgt_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> CompareGreaterThan(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpgt_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> CompareGreaterThan(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpgt_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> CompareGreaterThan(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpgt_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> CompareGreaterThan(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpge_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> CompareGreaterThanOrEqual(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpge_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> CompareGreaterThanOrEqual(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpge_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> CompareGreaterThanOrEqual(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpge_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> CompareGreaterThanOrEqual(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmplt_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> CompareLessThan(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmplt_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> CompareLessThan(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmplt_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> CompareLessThan(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmplt_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> CompareLessThan(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmple_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> CompareLessThanOrEqual(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmple_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> CompareLessThanOrEqual(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmple_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> CompareLessThanOrEqual(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmple_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> CompareLessThanOrEqual(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpneq_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> CompareNotEqual(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpneq_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> CompareNotEqual(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpneq_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> CompareNotEqual(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_cmpneq_epu64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> CompareNotEqual(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_mm512_blendv_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> BlendVariable(Vector512<int> left, Vector512<int> right, Vector512<int> mask);

		[NativeExtern(NativeTarget.C, "il2x_mm512_blendv_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> BlendVariable(Vector512<uint> left, Vector512<uint> right, Vector512<uint> mask);

		[NativeExtern(NativeTarget.C, "il2x_mm512_blendv_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> BlendVariable(Vector512<long> left, Vector512<long> right, Vector512<long> mask);

		[NativeExtern(NativeTarget.C, "il2x_mm512_blendv_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> BlendVariable(Vector512<ulong> left, Vector512<ulong> right, Vector512<ulong> mask);

		[NativeExtern(NativeTarget.C, "_mm512_slli_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ShiftLeftLogical(Vector512<int> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_sll_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ShiftLeftLogical(Vector512<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "_mm512_slli_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ShiftLeftLogical(Vector512<uint> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_sll_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ShiftLeftLogical(Vector512<uint> value, Vector128<uint> count);

		[NativeExtern(NativeTarget.C, "_mm512_slli_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ShiftLeftLogical(Vector512<long> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_sll_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ShiftLeftLogical(Vector512<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "_mm512_slli_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ShiftLeftLogical(Vector512<ulong> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_sll_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ShiftLeftLogical(Vector512<ulong> value, Vector128<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm512_srli_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ShiftRightLogical(Vector512<int> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_srl_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ShiftRightLogical(Vector512<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "_mm512_srli_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ShiftRightLogical(Vector512<uint> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_srl_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ShiftRightLogical(Vector512<uint> value, Vector128<uint> count);

		[NativeExtern(NativeTarget.C, "_mm512_srli_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ShiftRightLogical(Vector512<long> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_srl_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ShiftRightLogical(Vector512<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "_mm512_srli_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ShiftRightLogical(Vector512<ulong> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_srl_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ShiftRightLogical(Vector512<ulong> value, Vector128<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm512_srai_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ShiftRightArithmetic(Vector512<int> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_sra_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ShiftRightArithmetic(Vector512<int> value, Vector128<int> count);

		[NativeExtern(NativeTarget.C, "_mm512_srai_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ShiftRightArithmetic(Vector512<long> value, byte count);

		[NativeExtern(NativeTarget.C, "_mm512_sra_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ShiftRightArithmetic(Vector512<long> value, Vector128<long> count);

		[NativeExtern(NativeTarget.C, "_mm512_sllv_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ShiftLeftLogicalVariable(Vector512<int> value, Vector512<uint> count);

		[NativeExtern(NativeTarget.C, "_mm512_sllv_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ShiftLeftLogicalVariable(Vector512<uint> value, Vector512<uint> count);

		[NativeExtern(NativeTarget.C, "_mm512_sllv_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ShiftLeftLogicalVariable(Vector512<long> value, Vector512<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm512_sllv_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ShiftLeftLogicalVariable(Vector512<ulong> value, Vector512<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm512_srlv_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ShiftRightLogicalVariable(Vector512<int> value, Vector512<uint> count);

		[NativeExtern(NativeTarget.C, "_mm512_srlv_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ShiftRightLogicalVariable(Vector512<uint> value, Vector512<uint> count);

		[NativeExtern(NativeTarget.C, "_mm512_srlv_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ShiftRightLogicalVariable(Vector512<long> value, Vector512<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm512_srlv_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ShiftRightLogicalVariable(Vector512<ulong> value, Vector512<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm512_srav_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ShiftRightArithmeticVariable(Vector512<int> value, Vector512<uint> count);

		[NativeExtern(NativeTarget.C, "_mm512_srav_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ShiftRightArithmeticVariable(Vector512<long> value, Vector512<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm512_rol_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> RotateLeft(Vector512<int> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "_mm512_rol_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> RotateLeft(Vector512<uint> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "_mm512_rol_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> RotateLeft(Vector512<long> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "_mm512_rol_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> RotateLeft(Vector512<ulong> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "_mm512_rolv_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> RotateLeftVariable(Vector512<int> value, Vector512<uint> count);

		[NativeExtern(NativeTarget.C, "_mm512_rolv_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> RotateLeftVariable(Vector512<uint> value, Vector512<uint> count);

		[NativeExtern(NativeTarget.C, "_mm512_rolv_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> RotateLeftVariable(Vector512<long> value, Vector512<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm512_rolv_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> RotateLeftVariable(Vector512<ulong> value, Vector512<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm512_ror_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> RotateRight(Vector512<int> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "_mm512_ror_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> RotateRight(Vector512<uint> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "_mm512_ror_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> RotateRight(Vector512<long> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "_mm512_ror_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> RotateRight(Vector512<ulong> value, [ConstantExpected] byte count);

		[NativeExtern(NativeTarget.C, "_mm512_rorv_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> RotateRightVariable(Vector512<int> value, Vector512<uint> count);

		[NativeExtern(NativeTarget.C, "_mm512_rorv_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> RotateRightVariable(Vector512<uint> value, Vector512<uint> count);

		[NativeExtern(NativeTarget.C, "_mm512_rorv_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> RotateRightVariable(Vector512<long> value, Vector512<ulong> count);

		[NativeExtern(NativeTarget.C, "_mm512_rorv_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> RotateRightVariable(Vector512<ulong> value, Vector512<ulong> count);

		[NativeExtern(NativeTarget.C, "il2x_mm512_shuffle_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> Shuffle(Vector512<int> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_shuffle_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> Shuffle(Vector512<uint> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_shuffle_i32x4", Header = "il2x_simd.h")]
		public static extern Vector512<int> Shuffle4x128(Vector512<int> left, Vector512<int> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_shuffle_i32x4", Header = "il2x_simd.h")]
		public static extern Vector512<uint> Shuffle4x128(Vector512<uint> left, Vector512<uint> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_shuffle_i64x2", Header = "il2x_simd.h")]
		public static extern Vector512<long> Shuffle4x128(Vector512<long> left, Vector512<long> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_shuffle_i64x2", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Shuffle4x128(Vector512<ulong> left, Vector512<ulong> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_ternarylogic_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> TernaryLogic(Vector512<sbyte> a, Vector512<sbyte> b, Vector512<sbyte> c, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_ternarylogic_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<byte> TernaryLogic(Vector512<byte> a, Vector512<byte> b, Vector512<byte> c, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_ternarylogic_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<short> TernaryLogic(Vector512<short> a, Vector512<short> b, Vector512<short> c, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_ternarylogic_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> TernaryLogic(Vector512<ushort> a, Vector512<ushort> b, Vector512<ushort> c, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_ternarylogic_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> TernaryLogic(Vector512<int> a, Vector512<int> b, Vector512<int> c, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_ternarylogic_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> TernaryLogic(Vector512<uint> a, Vector512<uint> b, Vector512<uint> c, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_ternarylogic_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> TernaryLogic(Vector512<long> a, Vector512<long> b, Vector512<long> c, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_ternarylogic_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> TernaryLogic(Vector512<ulong> a, Vector512<ulong> b, Vector512<ulong> c, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_alignr_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> AlignRight32(Vector512<int> left, Vector512<int> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm512_alignr_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> AlignRight32(Vector512<uint> left, Vector512<uint> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm512_alignr_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> AlignRight64(Vector512<long> left, Vector512<long> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm512_alignr_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> AlignRight64(Vector512<ulong> left, Vector512<ulong> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm512_unpackhi_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> UnpackHigh(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpackhi_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> UnpackHigh(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpackhi_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> UnpackHigh(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpackhi_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> UnpackHigh(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpacklo_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> UnpackLow(Vector512<int> left, Vector512<int> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpacklo_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> UnpackLow(Vector512<uint> left, Vector512<uint> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpacklo_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> UnpackLow(Vector512<long> left, Vector512<long> right);

		[NativeExtern(NativeTarget.C, "_mm512_unpacklo_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> UnpackLow(Vector512<ulong> left, Vector512<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm512_broadcastd_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> BroadcastScalarToVector512(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_broadcastd_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> BroadcastScalarToVector512(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_broadcastq_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> BroadcastScalarToVector512(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_broadcastq_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> BroadcastScalarToVector512(Vector128<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> ConvertToVector512Single(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu32_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> ConvertToVector512Single(Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtps_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ConvertToVector512Int32(Vector512<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvttps_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ConvertToVector512Int32WithTruncation(Vector512<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtps_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ConvertToVector512UInt32(Vector512<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvttps_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ConvertToVector512UInt32WithTruncation(Vector512<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtps_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> ConvertToVector512Double(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> ConvertToVector512Double(Vector256<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu32_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> ConvertToVector512Double(Vector256<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtpd_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertToVector256Single(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtpd_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> ConvertToVector256Int32(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvttpd_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> ConvertToVector256Int32WithTruncation(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtpd_epu32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> ConvertToVector256UInt32(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvttpd_epu32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> ConvertToVector256UInt32WithTruncation(Vector512<double> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi8_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ConvertToVector512Int32(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu8_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ConvertToVector512Int32(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi16_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ConvertToVector512Int32(Vector256<short> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu16_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ConvertToVector512Int32(Vector256<ushort> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi8_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ConvertToVector512UInt32(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu8_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ConvertToVector512UInt32(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi16_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ConvertToVector512UInt32(Vector256<short> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu16_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ConvertToVector512UInt32(Vector256<ushort> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi8_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu8_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi16_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu16_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64(Vector256<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu32_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ConvertToVector512Int64(Vector256<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi8_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu8_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi16_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu16_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64(Vector256<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepu32_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ConvertToVector512UInt64(Vector256<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> ConvertToVector256Int32(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> ConvertToVector256Int32(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> ConvertToVector256UInt32(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> ConvertToVector256UInt32(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtsepi64_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> ConvertToVector256Int32WithSaturation(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtusepi64_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> ConvertToVector256UInt32WithSaturation(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_epi16", Header = "il2x_simd.h")]
		public static extern Vector256<short> ConvertToVector256Int16(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_epi16", Header = "il2x_simd.h")]
		public static extern Vector256<short> ConvertToVector256Int16(Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_epi16", Header = "il2x_simd.h")]
		public static extern Vector256<ushort> ConvertToVector256UInt16(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_epi16", Header = "il2x_simd.h")]
		public static extern Vector256<ushort> ConvertToVector256UInt16(Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtsepi32_epi16", Header = "il2x_simd.h")]
		public static extern Vector256<short> ConvertToVector256Int16WithSaturation(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtusepi32_epi16", Header = "il2x_simd.h")]
		public static extern Vector256<ushort> ConvertToVector256UInt16WithSaturation(Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ConvertToVector128Byte(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ConvertToVector128Byte(Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ConvertToVector128Byte(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ConvertToVector128Byte(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ConvertToVector128SByte(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ConvertToVector128SByte(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToVector128Int16(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToVector128UInt16(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtusepi32_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ConvertToVector128ByteWithSaturation(Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtsepi32_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ConvertToVector128SByteWithSaturation(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtusepi64_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ConvertToVector128ByteWithSaturation(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtsepi64_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ConvertToVector128SByteWithSaturation(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtsepi64_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToVector128Int16WithSaturation(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtusepi64_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToVector128UInt16WithSaturation(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_extracti64x4_epi64", Header = "il2x_simd.h")]
		public static extern Vector256<sbyte> ExtractVector256(Vector512<sbyte> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti64x4", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> InsertVector256(Vector512<sbyte> value, Vector256<sbyte> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti32x4_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ExtractVector128(Vector512<sbyte> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti32x4", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> InsertVector128(Vector512<sbyte> value, Vector128<sbyte> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti64x4_epi64", Header = "il2x_simd.h")]
		public static extern Vector256<byte> ExtractVector256(Vector512<byte> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti64x4", Header = "il2x_simd.h")]
		public static extern Vector512<byte> InsertVector256(Vector512<byte> value, Vector256<byte> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti32x4_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<byte> ExtractVector128(Vector512<byte> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti32x4", Header = "il2x_simd.h")]
		public static extern Vector512<byte> InsertVector128(Vector512<byte> value, Vector128<byte> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti64x4_epi64", Header = "il2x_simd.h")]
		public static extern Vector256<short> ExtractVector256(Vector512<short> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti64x4", Header = "il2x_simd.h")]
		public static extern Vector512<short> InsertVector256(Vector512<short> value, Vector256<short> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti32x4_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<short> ExtractVector128(Vector512<short> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti32x4", Header = "il2x_simd.h")]
		public static extern Vector512<short> InsertVector128(Vector512<short> value, Vector128<short> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti64x4_epi64", Header = "il2x_simd.h")]
		public static extern Vector256<ushort> ExtractVector256(Vector512<ushort> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti64x4", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> InsertVector256(Vector512<ushort> value, Vector256<ushort> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti32x4_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ExtractVector128(Vector512<ushort> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti32x4", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> InsertVector128(Vector512<ushort> value, Vector128<ushort> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti64x4_epi64", Header = "il2x_simd.h")]
		public static extern Vector256<int> ExtractVector256(Vector512<int> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti64x4", Header = "il2x_simd.h")]
		public static extern Vector512<int> InsertVector256(Vector512<int> value, Vector256<int> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti32x4_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ExtractVector128(Vector512<int> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti32x4", Header = "il2x_simd.h")]
		public static extern Vector512<int> InsertVector128(Vector512<int> value, Vector128<int> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti64x4_epi64", Header = "il2x_simd.h")]
		public static extern Vector256<uint> ExtractVector256(Vector512<uint> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti64x4", Header = "il2x_simd.h")]
		public static extern Vector512<uint> InsertVector256(Vector512<uint> value, Vector256<uint> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti32x4_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ExtractVector128(Vector512<uint> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti32x4", Header = "il2x_simd.h")]
		public static extern Vector512<uint> InsertVector128(Vector512<uint> value, Vector128<uint> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti64x4_epi64", Header = "il2x_simd.h")]
		public static extern Vector256<long> ExtractVector256(Vector512<long> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti64x4", Header = "il2x_simd.h")]
		public static extern Vector512<long> InsertVector256(Vector512<long> value, Vector256<long> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti32x4_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<long> ExtractVector128(Vector512<long> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti32x4", Header = "il2x_simd.h")]
		public static extern Vector512<long> InsertVector128(Vector512<long> value, Vector128<long> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti64x4_epi64", Header = "il2x_simd.h")]
		public static extern Vector256<ulong> ExtractVector256(Vector512<ulong> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti64x4", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> InsertVector256(Vector512<ulong> value, Vector256<ulong> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extracti32x4_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ExtractVector128(Vector512<ulong> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_inserti32x4", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> InsertVector128(Vector512<ulong> value, Vector128<ulong> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extractf64x4_pd", Header = "il2x_simd.h")]
		public static extern Vector256<double> ExtractVector256(Vector512<double> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_insertf64x4", Header = "il2x_simd.h")]
		public static extern Vector512<double> InsertVector256(Vector512<double> value, Vector256<double> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_extractf32x4_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> ExtractVector128(Vector512<float> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm512_insertf32x4", Header = "il2x_simd.h")]
		public static extern Vector512<float> InsertVector128(Vector512<float> value, Vector128<float> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "il2x_mm512_extractf256_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ExtractVector256(Vector512<float> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "il2x_mm512_insertf256_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> InsertVector256(Vector512<float> value, Vector256<float> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "il2x_mm512_extractf128_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ExtractVector128(Vector512<double> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "il2x_mm512_insertf128_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> InsertVector128(Vector512<double> value, Vector128<double> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "il2x_mm512_setr_m256i", Header = "il2x_simd.h")]
		internal static extern Vector512<sbyte> ToVector512(Vector256<sbyte> lower, Vector256<sbyte> upper);

		[NativeExtern(NativeTarget.C, "il2x_mm512_setr_m256i", Header = "il2x_simd.h")]
		internal static extern Vector512<byte> ToVector512(Vector256<byte> lower, Vector256<byte> upper);

		[NativeExtern(NativeTarget.C, "il2x_mm512_setr_m256i", Header = "il2x_simd.h")]
		internal static extern Vector512<short> ToVector512(Vector256<short> lower, Vector256<short> upper);

		[NativeExtern(NativeTarget.C, "il2x_mm512_setr_m256i", Header = "il2x_simd.h")]
		internal static extern Vector512<ushort> ToVector512(Vector256<ushort> lower, Vector256<ushort> upper);

		[NativeExtern(NativeTarget.C, "il2x_mm512_setr_m256i", Header = "il2x_simd.h")]
		internal static extern Vector512<int> ToVector512(Vector256<int> lower, Vector256<int> upper);

		[NativeExtern(NativeTarget.C, "il2x_mm512_setr_m256i", Header = "il2x_simd.h")]
		internal static extern Vector512<uint> ToVector512(Vector256<uint> lower, Vector256<uint> upper);

		[NativeExtern(NativeTarget.C, "il2x_mm512_setr_m256i", Header = "il2x_simd.h")]
		internal static extern Vector512<long> ToVector512(Vector256<long> lower, Vector256<long> upper);

		[NativeExtern(NativeTarget.C, "il2x_mm512_setr_m256i", Header = "il2x_simd.h")]
		internal static extern Vector512<ulong> ToVector512(Vector256<ulong> lower, Vector256<ulong> upper);

		[NativeExtern(NativeTarget.C, "il2x_mm512_setr_m256d", Header = "il2x_simd.h")]
		internal static extern Vector512<double> ToVector512(Vector256<double> lower, Vector256<double> upper);

		[NativeExtern(NativeTarget.C, "il2x_mm512_setr_m256", Header = "il2x_simd.h")]
		internal static extern Vector512<float> ToVector512(Vector256<float> lower, Vector256<float> upper);

		[NativeExtern(NativeTarget.C, "_mm512_set1_epi8", Header = "il2x_simd.h")]
		internal static extern Vector512<sbyte> SetAllVector512(sbyte value);

		[NativeExtern(NativeTarget.C, "_mm512_set1_epi16", Header = "il2x_simd.h")]
		internal static extern Vector512<short> SetAllVector512(short value);

		[NativeExtern(NativeTarget.C, "_mm512_set1_epi32", Header = "il2x_simd.h")]
		internal static extern Vector512<int> SetAllVector512(int value);

		[NativeExtern(NativeTarget.C, "_mm512_set1_epi64", Header = "il2x_simd.h")]
		internal static extern Vector512<long> SetAllVector512(long value);

		[NativeExtern(NativeTarget.C, "_mm512_loadu_si512", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> LoadVector512(sbyte* address);

		[NativeExtern(NativeTarget.C, "_mm512_loadu_si512", Header = "il2x_simd.h")]
		public static extern Vector512<byte> LoadVector512(byte* address);

		[NativeExtern(NativeTarget.C, "_mm512_loadu_si512", Header = "il2x_simd.h")]
		public static extern Vector512<short> LoadVector512(short* address);

		[NativeExtern(NativeTarget.C, "_mm512_loadu_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> LoadVector512(ushort* address);

		[NativeExtern(NativeTarget.C, "_mm512_loadu_si512", Header = "il2x_simd.h")]
		public static extern Vector512<int> LoadVector512(int* address);

		[NativeExtern(NativeTarget.C, "_mm512_loadu_si512", Header = "il2x_simd.h")]
		public static extern Vector512<uint> LoadVector512(uint* address);

		[NativeExtern(NativeTarget.C, "_mm512_loadu_si512", Header = "il2x_simd.h")]
		public static extern Vector512<long> LoadVector512(long* address);

		[NativeExtern(NativeTarget.C, "_mm512_loadu_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> LoadVector512(ulong* address);

		[NativeExtern(NativeTarget.C, "_mm512_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> LoadAlignedVector512(sbyte* address);

		[NativeExtern(NativeTarget.C, "_mm512_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<byte> LoadAlignedVector512(byte* address);

		[NativeExtern(NativeTarget.C, "_mm512_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<short> LoadAlignedVector512(short* address);

		[NativeExtern(NativeTarget.C, "_mm512_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> LoadAlignedVector512(ushort* address);

		[NativeExtern(NativeTarget.C, "_mm512_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<int> LoadAlignedVector512(int* address);

		[NativeExtern(NativeTarget.C, "_mm512_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<uint> LoadAlignedVector512(uint* address);

		[NativeExtern(NativeTarget.C, "_mm512_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<long> LoadAlignedVector512(long* address);

		[NativeExtern(NativeTarget.C, "_mm512_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> LoadAlignedVector512(ulong* address);

		[NativeExtern(NativeTarget.C, "_mm512_stream_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<sbyte> LoadAlignedVector512NonTemporal(sbyte* address);

		[NativeExtern(NativeTarget.C, "_mm512_stream_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<byte> LoadAlignedVector512NonTemporal(byte* address);

		[NativeExtern(NativeTarget.C, "_mm512_stream_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<short> LoadAlignedVector512NonTemporal(short* address);

		[NativeExtern(NativeTarget.C, "_mm512_stream_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ushort> LoadAlignedVector512NonTemporal(ushort* address);

		[NativeExtern(NativeTarget.C, "_mm512_stream_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<int> LoadAlignedVector512NonTemporal(int* address);

		[NativeExtern(NativeTarget.C, "_mm512_stream_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<uint> LoadAlignedVector512NonTemporal(uint* address);

		[NativeExtern(NativeTarget.C, "_mm512_stream_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<long> LoadAlignedVector512NonTemporal(long* address);

		[NativeExtern(NativeTarget.C, "_mm512_stream_load_si512", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> LoadAlignedVector512NonTemporal(ulong* address);

		[NativeExtern(NativeTarget.C, "_mm512_storeu_si512", Header = "il2x_simd.h")]
		public static extern void Store(sbyte* address, Vector512<sbyte> source);

		[NativeExtern(NativeTarget.C, "_mm512_storeu_si512", Header = "il2x_simd.h")]
		public static extern void Store(byte* address, Vector512<byte> source);

		[NativeExtern(NativeTarget.C, "_mm512_storeu_si512", Header = "il2x_simd.h")]
		public static extern void Store(short* address, Vector512<short> source);

		[NativeExtern(NativeTarget.C, "_mm512_storeu_si512", Header = "il2x_simd.h")]
		public static extern void Store(ushort* address, Vector512<ushort> source);

		[NativeExtern(NativeTarget.C, "_mm512_storeu_si512", Header = "il2x_simd.h")]
		public static extern void Store(int* address, Vector512<int> source);

		[NativeExtern(NativeTarget.C, "_mm512_storeu_si512", Header = "il2x_simd.h")]
		public static extern void Store(uint* address, Vector512<uint> source);

		[NativeExtern(NativeTarget.C, "_mm512_storeu_si512", Header = "il2x_simd.h")]
		public static extern void Store(long* address, Vector512<long> source);

		[NativeExtern(NativeTarget.C, "_mm512_storeu_si512", Header = "il2x_simd.h")]
		public static extern void Store(ulong* address, Vector512<ulong> source);

		[NativeExtern(NativeTarget.C, "_mm512_store_si512", Header = "il2x_simd.h")]
		public static extern void StoreAligned(sbyte* address, Vector512<sbyte> source);

		[NativeExtern(NativeTarget.C, "_mm512_store_si512", Header = "il2x_simd.h")]
		public static extern void StoreAligned(byte* address, Vector512<byte> source);

		[NativeExtern(NativeTarget.C, "_mm512_store_si512", Header = "il2x_simd.h")]
		public static extern void StoreAligned(short* address, Vector512<short> source);

		[NativeExtern(NativeTarget.C, "_mm512_store_si512", Header = "il2x_simd.h")]
		public static extern void StoreAligned(ushort* address, Vector512<ushort> source);

		[NativeExtern(NativeTarget.C, "_mm512_store_si512", Header = "il2x_simd.h")]
		public static extern void StoreAligned(int* address, Vector512<int> source);

		[NativeExtern(NativeTarget.C, "_mm512_store_si512", Header = "il2x_simd.h")]
		public static extern void StoreAligned(uint* address, Vector512<uint> source);

		[NativeExtern(NativeTarget.C, "_mm512_store_si512", Header = "il2x_simd.h")]
		public static extern void StoreAligned(long* address, Vector512<long> source);

		[NativeExtern(NativeTarget.C, "_mm512_store_si512", Header = "il2x_simd.h")]
		public static extern void StoreAligned(ulong* address, Vector512<ulong> source);

		[NativeExtern(NativeTarget.C, "_mm512_stream_si512", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(sbyte* address, Vector512<sbyte> source);

		[NativeExtern(NativeTarget.C, "_mm512_stream_si512", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(byte* address, Vector512<byte> source);

		[NativeExtern(NativeTarget.C, "_mm512_stream_si512", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(short* address, Vector512<short> source);

		[NativeExtern(NativeTarget.C, "_mm512_stream_si512", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(ushort* address, Vector512<ushort> source);

		[NativeExtern(NativeTarget.C, "_mm512_stream_si512", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(int* address, Vector512<int> source);

		[NativeExtern(NativeTarget.C, "_mm512_stream_si512", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(uint* address, Vector512<uint> source);

		[NativeExtern(NativeTarget.C, "_mm512_stream_si512", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(long* address, Vector512<long> source);

		[NativeExtern(NativeTarget.C, "_mm512_stream_si512", Header = "il2x_simd.h")]
		public static extern void StoreAlignedNonTemporal(ulong* address, Vector512<ulong> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_i32x4_load", Header = "il2x_simd.h")]
		public static extern Vector512<int> BroadcastVector128ToVector512(int* address);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_i32x4_load", Header = "il2x_simd.h")]
		public static extern Vector512<uint> BroadcastVector128ToVector512(uint* address);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_f32x4_load", Header = "il2x_simd.h")]
		public static extern Vector512<float> BroadcastVector128ToVector512(float* address);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_i64x4_load", Header = "il2x_simd.h")]
		public static extern Vector512<long> BroadcastVector256ToVector512(long* address);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_i64x4_load", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> BroadcastVector256ToVector512(ulong* address);

		[NativeExtern(NativeTarget.C, "il2x_mm512_broadcast_f64x4_load", Header = "il2x_simd.h")]
		public static extern Vector512<double> BroadcastVector256ToVector512(double* address);

		[NativeExtern(NativeTarget.C, "_mm_cvtss_u32", Header = "il2x_simd.h")]
		public static extern uint ConvertToUInt32(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtsd_u32", Header = "il2x_simd.h")]
		public static extern uint ConvertToUInt32(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_cvttss_u32", Header = "il2x_simd.h")]
		public static extern uint ConvertToUInt32WithTruncation(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_cvttsd_u32", Header = "il2x_simd.h")]
		public static extern uint ConvertToUInt32WithTruncation(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtu32_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertScalarToVector128Single(Vector128<float> upper, uint value);

		[NativeExtern(NativeTarget.C, "_mm_cvtu32_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ConvertScalarToVector128Double(Vector128<double> upper, uint value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compress_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Compress(Vector512<double> merge, Vector512<double> mask, Vector512<double> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compress_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> Compress(Vector512<int> merge, Vector512<int> mask, Vector512<int> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compress_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> Compress(Vector512<long> merge, Vector512<long> mask, Vector512<long> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compress_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Compress(Vector512<float> merge, Vector512<float> mask, Vector512<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compress_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> Compress(Vector512<uint> merge, Vector512<uint> mask, Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compress_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Compress(Vector512<ulong> merge, Vector512<ulong> mask, Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compressstoreu_pd", Header = "il2x_simd.h")]
		public static extern void CompressStore(double* address, Vector512<double> mask, Vector512<double> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compressstoreu_epi32", Header = "il2x_simd.h")]
		public static extern void CompressStore(int* address, Vector512<int> mask, Vector512<int> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compressstoreu_epi64", Header = "il2x_simd.h")]
		public static extern void CompressStore(long* address, Vector512<long> mask, Vector512<long> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compressstoreu_ps", Header = "il2x_simd.h")]
		public static extern void CompressStore(float* address, Vector512<float> mask, Vector512<float> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compressstoreu_epi32", Header = "il2x_simd.h")]
		public static extern void CompressStore(uint* address, Vector512<uint> mask, Vector512<uint> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_compressstoreu_epi64", Header = "il2x_simd.h")]
		public static extern void CompressStore(ulong* address, Vector512<ulong> mask, Vector512<ulong> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expand_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Expand(Vector512<double> merge, Vector512<double> mask, Vector512<double> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expand_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> Expand(Vector512<int> merge, Vector512<int> mask, Vector512<int> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expand_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> Expand(Vector512<long> merge, Vector512<long> mask, Vector512<long> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expand_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Expand(Vector512<float> merge, Vector512<float> mask, Vector512<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expand_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> Expand(Vector512<uint> merge, Vector512<uint> mask, Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expand_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> Expand(Vector512<ulong> merge, Vector512<ulong> mask, Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expandloadu_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> ExpandLoad(double* address, Vector512<double> mask, Vector512<double> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expandloadu_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ExpandLoad(int* address, Vector512<int> mask, Vector512<int> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expandloadu_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> ExpandLoad(long* address, Vector512<long> mask, Vector512<long> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expandloadu_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> ExpandLoad(float* address, Vector512<float> mask, Vector512<float> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expandloadu_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ExpandLoad(uint* address, Vector512<uint> mask, Vector512<uint> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_expandloadu_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> ExpandLoad(ulong* address, Vector512<ulong> mask, Vector512<ulong> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_loadu_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> MaskLoad(double* address, Vector512<double> mask, Vector512<double> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_loadu_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> MaskLoad(int* address, Vector512<int> mask, Vector512<int> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_loadu_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> MaskLoad(long* address, Vector512<long> mask, Vector512<long> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_loadu_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> MaskLoad(float* address, Vector512<float> mask, Vector512<float> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_loadu_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> MaskLoad(uint* address, Vector512<uint> mask, Vector512<uint> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_loadu_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> MaskLoad(ulong* address, Vector512<ulong> mask, Vector512<ulong> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_load_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> MaskLoadAligned(double* address, Vector512<double> mask, Vector512<double> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_load_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> MaskLoadAligned(int* address, Vector512<int> mask, Vector512<int> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_load_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<long> MaskLoadAligned(long* address, Vector512<long> mask, Vector512<long> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_load_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> MaskLoadAligned(float* address, Vector512<float> mask, Vector512<float> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_load_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> MaskLoadAligned(uint* address, Vector512<uint> mask, Vector512<uint> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_load_epi64", Header = "il2x_simd.h")]
		public static extern Vector512<ulong> MaskLoadAligned(ulong* address, Vector512<ulong> mask, Vector512<ulong> merge);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_storeu_pd", Header = "il2x_simd.h")]
		public static extern void MaskStore(double* address, Vector512<double> mask, Vector512<double> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_storeu_epi32", Header = "il2x_simd.h")]
		public static extern void MaskStore(int* address, Vector512<int> mask, Vector512<int> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_storeu_epi64", Header = "il2x_simd.h")]
		public static extern void MaskStore(long* address, Vector512<long> mask, Vector512<long> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_storeu_ps", Header = "il2x_simd.h")]
		public static extern void MaskStore(float* address, Vector512<float> mask, Vector512<float> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_storeu_epi32", Header = "il2x_simd.h")]
		public static extern void MaskStore(uint* address, Vector512<uint> mask, Vector512<uint> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_storeu_epi64", Header = "il2x_simd.h")]
		public static extern void MaskStore(ulong* address, Vector512<ulong> mask, Vector512<ulong> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_store_pd", Header = "il2x_simd.h")]
		public static extern void MaskStoreAligned(double* address, Vector512<double> mask, Vector512<double> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_store_epi32", Header = "il2x_simd.h")]
		public static extern void MaskStoreAligned(int* address, Vector512<int> mask, Vector512<int> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_store_epi64", Header = "il2x_simd.h")]
		public static extern void MaskStoreAligned(long* address, Vector512<long> mask, Vector512<long> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_store_ps", Header = "il2x_simd.h")]
		public static extern void MaskStoreAligned(float* address, Vector512<float> mask, Vector512<float> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_store_epi32", Header = "il2x_simd.h")]
		public static extern void MaskStoreAligned(uint* address, Vector512<uint> mask, Vector512<uint> source);

		[NativeExtern(NativeTarget.C, "il2x_mm512_mask_store_epi64", Header = "il2x_simd.h")]
		public static extern void MaskStoreAligned(ulong* address, Vector512<ulong> mask, Vector512<ulong> source);

		[NativeExtern(NativeTarget.C, "il2x_mm_movemask_epi8_k", Header = "il2x_simd.h")]
		public static new extern int MoveMask(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_movemask_epi8_k", Header = "il2x_simd.h")]
		public static new extern int MoveMask(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "il2x_mm256_movemask_epi16_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector256<short> value);

		[NativeExtern(NativeTarget.C, "il2x_mm256_movemask_epi16_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector256<ushort> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_movemask_epi32_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector512<int> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_movemask_ps_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector512<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm512_movemask_epi32_k", Header = "il2x_simd.h")]
		public static extern int MoveMask(Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_fixupimm_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Fixup(Vector512<double> left, Vector512<double> right, Vector512<long> table, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_fixupimm_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Fixup(Vector512<float> left, Vector512<float> right, Vector512<int> table, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_getmant_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> GetMantissa(Vector512<double> value, [ConstantExpected(Max = (byte)15)] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_getmant_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> GetMantissa(Vector512<float> value, [ConstantExpected(Max = (byte)15)] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_ternarylogic_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> TernaryLogic(Vector512<double> a, Vector512<double> b, Vector512<double> c, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm512_ternarylogic_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> TernaryLogic(Vector512<float> a, Vector512<float> b, Vector512<float> c, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_add_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Add(Vector512<double> left, Vector512<double> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_add_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Add(Vector512<float> left, Vector512<float> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_add_round_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> AddScalar(Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_add_round_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> AddScalar(Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_cvt_roundi32_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertScalarToVector128Single(Vector128<float> upper, int value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_cvt_roundsd_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertScalarToVector128Single(Vector128<float> upper, Vector128<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_cvt_roundu32_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertScalarToVector128Single(Vector128<float> upper, uint value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_cvt_roundsd_i32", Header = "il2x_simd.h")]
		public static extern int ConvertToInt32(Vector128<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_cvt_roundss_i32", Header = "il2x_simd.h")]
		public static extern int ConvertToInt32(Vector128<float> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_cvt_roundsd_u32", Header = "il2x_simd.h")]
		public static extern uint ConvertToUInt32(Vector128<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_cvt_roundss_u32", Header = "il2x_simd.h")]
		public static extern uint ConvertToUInt32(Vector128<float> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToVector128Int16(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi32_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ConvertToVector128SByte(Vector512<uint> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> ConvertToVector128SByte(Vector512<ulong> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvtepi64_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToVector128UInt16(Vector512<long> value);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundpd_epi32", Header = "il2x_simd.h")]
		public static extern Vector256<int> ConvertToVector256Int32(Vector512<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundpd_ps", Header = "il2x_simd.h")]
		public static extern Vector256<float> ConvertToVector256Single(Vector512<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundpd_epu32", Header = "il2x_simd.h")]
		public static extern Vector256<uint> ConvertToVector256UInt32(Vector512<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundps_epi32", Header = "il2x_simd.h")]
		public static extern Vector512<int> ConvertToVector512Int32(Vector512<float> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundepi32_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> ConvertToVector512Single(Vector512<int> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundepu32_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> ConvertToVector512Single(Vector512<uint> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_cvt_roundps_epu32", Header = "il2x_simd.h")]
		public static extern Vector512<uint> ConvertToVector512UInt32(Vector512<float> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_div_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Divide(Vector512<double> left, Vector512<double> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_div_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Divide(Vector512<float> left, Vector512<float> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_div_round_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> DivideScalar(Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_div_round_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> DivideScalar(Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_fixupimm_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> FixupScalar(Vector128<double> left, Vector128<double> right, Vector128<long> table, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_fixupimm_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> FixupScalar(Vector128<float> left, Vector128<float> right, Vector128<int> table, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_fmadd_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplyAdd(Vector512<double> a, Vector512<double> b, Vector512<double> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_fmadd_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplyAdd(Vector512<float> a, Vector512<float> b, Vector512<float> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_fnmadd_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplyAddNegated(Vector512<double> a, Vector512<double> b, Vector512<double> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_fnmadd_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplyAddNegated(Vector512<float> a, Vector512<float> b, Vector512<float> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_fnmadd_round_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> FusedMultiplyAddNegatedScalar(Vector128<double> a, Vector128<double> b, Vector128<double> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_fnmadd_round_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> FusedMultiplyAddNegatedScalar(Vector128<float> a, Vector128<float> b, Vector128<float> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_fmadd_round_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> FusedMultiplyAddScalar(Vector128<double> a, Vector128<double> b, Vector128<double> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_fmadd_round_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> FusedMultiplyAddScalar(Vector128<float> a, Vector128<float> b, Vector128<float> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_fmaddsub_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplyAddSubtract(Vector512<double> a, Vector512<double> b, Vector512<double> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_fmaddsub_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplyAddSubtract(Vector512<float> a, Vector512<float> b, Vector512<float> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_fmsub_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplySubtract(Vector512<double> a, Vector512<double> b, Vector512<double> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_fmsub_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplySubtract(Vector512<float> a, Vector512<float> b, Vector512<float> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_fmsubadd_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplySubtractAdd(Vector512<double> a, Vector512<double> b, Vector512<double> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_fmsubadd_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplySubtractAdd(Vector512<float> a, Vector512<float> b, Vector512<float> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_fnmsub_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> FusedMultiplySubtractNegated(Vector512<double> a, Vector512<double> b, Vector512<double> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_fnmsub_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> FusedMultiplySubtractNegated(Vector512<float> a, Vector512<float> b, Vector512<float> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_fnmsub_round_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> FusedMultiplySubtractNegatedScalar(Vector128<double> a, Vector128<double> b, Vector128<double> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_fnmsub_round_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> FusedMultiplySubtractNegatedScalar(Vector128<float> a, Vector128<float> b, Vector128<float> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_fmsub_round_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> FusedMultiplySubtractScalar(Vector128<double> a, Vector128<double> b, Vector128<double> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_fmsub_round_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> FusedMultiplySubtractScalar(Vector128<float> a, Vector128<float> b, Vector128<float> c, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "il2x_mm_getexp_sd_1", Header = "il2x_simd.h")]
		public static extern Vector128<double> GetExponentScalar(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_getexp_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> GetExponentScalar(Vector128<double> upper, Vector128<double> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_getexp_ss_1", Header = "il2x_simd.h")]
		public static extern Vector128<float> GetExponentScalar(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_getexp_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> GetExponentScalar(Vector128<float> upper, Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_getmant_sd_1", Header = "il2x_simd.h")]
		public static extern Vector128<double> GetMantissaScalar(Vector128<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm_getmant_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> GetMantissaScalar(Vector128<double> upper, Vector128<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm_getmant_ss_1", Header = "il2x_simd.h")]
		public static extern Vector128<float> GetMantissaScalar(Vector128<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm_getmant_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> GetMantissaScalar(Vector128<float> upper, Vector128<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_mul_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Multiply(Vector512<double> left, Vector512<double> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_mul_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Multiply(Vector512<float> left, Vector512<float> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_mul_round_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> MultiplyScalar(Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_mul_round_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyScalar(Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "il2x_mm_rcp14_sd_1", Header = "il2x_simd.h")]
		public static extern Vector128<double> Reciprocal14Scalar(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_rcp14_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Reciprocal14Scalar(Vector128<double> upper, Vector128<double> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_rcp14_ss_1", Header = "il2x_simd.h")]
		public static extern Vector128<float> Reciprocal14Scalar(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_rcp14_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> Reciprocal14Scalar(Vector128<float> upper, Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_rsqrt14_sd_1", Header = "il2x_simd.h")]
		public static extern Vector128<double> ReciprocalSqrt14Scalar(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_rsqrt14_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ReciprocalSqrt14Scalar(Vector128<double> upper, Vector128<double> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_rsqrt14_ss_1", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReciprocalSqrt14Scalar(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_rsqrt14_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ReciprocalSqrt14Scalar(Vector128<float> upper, Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_mm_roundscale_sd_1", Header = "il2x_simd.h")]
		public static extern Vector128<double> RoundScaleScalar(Vector128<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_roundscale_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> RoundScaleScalar(Vector128<double> upper, Vector128<double> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "il2x_mm_roundscale_ss_1", Header = "il2x_simd.h")]
		public static extern Vector128<float> RoundScaleScalar(Vector128<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_roundscale_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> RoundScaleScalar(Vector128<float> upper, Vector128<float> value, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm512_scalef_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Scale(Vector512<double> left, Vector512<double> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_scalef_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Scale(Vector512<float> left, Vector512<float> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_scalef_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ScaleScalar(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "_mm_scalef_round_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> ScaleScalar(Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_scalef_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ScaleScalar(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "_mm_scalef_round_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> ScaleScalar(Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_sqrt_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Sqrt(Vector512<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_sqrt_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Sqrt(Vector512<float> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_sqrt_round_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> SqrtScalar(Vector128<double> upper, Vector128<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_sqrt_round_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> SqrtScalar(Vector128<float> upper, Vector128<float> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_sub_round_pd", Header = "il2x_simd.h")]
		public static extern Vector512<double> Subtract(Vector512<double> left, Vector512<double> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm512_sub_round_ps", Header = "il2x_simd.h")]
		public static extern Vector512<float> Subtract(Vector512<float> left, Vector512<float> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_sub_round_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> SubtractScalar(Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		[NativeExtern(NativeTarget.C, "_mm_sub_round_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> SubtractScalar(Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

		/// <summary>The instructions on 128 and 256 bit vectors (AVX-512 VL), which IL2X always has together with the ones on 512 bit vectors.</summary>
		[InstructionSet(InstructionSet.Avx512F)]
		public abstract class VL
		{
			internal VL() { }

			public static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm256_abs_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> Abs(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_max_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> Max(Vector256<long> left, Vector256<long> right);

			[NativeExtern(NativeTarget.C, "_mm256_max_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> Max(Vector256<ulong> left, Vector256<ulong> right);

			[NativeExtern(NativeTarget.C, "_mm256_min_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> Min(Vector256<long> left, Vector256<long> right);

			[NativeExtern(NativeTarget.C, "_mm256_min_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> Min(Vector256<ulong> left, Vector256<ulong> right);

			[NativeExtern(NativeTarget.C, "_mm256_srai_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> ShiftRightArithmetic(Vector256<long> value, byte count);

			[NativeExtern(NativeTarget.C, "_mm256_sra_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> ShiftRightArithmetic(Vector256<long> value, Vector128<long> count);

			[NativeExtern(NativeTarget.C, "_mm256_srav_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> ShiftRightArithmeticVariable(Vector256<long> value, Vector256<ulong> count);

			[NativeExtern(NativeTarget.C, "_mm256_rol_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> RotateLeft(Vector256<int> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm256_rol_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> RotateLeft(Vector256<uint> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm256_rol_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> RotateLeft(Vector256<long> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm256_rol_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> RotateLeft(Vector256<ulong> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm256_rolv_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> RotateLeftVariable(Vector256<int> value, Vector256<uint> count);

			[NativeExtern(NativeTarget.C, "_mm256_rolv_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> RotateLeftVariable(Vector256<uint> value, Vector256<uint> count);

			[NativeExtern(NativeTarget.C, "_mm256_rolv_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> RotateLeftVariable(Vector256<long> value, Vector256<ulong> count);

			[NativeExtern(NativeTarget.C, "_mm256_rolv_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> RotateLeftVariable(Vector256<ulong> value, Vector256<ulong> count);

			[NativeExtern(NativeTarget.C, "_mm256_ror_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> RotateRight(Vector256<int> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm256_ror_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> RotateRight(Vector256<uint> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm256_ror_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> RotateRight(Vector256<long> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm256_ror_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> RotateRight(Vector256<ulong> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm256_rorv_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> RotateRightVariable(Vector256<int> value, Vector256<uint> count);

			[NativeExtern(NativeTarget.C, "_mm256_rorv_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> RotateRightVariable(Vector256<uint> value, Vector256<uint> count);

			[NativeExtern(NativeTarget.C, "_mm256_rorv_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> RotateRightVariable(Vector256<long> value, Vector256<ulong> count);

			[NativeExtern(NativeTarget.C, "_mm256_rorv_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> RotateRightVariable(Vector256<ulong> value, Vector256<ulong> count);

			[NativeExtern(NativeTarget.C, "_mm256_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<sbyte> TernaryLogic(Vector256<sbyte> a, Vector256<sbyte> b, Vector256<sbyte> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<byte> TernaryLogic(Vector256<byte> a, Vector256<byte> b, Vector256<byte> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<short> TernaryLogic(Vector256<short> a, Vector256<short> b, Vector256<short> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<ushort> TernaryLogic(Vector256<ushort> a, Vector256<ushort> b, Vector256<ushort> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> TernaryLogic(Vector256<int> a, Vector256<int> b, Vector256<int> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> TernaryLogic(Vector256<uint> a, Vector256<uint> b, Vector256<uint> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_ternarylogic_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> TernaryLogic(Vector256<long> a, Vector256<long> b, Vector256<long> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_ternarylogic_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> TernaryLogic(Vector256<ulong> a, Vector256<ulong> b, Vector256<ulong> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpeq_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> CompareEqual(Vector256<int> left, Vector256<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpeq_epu32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> CompareEqual(Vector256<uint> left, Vector256<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpeq_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> CompareEqual(Vector256<long> left, Vector256<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpeq_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> CompareEqual(Vector256<ulong> left, Vector256<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpgt_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> CompareGreaterThan(Vector256<int> left, Vector256<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpgt_epu32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> CompareGreaterThan(Vector256<uint> left, Vector256<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpgt_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> CompareGreaterThan(Vector256<long> left, Vector256<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpgt_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> CompareGreaterThan(Vector256<ulong> left, Vector256<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpge_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> CompareGreaterThanOrEqual(Vector256<int> left, Vector256<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpge_epu32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> CompareGreaterThanOrEqual(Vector256<uint> left, Vector256<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpge_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> CompareGreaterThanOrEqual(Vector256<long> left, Vector256<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpge_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> CompareGreaterThanOrEqual(Vector256<ulong> left, Vector256<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmplt_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> CompareLessThan(Vector256<int> left, Vector256<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmplt_epu32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> CompareLessThan(Vector256<uint> left, Vector256<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmplt_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> CompareLessThan(Vector256<long> left, Vector256<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmplt_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> CompareLessThan(Vector256<ulong> left, Vector256<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmple_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> CompareLessThanOrEqual(Vector256<int> left, Vector256<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmple_epu32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> CompareLessThanOrEqual(Vector256<uint> left, Vector256<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmple_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> CompareLessThanOrEqual(Vector256<long> left, Vector256<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmple_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> CompareLessThanOrEqual(Vector256<ulong> left, Vector256<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpneq_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> CompareNotEqual(Vector256<int> left, Vector256<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpneq_epu32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> CompareNotEqual(Vector256<uint> left, Vector256<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpneq_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> CompareNotEqual(Vector256<long> left, Vector256<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmpneq_epu64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> CompareNotEqual(Vector256<ulong> left, Vector256<ulong> right);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepu32_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> ConvertToVector256Single(Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtps_epu32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> ConvertToVector256UInt32(Vector256<float> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvttps_epu32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> ConvertToVector256UInt32WithTruncation(Vector256<float> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepu32_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> ConvertToVector256Double(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_permutex2var_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> PermuteVar8x32x2(Vector256<int> lower, Vector256<int> indices, Vector256<int> upper);

			[NativeExtern(NativeTarget.C, "_mm256_permutex2var_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> PermuteVar8x32x2(Vector256<uint> lower, Vector256<uint> indices, Vector256<uint> upper);

			[NativeExtern(NativeTarget.C, "_mm256_permutex2var_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> PermuteVar4x64x2(Vector256<long> lower, Vector256<long> indices, Vector256<long> upper);

			[NativeExtern(NativeTarget.C, "_mm256_permutex2var_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> PermuteVar4x64x2(Vector256<ulong> lower, Vector256<ulong> indices, Vector256<ulong> upper);

			[NativeExtern(NativeTarget.C, "_mm_abs_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> Abs(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_max_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> Max(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "_mm_max_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> Max(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "_mm_min_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> Min(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "_mm_min_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> Min(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "_mm_srai_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ShiftRightArithmetic(Vector128<long> value, byte count);

			[NativeExtern(NativeTarget.C, "_mm_sra_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ShiftRightArithmetic(Vector128<long> value, Vector128<long> count);

			[NativeExtern(NativeTarget.C, "_mm_srav_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ShiftRightArithmeticVariable(Vector128<long> value, Vector128<ulong> count);

			[NativeExtern(NativeTarget.C, "_mm_rol_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> RotateLeft(Vector128<int> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm_rol_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> RotateLeft(Vector128<uint> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm_rol_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> RotateLeft(Vector128<long> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm_rol_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> RotateLeft(Vector128<ulong> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm_rolv_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> RotateLeftVariable(Vector128<int> value, Vector128<uint> count);

			[NativeExtern(NativeTarget.C, "_mm_rolv_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> RotateLeftVariable(Vector128<uint> value, Vector128<uint> count);

			[NativeExtern(NativeTarget.C, "_mm_rolv_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> RotateLeftVariable(Vector128<long> value, Vector128<ulong> count);

			[NativeExtern(NativeTarget.C, "_mm_rolv_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> RotateLeftVariable(Vector128<ulong> value, Vector128<ulong> count);

			[NativeExtern(NativeTarget.C, "_mm_ror_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> RotateRight(Vector128<int> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm_ror_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> RotateRight(Vector128<uint> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm_ror_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> RotateRight(Vector128<long> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm_ror_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> RotateRight(Vector128<ulong> value, [ConstantExpected] byte count);

			[NativeExtern(NativeTarget.C, "_mm_rorv_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> RotateRightVariable(Vector128<int> value, Vector128<uint> count);

			[NativeExtern(NativeTarget.C, "_mm_rorv_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> RotateRightVariable(Vector128<uint> value, Vector128<uint> count);

			[NativeExtern(NativeTarget.C, "_mm_rorv_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> RotateRightVariable(Vector128<long> value, Vector128<ulong> count);

			[NativeExtern(NativeTarget.C, "_mm_rorv_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> RotateRightVariable(Vector128<ulong> value, Vector128<ulong> count);

			[NativeExtern(NativeTarget.C, "_mm_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> TernaryLogic(Vector128<sbyte> a, Vector128<sbyte> b, Vector128<sbyte> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<byte> TernaryLogic(Vector128<byte> a, Vector128<byte> b, Vector128<byte> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<short> TernaryLogic(Vector128<short> a, Vector128<short> b, Vector128<short> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> TernaryLogic(Vector128<ushort> a, Vector128<ushort> b, Vector128<ushort> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> TernaryLogic(Vector128<int> a, Vector128<int> b, Vector128<int> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_ternarylogic_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> TernaryLogic(Vector128<uint> a, Vector128<uint> b, Vector128<uint> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_ternarylogic_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> TernaryLogic(Vector128<long> a, Vector128<long> b, Vector128<long> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_ternarylogic_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> TernaryLogic(Vector128<ulong> a, Vector128<ulong> b, Vector128<ulong> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpeq_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> CompareEqual(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpeq_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> CompareEqual(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpeq_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareEqual(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpeq_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareEqual(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpgt_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> CompareGreaterThan(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpgt_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> CompareGreaterThan(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpgt_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareGreaterThan(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpgt_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareGreaterThan(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpge_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> CompareGreaterThanOrEqual(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpge_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> CompareGreaterThanOrEqual(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpge_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareGreaterThanOrEqual(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpge_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareGreaterThanOrEqual(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmplt_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> CompareLessThan(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmplt_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> CompareLessThan(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmplt_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareLessThan(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmplt_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareLessThan(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmple_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> CompareLessThanOrEqual(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmple_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> CompareLessThanOrEqual(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmple_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareLessThanOrEqual(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmple_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareLessThanOrEqual(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpneq_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> CompareNotEqual(Vector128<int> left, Vector128<int> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpneq_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> CompareNotEqual(Vector128<uint> left, Vector128<uint> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpneq_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> CompareNotEqual(Vector128<long> left, Vector128<long> right);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmpneq_epu64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> CompareNotEqual(Vector128<ulong> left, Vector128<ulong> right);

			[NativeExtern(NativeTarget.C, "_mm_cvtepu32_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> ConvertToVector128Single(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtps_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_cvttps_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32WithTruncation(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepu32_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> ConvertToVector128Double(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm_permutex2var_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> PermuteVar4x32x2(Vector128<int> lower, Vector128<int> indices, Vector128<int> upper);

			[NativeExtern(NativeTarget.C, "_mm_permutex2var_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> PermuteVar4x32x2(Vector128<uint> lower, Vector128<uint> indices, Vector128<uint> upper);

			[NativeExtern(NativeTarget.C, "_mm_permutex2var_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> PermuteVar2x64x2(Vector128<long> lower, Vector128<long> indices, Vector128<long> upper);

			[NativeExtern(NativeTarget.C, "_mm_permutex2var_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> PermuteVar2x64x2(Vector128<ulong> lower, Vector128<ulong> indices, Vector128<ulong> upper);

			[NativeExtern(NativeTarget.C, "il2x_mm256_permutexvar_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> PermuteVar4x64(Vector256<long> value, Vector256<long> control);

			[NativeExtern(NativeTarget.C, "il2x_mm256_permutexvar_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> PermuteVar4x64(Vector256<ulong> value, Vector256<ulong> control);

			[NativeExtern(NativeTarget.C, "il2x_mm256_permutexvar_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> PermuteVar4x64(Vector256<double> value, Vector256<long> control);

			[NativeExtern(NativeTarget.C, "_mm256_scalef_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> Scale(Vector256<float> left, Vector256<float> right);

			[NativeExtern(NativeTarget.C, "_mm256_rcp14_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> Reciprocal14(Vector256<float> value);

			[NativeExtern(NativeTarget.C, "_mm256_rsqrt14_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> ReciprocalSqrt14(Vector256<float> value);

			[NativeExtern(NativeTarget.C, "_mm256_getexp_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> GetExponent(Vector256<float> value);

			[NativeExtern(NativeTarget.C, "_mm256_roundscale_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> RoundScale(Vector256<float> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_scalef_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> Scale(Vector256<double> left, Vector256<double> right);

			[NativeExtern(NativeTarget.C, "_mm256_rcp14_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> Reciprocal14(Vector256<double> value);

			[NativeExtern(NativeTarget.C, "_mm256_rsqrt14_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> ReciprocalSqrt14(Vector256<double> value);

			[NativeExtern(NativeTarget.C, "_mm256_getexp_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> GetExponent(Vector256<double> value);

			[NativeExtern(NativeTarget.C, "_mm256_roundscale_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> RoundScale(Vector256<double> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_alignr_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> AlignRight32(Vector256<int> left, Vector256<int> right, [ConstantExpected] byte mask);

			[NativeExtern(NativeTarget.C, "_mm256_alignr_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> AlignRight32(Vector256<uint> left, Vector256<uint> right, [ConstantExpected] byte mask);

			[NativeExtern(NativeTarget.C, "_mm256_alignr_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> AlignRight64(Vector256<long> left, Vector256<long> right, [ConstantExpected] byte mask);

			[NativeExtern(NativeTarget.C, "_mm256_alignr_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> AlignRight64(Vector256<ulong> left, Vector256<ulong> right, [ConstantExpected] byte mask);

			[NativeExtern(NativeTarget.C, "_mm256_permutex2var_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> PermuteVar8x32x2(Vector256<float> lower, Vector256<int> indices, Vector256<float> upper);

			[NativeExtern(NativeTarget.C, "_mm256_permutex2var_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> PermuteVar4x64x2(Vector256<double> lower, Vector256<long> indices, Vector256<double> upper);

			[NativeExtern(NativeTarget.C, "_mm256_cvtpd_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32(Vector256<double> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvttpd_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32WithTruncation(Vector256<double> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector256<int> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector256<int> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtusepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128ByteWithSaturation(Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtsepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByteWithSaturation(Vector256<int> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16(Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16(Vector256<int> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtusepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16WithSaturation(Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtsepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16WithSaturation(Vector256<int> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtusepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128ByteWithSaturation(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtsepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByteWithSaturation(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtusepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16WithSaturation(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtsepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16WithSaturation(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> ConvertToVector128Int32(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtusepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32WithSaturation(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtsepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> ConvertToVector128Int32WithSaturation(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm_scalef_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> Scale(Vector128<float> left, Vector128<float> right);

			[NativeExtern(NativeTarget.C, "_mm_rcp14_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> Reciprocal14(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_rsqrt14_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> ReciprocalSqrt14(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_getexp_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> GetExponent(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_roundscale_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> RoundScale(Vector128<float> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_scalef_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> Scale(Vector128<double> left, Vector128<double> right);

			[NativeExtern(NativeTarget.C, "_mm_rcp14_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> Reciprocal14(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_rsqrt14_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> ReciprocalSqrt14(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_getexp_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> GetExponent(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_roundscale_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> RoundScale(Vector128<double> value, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_alignr_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> AlignRight32(Vector128<int> left, Vector128<int> right, [ConstantExpected] byte mask);

			[NativeExtern(NativeTarget.C, "_mm_alignr_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> AlignRight32(Vector128<uint> left, Vector128<uint> right, [ConstantExpected] byte mask);

			[NativeExtern(NativeTarget.C, "_mm_alignr_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> AlignRight64(Vector128<long> left, Vector128<long> right, [ConstantExpected] byte mask);

			[NativeExtern(NativeTarget.C, "_mm_alignr_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> AlignRight64(Vector128<ulong> left, Vector128<ulong> right, [ConstantExpected] byte mask);

			[NativeExtern(NativeTarget.C, "_mm_permutex2var_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> PermuteVar4x32x2(Vector128<float> lower, Vector128<int> indices, Vector128<float> upper);

			[NativeExtern(NativeTarget.C, "_mm_permutex2var_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> PermuteVar2x64x2(Vector128<double> lower, Vector128<long> indices, Vector128<double> upper);

			[NativeExtern(NativeTarget.C, "_mm_cvtpd_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_cvttpd_epu32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32WithTruncation(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtusepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128ByteWithSaturation(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByteWithSaturation(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtusepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16WithSaturation(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16WithSaturation(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128Byte(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtusepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<byte> ConvertToVector128ByteWithSaturation(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByteWithSaturation(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtusepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16WithSaturation(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16WithSaturation(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> ConvertToVector128Int32(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtusepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32WithSaturation(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> ConvertToVector128Int32WithSaturation(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_shuffle_i32x4", Header = "il2x_simd.h")]
			public static extern Vector256<int> Shuffle2x128(Vector256<int> left, Vector256<int> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_shuffle_i32x4", Header = "il2x_simd.h")]
			public static extern Vector256<uint> Shuffle2x128(Vector256<uint> left, Vector256<uint> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_shuffle_i64x2", Header = "il2x_simd.h")]
			public static extern Vector256<long> Shuffle2x128(Vector256<long> left, Vector256<long> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_shuffle_i64x2", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> Shuffle2x128(Vector256<ulong> left, Vector256<ulong> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_shuffle_f32x4", Header = "il2x_simd.h")]
			public static extern Vector256<float> Shuffle2x128(Vector256<float> left, Vector256<float> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_shuffle_f64x2", Header = "il2x_simd.h")]
			public static extern Vector256<double> Shuffle2x128(Vector256<double> left, Vector256<double> right, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_blend_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> BlendVariable(Vector128<double> left, Vector128<double> right, Vector128<double> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_blend_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> BlendVariable(Vector128<int> left, Vector128<int> right, Vector128<int> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_blend_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> BlendVariable(Vector128<long> left, Vector128<long> right, Vector128<long> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_blend_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> BlendVariable(Vector128<float> left, Vector128<float> right, Vector128<float> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_blend_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> BlendVariable(Vector128<uint> left, Vector128<uint> right, Vector128<uint> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_blend_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> BlendVariable(Vector128<ulong> left, Vector128<ulong> right, Vector128<ulong> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_blend_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> BlendVariable(Vector256<double> left, Vector256<double> right, Vector256<double> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_blend_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> BlendVariable(Vector256<int> left, Vector256<int> right, Vector256<int> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_blend_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> BlendVariable(Vector256<long> left, Vector256<long> right, Vector256<long> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_blend_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> BlendVariable(Vector256<float> left, Vector256<float> right, Vector256<float> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_blend_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> BlendVariable(Vector256<uint> left, Vector256<uint> right, Vector256<uint> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_blend_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> BlendVariable(Vector256<ulong> left, Vector256<ulong> right, Vector256<ulong> mask);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compress_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> Compress(Vector128<double> merge, Vector128<double> mask, Vector128<double> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compress_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> Compress(Vector128<int> merge, Vector128<int> mask, Vector128<int> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compress_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> Compress(Vector128<long> merge, Vector128<long> mask, Vector128<long> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compress_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> Compress(Vector128<float> merge, Vector128<float> mask, Vector128<float> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compress_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> Compress(Vector128<uint> merge, Vector128<uint> mask, Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compress_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> Compress(Vector128<ulong> merge, Vector128<ulong> mask, Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compress_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> Compress(Vector256<double> merge, Vector256<double> mask, Vector256<double> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compress_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> Compress(Vector256<int> merge, Vector256<int> mask, Vector256<int> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compress_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> Compress(Vector256<long> merge, Vector256<long> mask, Vector256<long> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compress_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> Compress(Vector256<float> merge, Vector256<float> mask, Vector256<float> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compress_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> Compress(Vector256<uint> merge, Vector256<uint> mask, Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compress_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> Compress(Vector256<ulong> merge, Vector256<ulong> mask, Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compressstoreu_pd", Header = "il2x_simd.h")]
			public static extern void CompressStore(double* address, Vector128<double> mask, Vector128<double> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compressstoreu_pd", Header = "il2x_simd.h")]
			public static extern void CompressStore(double* address, Vector256<double> mask, Vector256<double> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compressstoreu_epi32", Header = "il2x_simd.h")]
			public static extern void CompressStore(int* address, Vector128<int> mask, Vector128<int> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compressstoreu_epi32", Header = "il2x_simd.h")]
			public static extern void CompressStore(int* address, Vector256<int> mask, Vector256<int> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compressstoreu_epi64", Header = "il2x_simd.h")]
			public static extern void CompressStore(long* address, Vector128<long> mask, Vector128<long> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compressstoreu_epi64", Header = "il2x_simd.h")]
			public static extern void CompressStore(long* address, Vector256<long> mask, Vector256<long> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compressstoreu_ps", Header = "il2x_simd.h")]
			public static extern void CompressStore(float* address, Vector128<float> mask, Vector128<float> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compressstoreu_ps", Header = "il2x_simd.h")]
			public static extern void CompressStore(float* address, Vector256<float> mask, Vector256<float> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compressstoreu_epi32", Header = "il2x_simd.h")]
			public static extern void CompressStore(uint* address, Vector128<uint> mask, Vector128<uint> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compressstoreu_epi32", Header = "il2x_simd.h")]
			public static extern void CompressStore(uint* address, Vector256<uint> mask, Vector256<uint> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_compressstoreu_epi64", Header = "il2x_simd.h")]
			public static extern void CompressStore(ulong* address, Vector128<ulong> mask, Vector128<ulong> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_compressstoreu_epi64", Header = "il2x_simd.h")]
			public static extern void CompressStore(ulong* address, Vector256<ulong> mask, Vector256<ulong> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expand_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> Expand(Vector128<double> merge, Vector128<double> mask, Vector128<double> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expand_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> Expand(Vector128<int> merge, Vector128<int> mask, Vector128<int> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expand_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> Expand(Vector128<long> merge, Vector128<long> mask, Vector128<long> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expand_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> Expand(Vector128<float> merge, Vector128<float> mask, Vector128<float> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expand_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> Expand(Vector128<uint> merge, Vector128<uint> mask, Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expand_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> Expand(Vector128<ulong> merge, Vector128<ulong> mask, Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expand_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> Expand(Vector256<double> merge, Vector256<double> mask, Vector256<double> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expand_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> Expand(Vector256<int> merge, Vector256<int> mask, Vector256<int> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expand_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> Expand(Vector256<long> merge, Vector256<long> mask, Vector256<long> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expand_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> Expand(Vector256<float> merge, Vector256<float> mask, Vector256<float> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expand_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> Expand(Vector256<uint> merge, Vector256<uint> mask, Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expand_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> Expand(Vector256<ulong> merge, Vector256<ulong> mask, Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expandloadu_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> ExpandLoad(double* address, Vector128<double> mask, Vector128<double> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expandloadu_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> ExpandLoad(double* address, Vector256<double> mask, Vector256<double> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expandloadu_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> ExpandLoad(int* address, Vector128<int> mask, Vector128<int> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expandloadu_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> ExpandLoad(int* address, Vector256<int> mask, Vector256<int> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expandloadu_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> ExpandLoad(long* address, Vector128<long> mask, Vector128<long> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expandloadu_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> ExpandLoad(long* address, Vector256<long> mask, Vector256<long> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expandloadu_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> ExpandLoad(float* address, Vector128<float> mask, Vector128<float> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expandloadu_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> ExpandLoad(float* address, Vector256<float> mask, Vector256<float> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expandloadu_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ExpandLoad(uint* address, Vector128<uint> mask, Vector128<uint> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expandloadu_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> ExpandLoad(uint* address, Vector256<uint> mask, Vector256<uint> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_expandloadu_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> ExpandLoad(ulong* address, Vector128<ulong> mask, Vector128<ulong> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_expandloadu_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> ExpandLoad(ulong* address, Vector256<ulong> mask, Vector256<ulong> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_loadu_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> MaskLoad(double* address, Vector128<double> mask, Vector128<double> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_loadu_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> MaskLoad(double* address, Vector256<double> mask, Vector256<double> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_loadu_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> MaskLoad(int* address, Vector128<int> mask, Vector128<int> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_loadu_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> MaskLoad(int* address, Vector256<int> mask, Vector256<int> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_loadu_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> MaskLoad(long* address, Vector128<long> mask, Vector128<long> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_loadu_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> MaskLoad(long* address, Vector256<long> mask, Vector256<long> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_loadu_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> MaskLoad(float* address, Vector128<float> mask, Vector128<float> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_loadu_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> MaskLoad(float* address, Vector256<float> mask, Vector256<float> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_loadu_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> MaskLoad(uint* address, Vector128<uint> mask, Vector128<uint> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_loadu_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> MaskLoad(uint* address, Vector256<uint> mask, Vector256<uint> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_loadu_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> MaskLoad(ulong* address, Vector128<ulong> mask, Vector128<ulong> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_loadu_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> MaskLoad(ulong* address, Vector256<ulong> mask, Vector256<ulong> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_load_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> MaskLoadAligned(double* address, Vector128<double> mask, Vector128<double> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_load_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> MaskLoadAligned(double* address, Vector256<double> mask, Vector256<double> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_load_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> MaskLoadAligned(int* address, Vector128<int> mask, Vector128<int> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_load_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<int> MaskLoadAligned(int* address, Vector256<int> mask, Vector256<int> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_load_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> MaskLoadAligned(long* address, Vector128<long> mask, Vector128<long> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_load_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<long> MaskLoadAligned(long* address, Vector256<long> mask, Vector256<long> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_load_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> MaskLoadAligned(float* address, Vector128<float> mask, Vector128<float> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_load_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> MaskLoadAligned(float* address, Vector256<float> mask, Vector256<float> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_load_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> MaskLoadAligned(uint* address, Vector128<uint> mask, Vector128<uint> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_load_epi32", Header = "il2x_simd.h")]
			public static extern Vector256<uint> MaskLoadAligned(uint* address, Vector256<uint> mask, Vector256<uint> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_load_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> MaskLoadAligned(ulong* address, Vector128<ulong> mask, Vector128<ulong> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_load_epi64", Header = "il2x_simd.h")]
			public static extern Vector256<ulong> MaskLoadAligned(ulong* address, Vector256<ulong> mask, Vector256<ulong> merge);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_storeu_pd", Header = "il2x_simd.h")]
			public static extern void MaskStore(double* address, Vector128<double> mask, Vector128<double> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_storeu_pd", Header = "il2x_simd.h")]
			public static extern void MaskStore(double* address, Vector256<double> mask, Vector256<double> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_storeu_epi32", Header = "il2x_simd.h")]
			public static extern void MaskStore(int* address, Vector128<int> mask, Vector128<int> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_storeu_epi32", Header = "il2x_simd.h")]
			public static extern void MaskStore(int* address, Vector256<int> mask, Vector256<int> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_storeu_epi64", Header = "il2x_simd.h")]
			public static extern void MaskStore(long* address, Vector128<long> mask, Vector128<long> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_storeu_epi64", Header = "il2x_simd.h")]
			public static extern void MaskStore(long* address, Vector256<long> mask, Vector256<long> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_storeu_ps", Header = "il2x_simd.h")]
			public static extern void MaskStore(float* address, Vector128<float> mask, Vector128<float> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_storeu_ps", Header = "il2x_simd.h")]
			public static extern void MaskStore(float* address, Vector256<float> mask, Vector256<float> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_storeu_epi32", Header = "il2x_simd.h")]
			public static extern void MaskStore(uint* address, Vector128<uint> mask, Vector128<uint> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_storeu_epi32", Header = "il2x_simd.h")]
			public static extern void MaskStore(uint* address, Vector256<uint> mask, Vector256<uint> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_storeu_epi64", Header = "il2x_simd.h")]
			public static extern void MaskStore(ulong* address, Vector128<ulong> mask, Vector128<ulong> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_storeu_epi64", Header = "il2x_simd.h")]
			public static extern void MaskStore(ulong* address, Vector256<ulong> mask, Vector256<ulong> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_store_pd", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(double* address, Vector128<double> mask, Vector128<double> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_store_pd", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(double* address, Vector256<double> mask, Vector256<double> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_store_epi32", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(int* address, Vector128<int> mask, Vector128<int> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_store_epi32", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(int* address, Vector256<int> mask, Vector256<int> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_store_epi64", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(long* address, Vector128<long> mask, Vector128<long> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_store_epi64", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(long* address, Vector256<long> mask, Vector256<long> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_store_ps", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(float* address, Vector128<float> mask, Vector128<float> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_store_ps", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(float* address, Vector256<float> mask, Vector256<float> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_store_epi32", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(uint* address, Vector128<uint> mask, Vector128<uint> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_store_epi32", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(uint* address, Vector256<uint> mask, Vector256<uint> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_mask_store_epi64", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(ulong* address, Vector128<ulong> mask, Vector128<ulong> source);

			[NativeExtern(NativeTarget.C, "il2x_mm256_mask_store_epi64", Header = "il2x_simd.h")]
			public static extern void MaskStoreAligned(ulong* address, Vector256<ulong> mask, Vector256<ulong> source);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmp_pd_k", Header = "il2x_simd.h")]
			public static extern Vector128<double> Compare(Vector128<double> left, Vector128<double> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

			[NativeExtern(NativeTarget.C, "il2x_mm_cmp_ps_k", Header = "il2x_simd.h")]
			public static extern Vector128<float> Compare(Vector128<float> left, Vector128<float> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmp_pd_k", Header = "il2x_simd.h")]
			public static extern Vector256<double> Compare(Vector256<double> left, Vector256<double> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

			[NativeExtern(NativeTarget.C, "il2x_mm256_cmp_ps_k", Header = "il2x_simd.h")]
			public static extern Vector256<float> Compare(Vector256<float> left, Vector256<float> right, [ConstantExpected(Max = (byte)31)] FloatComparisonMode mode);

			public static Vector128<double> CompareEqual(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.OrderedEqualNonSignaling);

			public static Vector128<float> CompareEqual(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.OrderedEqualNonSignaling);

			public static Vector256<double> CompareEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedEqualNonSignaling);

			public static Vector256<float> CompareEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedEqualNonSignaling);

			public static Vector128<double> CompareGreaterThan(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanSignaling);

			public static Vector128<float> CompareGreaterThan(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanSignaling);

			public static Vector256<double> CompareGreaterThan(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanSignaling);

			public static Vector256<float> CompareGreaterThan(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanSignaling);

			public static Vector128<double> CompareGreaterThanOrEqual(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanOrEqualSignaling);

			public static Vector128<float> CompareGreaterThanOrEqual(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanOrEqualSignaling);

			public static Vector256<double> CompareGreaterThanOrEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanOrEqualSignaling);

			public static Vector256<float> CompareGreaterThanOrEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedGreaterThanOrEqualSignaling);

			public static Vector128<double> CompareLessThan(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanSignaling);

			public static Vector128<float> CompareLessThan(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanSignaling);

			public static Vector256<double> CompareLessThan(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanSignaling);

			public static Vector256<float> CompareLessThan(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanSignaling);

			public static Vector128<double> CompareLessThanOrEqual(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanOrEqualSignaling);

			public static Vector128<float> CompareLessThanOrEqual(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanOrEqualSignaling);

			public static Vector256<double> CompareLessThanOrEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanOrEqualSignaling);

			public static Vector256<float> CompareLessThanOrEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedLessThanOrEqualSignaling);

			public static Vector128<double> CompareNotEqual(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotEqualNonSignaling);

			public static Vector128<float> CompareNotEqual(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotEqualNonSignaling);

			public static Vector256<double> CompareNotEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotEqualNonSignaling);

			public static Vector256<float> CompareNotEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotEqualNonSignaling);

			public static Vector128<double> CompareNotGreaterThan(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanSignaling);

			public static Vector128<float> CompareNotGreaterThan(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanSignaling);

			public static Vector256<double> CompareNotGreaterThan(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanSignaling);

			public static Vector256<float> CompareNotGreaterThan(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanSignaling);

			public static Vector128<double> CompareNotGreaterThanOrEqual(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanOrEqualSignaling);

			public static Vector128<float> CompareNotGreaterThanOrEqual(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanOrEqualSignaling);

			public static Vector256<double> CompareNotGreaterThanOrEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanOrEqualSignaling);

			public static Vector256<float> CompareNotGreaterThanOrEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotGreaterThanOrEqualSignaling);

			public static Vector128<double> CompareNotLessThan(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanSignaling);

			public static Vector128<float> CompareNotLessThan(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanSignaling);

			public static Vector256<double> CompareNotLessThan(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanSignaling);

			public static Vector256<float> CompareNotLessThan(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanSignaling);

			public static Vector128<double> CompareNotLessThanOrEqual(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanOrEqualSignaling);

			public static Vector128<float> CompareNotLessThanOrEqual(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanOrEqualSignaling);

			public static Vector256<double> CompareNotLessThanOrEqual(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanOrEqualSignaling);

			public static Vector256<float> CompareNotLessThanOrEqual(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNotLessThanOrEqualSignaling);

			public static Vector128<double> CompareOrdered(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.OrderedNonSignaling);

			public static Vector128<float> CompareOrdered(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.OrderedNonSignaling);

			public static Vector256<double> CompareOrdered(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.OrderedNonSignaling);

			public static Vector256<float> CompareOrdered(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.OrderedNonSignaling);

			public static Vector128<double> CompareUnordered(Vector128<double> left, Vector128<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNonSignaling);

			public static Vector128<float> CompareUnordered(Vector128<float> left, Vector128<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNonSignaling);

			public static Vector256<double> CompareUnordered(Vector256<double> left, Vector256<double> right) => Compare(left, right, FloatComparisonMode.UnorderedNonSignaling);

			public static Vector256<float> CompareUnordered(Vector256<float> left, Vector256<float> right) => Compare(left, right, FloatComparisonMode.UnorderedNonSignaling);

			[NativeExtern(NativeTarget.C, "_mm_fixupimm_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> Fixup(Vector128<double> left, Vector128<double> right, Vector128<long> table, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_fixupimm_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> Fixup(Vector128<float> left, Vector128<float> right, Vector128<int> table, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_fixupimm_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> Fixup(Vector256<double> left, Vector256<double> right, Vector256<long> table, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm256_fixupimm_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> Fixup(Vector256<float> left, Vector256<float> right, Vector256<int> table, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm_getmant_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> GetMantissa(Vector128<double> value, [ConstantExpected(Max = (byte)15)] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm_getmant_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> GetMantissa(Vector128<float> value, [ConstantExpected(Max = (byte)15)] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm256_getmant_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> GetMantissa(Vector256<double> value, [ConstantExpected(Max = (byte)15)] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm256_getmant_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> GetMantissa(Vector256<float> value, [ConstantExpected(Max = (byte)15)] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm_ternarylogic_pd", Header = "il2x_simd.h")]
			public static extern Vector128<double> TernaryLogic(Vector128<double> a, Vector128<double> b, Vector128<double> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm_ternarylogic_ps", Header = "il2x_simd.h")]
			public static extern Vector128<float> TernaryLogic(Vector128<float> a, Vector128<float> b, Vector128<float> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm256_ternarylogic_pd", Header = "il2x_simd.h")]
			public static extern Vector256<double> TernaryLogic(Vector256<double> a, Vector256<double> b, Vector256<double> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "il2x_mm256_ternarylogic_ps", Header = "il2x_simd.h")]
			public static extern Vector256<float> TernaryLogic(Vector256<float> a, Vector256<float> b, Vector256<float> c, [ConstantExpected] byte control);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16(Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<short> ConvertToVector128Int16(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> ConvertToVector128Int32(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<int> ConvertToVector128Int32(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector128<uint> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector128<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi32_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector256<uint> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi8", Header = "il2x_simd.h")]
			public static extern Vector128<sbyte> ConvertToVector128SByte(Vector256<ulong> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16(Vector128<int> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi32_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16(Vector256<int> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi16", Header = "il2x_simd.h")]
			public static extern Vector128<ushort> ConvertToVector128UInt16(Vector256<long> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32(Vector128<long> value);

			[NativeExtern(NativeTarget.C, "_mm256_cvtepi64_epi32", Header = "il2x_simd.h")]
			public static extern Vector128<uint> ConvertToVector128UInt32(Vector256<long> value);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Avx512F, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm_cvtss_u64", Header = "il2x_simd.h")]
			public static extern ulong ConvertToUInt64(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtsd_u64", Header = "il2x_simd.h")]
			public static extern ulong ConvertToUInt64(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_cvttss_u64", Header = "il2x_simd.h")]
			public static extern ulong ConvertToUInt64WithTruncation(Vector128<float> value);

			[NativeExtern(NativeTarget.C, "_mm_cvttsd_u64", Header = "il2x_simd.h")]
			public static extern ulong ConvertToUInt64WithTruncation(Vector128<double> value);

			[NativeExtern(NativeTarget.C, "_mm_cvtu64_ss", Header = "il2x_simd.h")]
			public static extern Vector128<float> ConvertScalarToVector128Single(Vector128<float> upper, ulong value);

			[NativeExtern(NativeTarget.C, "_mm_cvtu64_sd", Header = "il2x_simd.h")]
			public static extern Vector128<double> ConvertScalarToVector128Double(Vector128<double> upper, ulong value);

			[NativeExtern(NativeTarget.C, "_mm_cvt_roundi64_sd", Header = "il2x_simd.h")]
			public static extern Vector128<double> ConvertScalarToVector128Double(Vector128<double> upper, long value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

			[NativeExtern(NativeTarget.C, "_mm_cvt_roundu64_sd", Header = "il2x_simd.h")]
			public static extern Vector128<double> ConvertScalarToVector128Double(Vector128<double> upper, ulong value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

			[NativeExtern(NativeTarget.C, "_mm_cvt_roundi64_ss", Header = "il2x_simd.h")]
			public static extern Vector128<float> ConvertScalarToVector128Single(Vector128<float> upper, long value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

			[NativeExtern(NativeTarget.C, "_mm_cvt_roundu64_ss", Header = "il2x_simd.h")]
			public static extern Vector128<float> ConvertScalarToVector128Single(Vector128<float> upper, ulong value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

			[NativeExtern(NativeTarget.C, "_mm_cvt_roundsd_i64", Header = "il2x_simd.h")]
			public static extern long ConvertToInt64(Vector128<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

			[NativeExtern(NativeTarget.C, "_mm_cvt_roundss_i64", Header = "il2x_simd.h")]
			public static extern long ConvertToInt64(Vector128<float> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

			[NativeExtern(NativeTarget.C, "_mm_cvt_roundsd_u64", Header = "il2x_simd.h")]
			public static extern ulong ConvertToUInt64(Vector128<double> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);

			[NativeExtern(NativeTarget.C, "_mm_cvt_roundss_u64", Header = "il2x_simd.h")]
			public static extern ulong ConvertToUInt64(Vector128<float> value, [ConstantExpected(Max = FloatRoundingMode.ToZero)] FloatRoundingMode mode);
		}
	}
}
