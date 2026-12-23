using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>SSE4.1.</summary>
	[InstructionSet(InstructionSet.Sse41)]
	public abstract unsafe class Sse41 : Ssse3
	{
		internal Sse41() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_blend_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> Blend(Vector128<short> left, Vector128<short> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_blend_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Blend(Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_blend_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Blend(Vector128<float> left, Vector128<float> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_blend_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Blend(Vector128<double> left, Vector128<double> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_blendv_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> BlendVariable(Vector128<float> left, Vector128<float> right, Vector128<float> mask);

		[NativeExtern(NativeTarget.C, "_mm_blendv_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> BlendVariable(Vector128<double> left, Vector128<double> right, Vector128<double> mask);

		[NativeExtern(NativeTarget.C, "_mm_blendv_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> BlendVariable(Vector128<sbyte> left, Vector128<sbyte> right, Vector128<sbyte> mask);

		[NativeExtern(NativeTarget.C, "_mm_blendv_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> BlendVariable(Vector128<byte> left, Vector128<byte> right, Vector128<byte> mask);

		[NativeExtern(NativeTarget.C, "_mm_blendv_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<short> BlendVariable(Vector128<short> left, Vector128<short> right, Vector128<short> mask);

		[NativeExtern(NativeTarget.C, "_mm_blendv_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> BlendVariable(Vector128<ushort> left, Vector128<ushort> right, Vector128<ushort> mask);

		[NativeExtern(NativeTarget.C, "_mm_blendv_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<int> BlendVariable(Vector128<int> left, Vector128<int> right, Vector128<int> mask);

		[NativeExtern(NativeTarget.C, "_mm_blendv_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<uint> BlendVariable(Vector128<uint> left, Vector128<uint> right, Vector128<uint> mask);

		[NativeExtern(NativeTarget.C, "_mm_blendv_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<long> BlendVariable(Vector128<long> left, Vector128<long> right, Vector128<long> mask);

		[NativeExtern(NativeTarget.C, "_mm_blendv_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> BlendVariable(Vector128<ulong> left, Vector128<ulong> right, Vector128<ulong> mask);

		[NativeExtern(NativeTarget.C, "_mm_ceil_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Ceiling(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_ceil_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Ceiling(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_ceil_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> CeilingScalar(Vector128<float> upper, Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_ceil_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> CeilingScalar(Vector128<double> upper, Vector128<double> value);

		public static Vector128<float> CeilingScalar(Vector128<float> value) => CeilingScalar(value, value);

		public static Vector128<double> CeilingScalar(Vector128<double> value) => CeilingScalar(value, value);

		[NativeExtern(NativeTarget.C, "_mm_floor_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Floor(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_floor_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> Floor(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "_mm_floor_ss", Header = "il2x_simd.h")]
		public static extern Vector128<float> FloorScalar(Vector128<float> upper, Vector128<float> value);

		[NativeExtern(NativeTarget.C, "_mm_floor_sd", Header = "il2x_simd.h")]
		public static extern Vector128<double> FloorScalar(Vector128<double> upper, Vector128<double> value);

		public static Vector128<float> FloorScalar(Vector128<float> value) => FloorScalar(value, value);

		public static Vector128<double> FloorScalar(Vector128<double> value) => FloorScalar(value, value);

		[NativeExtern(NativeTarget.C, "_mm_round_ps", Header = "il2x_simd.h")]
		internal static extern Vector128<float> Round(Vector128<float> value, [ConstantExpected] byte mode);

		[NativeExtern(NativeTarget.C, "_mm_round_pd", Header = "il2x_simd.h")]
		internal static extern Vector128<double> Round(Vector128<double> value, [ConstantExpected] byte mode);

		[NativeExtern(NativeTarget.C, "_mm_round_ss", Header = "il2x_simd.h")]
		internal static extern Vector128<float> RoundScalar(Vector128<float> upper, Vector128<float> value, [ConstantExpected] byte mode);

		[NativeExtern(NativeTarget.C, "_mm_round_sd", Header = "il2x_simd.h")]
		internal static extern Vector128<double> RoundScalar(Vector128<double> upper, Vector128<double> value, [ConstantExpected] byte mode);

		public static Vector128<float> RoundToNearestInteger(Vector128<float> value) => Round(value, 8);

		public static Vector128<float> RoundToNearestIntegerScalar(Vector128<float> upper, Vector128<float> value) => RoundScalar(upper, value, 8);

		public static Vector128<float> RoundToNearestIntegerScalar(Vector128<float> value) => RoundScalar(value, value, 8);

		public static Vector128<double> RoundToNearestInteger(Vector128<double> value) => Round(value, 8);

		public static Vector128<double> RoundToNearestIntegerScalar(Vector128<double> upper, Vector128<double> value) => RoundScalar(upper, value, 8);

		public static Vector128<double> RoundToNearestIntegerScalar(Vector128<double> value) => RoundScalar(value, value, 8);

		public static Vector128<float> RoundToNegativeInfinity(Vector128<float> value) => Round(value, 9);

		public static Vector128<float> RoundToNegativeInfinityScalar(Vector128<float> upper, Vector128<float> value) => RoundScalar(upper, value, 9);

		public static Vector128<float> RoundToNegativeInfinityScalar(Vector128<float> value) => RoundScalar(value, value, 9);

		public static Vector128<double> RoundToNegativeInfinity(Vector128<double> value) => Round(value, 9);

		public static Vector128<double> RoundToNegativeInfinityScalar(Vector128<double> upper, Vector128<double> value) => RoundScalar(upper, value, 9);

		public static Vector128<double> RoundToNegativeInfinityScalar(Vector128<double> value) => RoundScalar(value, value, 9);

		public static Vector128<float> RoundToPositiveInfinity(Vector128<float> value) => Round(value, 10);

		public static Vector128<float> RoundToPositiveInfinityScalar(Vector128<float> upper, Vector128<float> value) => RoundScalar(upper, value, 10);

		public static Vector128<float> RoundToPositiveInfinityScalar(Vector128<float> value) => RoundScalar(value, value, 10);

		public static Vector128<double> RoundToPositiveInfinity(Vector128<double> value) => Round(value, 10);

		public static Vector128<double> RoundToPositiveInfinityScalar(Vector128<double> upper, Vector128<double> value) => RoundScalar(upper, value, 10);

		public static Vector128<double> RoundToPositiveInfinityScalar(Vector128<double> value) => RoundScalar(value, value, 10);

		public static Vector128<float> RoundToZero(Vector128<float> value) => Round(value, 11);

		public static Vector128<float> RoundToZeroScalar(Vector128<float> upper, Vector128<float> value) => RoundScalar(upper, value, 11);

		public static Vector128<float> RoundToZeroScalar(Vector128<float> value) => RoundScalar(value, value, 11);

		public static Vector128<double> RoundToZero(Vector128<double> value) => Round(value, 11);

		public static Vector128<double> RoundToZeroScalar(Vector128<double> upper, Vector128<double> value) => RoundScalar(upper, value, 11);

		public static Vector128<double> RoundToZeroScalar(Vector128<double> value) => RoundScalar(value, value, 11);

		public static Vector128<float> RoundCurrentDirection(Vector128<float> value) => Round(value, 4);

		public static Vector128<float> RoundCurrentDirectionScalar(Vector128<float> upper, Vector128<float> value) => RoundScalar(upper, value, 4);

		public static Vector128<float> RoundCurrentDirectionScalar(Vector128<float> value) => RoundScalar(value, value, 4);

		public static Vector128<double> RoundCurrentDirection(Vector128<double> value) => Round(value, 4);

		public static Vector128<double> RoundCurrentDirectionScalar(Vector128<double> upper, Vector128<double> value) => RoundScalar(upper, value, 4);

		public static Vector128<double> RoundCurrentDirectionScalar(Vector128<double> value) => RoundScalar(value, value, 4);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> CompareEqual(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_cmpeq_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> CompareEqual(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_cvtepi8_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToVector128Int16(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepu8_epi16", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToVector128Int16(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepi8_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepu8_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepi16_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepu16_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepi8_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepu8_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepi16_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepu16_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepi32_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "_mm_cvtepu32_epi64", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "_mm_dp_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> DotProduct(Vector128<float> left, Vector128<float> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_dp_pd", Header = "il2x_simd.h")]
		public static extern Vector128<double> DotProduct(Vector128<double> left, Vector128<double> right, [ConstantExpected] byte control);

		[NativeExtern(NativeTarget.C, "_mm_extract_epi8", Header = "il2x_simd.h")]
		public static extern byte Extract(Vector128<byte> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm_extract_epi32", Header = "il2x_simd.h")]
		public static extern int Extract(Vector128<int> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm_extract_epi32", Header = "il2x_simd.h")]
		public static extern uint Extract(Vector128<uint> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm_insert_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Insert(Vector128<sbyte> value, sbyte data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm_insert_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Insert(Vector128<byte> value, byte data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm_insert_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Insert(Vector128<int> value, int data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm_insert_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Insert(Vector128<uint> value, uint data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm_insert_ps", Header = "il2x_simd.h")]
		public static extern Vector128<float> Insert(Vector128<float> value, Vector128<float> data, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "_mm_max_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Max(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_max_epu16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Max(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_max_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Max(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_max_epu32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Max(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_min_epi8", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> Min(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_min_epu16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> Min(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_min_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> Min(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_min_epu32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Min(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_minpos_epu16", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MinHorizontal(Vector128<ushort> value);

		[NativeExtern(NativeTarget.C, "_mm_mpsadbw_epu8", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> MultipleSumAbsoluteDifferences(Vector128<byte> left, Vector128<byte> right, [ConstantExpected] byte mask);

		[NativeExtern(NativeTarget.C, "_mm_mul_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<long> Multiply(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_mullo_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyLow(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_mullo_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MultiplyLow(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_packus_epi32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> PackUnsignedSaturate(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_testz_si128", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_testz_si128", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_testz_si128", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_testz_si128", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_testz_si128", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_testz_si128", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_testz_si128", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_testz_si128", Header = "il2x_simd.h")]
		public static extern bool TestZ(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_testc_si128", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_testc_si128", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_testc_si128", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_testc_si128", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_testc_si128", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_testc_si128", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_testc_si128", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_testc_si128", Header = "il2x_simd.h")]
		public static extern bool TestC(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_testnzc_si128", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "_mm_testnzc_si128", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "_mm_testnzc_si128", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "_mm_testnzc_si128", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "_mm_testnzc_si128", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "_mm_testnzc_si128", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "_mm_testnzc_si128", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "_mm_testnzc_si128", Header = "il2x_simd.h")]
		public static extern bool TestNotZAndNotC(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "_mm_stream_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<sbyte> LoadAlignedVector128NonTemporal(sbyte* address);

		[NativeExtern(NativeTarget.C, "_mm_stream_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> LoadAlignedVector128NonTemporal(byte* address);

		[NativeExtern(NativeTarget.C, "_mm_stream_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<short> LoadAlignedVector128NonTemporal(short* address);

		[NativeExtern(NativeTarget.C, "_mm_stream_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> LoadAlignedVector128NonTemporal(ushort* address);

		[NativeExtern(NativeTarget.C, "_mm_stream_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<int> LoadAlignedVector128NonTemporal(int* address);

		[NativeExtern(NativeTarget.C, "_mm_stream_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<uint> LoadAlignedVector128NonTemporal(uint* address);

		[NativeExtern(NativeTarget.C, "_mm_stream_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<long> LoadAlignedVector128NonTemporal(long* address);

		[NativeExtern(NativeTarget.C, "_mm_stream_load_si128", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> LoadAlignedVector128NonTemporal(ulong* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_extract_ps_f32", Header = "il2x_simd.h")]
		public static extern float Extract(Vector128<float> value, [ConstantExpected] byte index);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepu8_epi16_at", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToVector128Int16(byte* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepi8_epi16_at", Header = "il2x_simd.h")]
		public static extern Vector128<short> ConvertToVector128Int16(sbyte* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepu8_epi32_at", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32(byte* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepi16_epi32_at", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32(short* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepi8_epi32_at", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32(sbyte* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepu16_epi32_at", Header = "il2x_simd.h")]
		public static extern Vector128<int> ConvertToVector128Int32(ushort* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepu8_epi64_at", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(byte* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepi16_epi64_at", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(short* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepi32_epi64_at", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(int* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepi8_epi64_at", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(sbyte* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepu16_epi64_at", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(ushort* address);

		[NativeExtern(NativeTarget.C, "il2x_mm_cvtepu32_epi64_at", Header = "il2x_simd.h")]
		public static extern Vector128<long> ConvertToVector128Int64(uint* address);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Sse41, Is64Bit = true)]
		public new abstract class X64 : Ssse3.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "il2x_mm_extract_epi64", Header = "il2x_simd.h")]
			public static extern long Extract(Vector128<long> value, [ConstantExpected] byte index);

			[NativeExtern(NativeTarget.C, "il2x_mm_extract_epi64", Header = "il2x_simd.h")]
			public static extern ulong Extract(Vector128<ulong> value, [ConstantExpected] byte index);

			[NativeExtern(NativeTarget.C, "il2x_mm_insert_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<long> Insert(Vector128<long> value, long data, [ConstantExpected] byte index);

			[NativeExtern(NativeTarget.C, "il2x_mm_insert_epi64", Header = "il2x_simd.h")]
			public static extern Vector128<ulong> Insert(Vector128<ulong> value, ulong data, [ConstantExpected] byte index);
		}
	}
}
