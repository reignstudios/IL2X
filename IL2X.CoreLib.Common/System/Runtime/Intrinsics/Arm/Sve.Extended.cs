using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	// The methods of Sve beyond the ones of Sve.cs: the gathers and scatters, the loads that widen, fault first or do
	// not fault, the stores that narrow, the forms on two to four vectors, the conversions, the counts, the break
	// masks, and the methods that move elements. Written by a generator from the declarations of .NET 11; each is a
	// function of il2x_simd.h (il2x_svx_<method>_<types>), under the rules of Sve.cs: the vectors are vectors of NEON
	// there, a mask is compared with zero on its way in and written as all bits of its true elements on its way out,
	// and an instruction that has no mask in .NET runs on all elements.
	//
	// An immediate operand is a number like any other here: the function has one case for each value the instruction
	// takes, the C compiler keeps the one of a constant, and a value outside the range throws
	// ArgumentOutOfRangeException, as in .NET. The counts that take a pattern are managed code, since a pattern is a
	// number at run time (ElementsOf).
	public abstract unsafe partial class Sve
	{
		public static Vector<double> AbsoluteCompareGreaterThan(Vector<double> left, Vector<double> right) => AbsoluteCompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_AbsoluteCompareGreaterThan_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> AbsoluteCompareGreaterThan128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> AbsoluteCompareGreaterThan(Vector<float> left, Vector<float> right) => AbsoluteCompareGreaterThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_AbsoluteCompareGreaterThan_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> AbsoluteCompareGreaterThan128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> AbsoluteCompareGreaterThanOrEqual(Vector<double> left, Vector<double> right) => AbsoluteCompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_AbsoluteCompareGreaterThanOrEqual_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> AbsoluteCompareGreaterThanOrEqual128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> AbsoluteCompareGreaterThanOrEqual(Vector<float> left, Vector<float> right) => AbsoluteCompareGreaterThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_AbsoluteCompareGreaterThanOrEqual_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> AbsoluteCompareGreaterThanOrEqual128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> AbsoluteCompareLessThan(Vector<double> left, Vector<double> right) => AbsoluteCompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_AbsoluteCompareLessThan_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> AbsoluteCompareLessThan128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> AbsoluteCompareLessThan(Vector<float> left, Vector<float> right) => AbsoluteCompareLessThan128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_AbsoluteCompareLessThan_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> AbsoluteCompareLessThan128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> AbsoluteCompareLessThanOrEqual(Vector<double> left, Vector<double> right) => AbsoluteCompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_AbsoluteCompareLessThanOrEqual_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> AbsoluteCompareLessThanOrEqual128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> AbsoluteCompareLessThanOrEqual(Vector<float> left, Vector<float> right) => AbsoluteCompareLessThanOrEqual128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_AbsoluteCompareLessThanOrEqual_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> AbsoluteCompareLessThanOrEqual128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> AddRotateComplex(Vector<double> left, Vector<double> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_AddRotateComplex_f64_f64_nu8_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> AddRotateComplex128(Vector128<double> left, Vector128<double> right, int rotation);

		public static Vector<float> AddRotateComplex(Vector<float> left, Vector<float> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rotation)
		{
			if (rotation > 1) throw new ArgumentOutOfRangeException(nameof(rotation));
			return AddRotateComplex128(left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_AddRotateComplex_f32_f32_nu8_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> AddRotateComplex128(Vector128<float> left, Vector128<float> right, int rotation);

		public static Vector<byte> BooleanNot(Vector<byte> value) => BooleanNot128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_BooleanNot_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> BooleanNot128(Vector128<byte> value);

		public static Vector<int> BooleanNot(Vector<int> value) => BooleanNot128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_BooleanNot_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> BooleanNot128(Vector128<int> value);

		public static Vector<long> BooleanNot(Vector<long> value) => BooleanNot128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_BooleanNot_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> BooleanNot128(Vector128<long> value);

		public static Vector<sbyte> BooleanNot(Vector<sbyte> value) => BooleanNot128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_BooleanNot_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> BooleanNot128(Vector128<sbyte> value);

		public static Vector<short> BooleanNot(Vector<short> value) => BooleanNot128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_BooleanNot_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> BooleanNot128(Vector128<short> value);

		public static Vector<uint> BooleanNot(Vector<uint> value) => BooleanNot128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_BooleanNot_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> BooleanNot128(Vector128<uint> value);

		public static Vector<ulong> BooleanNot(Vector<ulong> value) => BooleanNot128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_BooleanNot_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> BooleanNot128(Vector128<ulong> value);

		public static Vector<ushort> BooleanNot(Vector<ushort> value) => BooleanNot128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_BooleanNot_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> BooleanNot128(Vector128<ushort> value);

		public static Vector<uint> Compute16BitAddresses(Vector<uint> bases, Vector<int> indices) => Compute16BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute16BitAddresses_u32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Compute16BitAddresses128(Vector128<uint> bases, Vector128<int> indices);

		public static Vector<uint> Compute16BitAddresses(Vector<uint> bases, Vector<uint> indices) => Compute16BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute16BitAddresses_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Compute16BitAddresses128(Vector128<uint> bases, Vector128<uint> indices);

		public static Vector<ulong> Compute16BitAddresses(Vector<ulong> bases, Vector<long> indices) => Compute16BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute16BitAddresses_u64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Compute16BitAddresses128(Vector128<ulong> bases, Vector128<long> indices);

		public static Vector<ulong> Compute16BitAddresses(Vector<ulong> bases, Vector<ulong> indices) => Compute16BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute16BitAddresses_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Compute16BitAddresses128(Vector128<ulong> bases, Vector128<ulong> indices);

		public static Vector<uint> Compute32BitAddresses(Vector<uint> bases, Vector<int> indices) => Compute32BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute32BitAddresses_u32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Compute32BitAddresses128(Vector128<uint> bases, Vector128<int> indices);

		public static Vector<uint> Compute32BitAddresses(Vector<uint> bases, Vector<uint> indices) => Compute32BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute32BitAddresses_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Compute32BitAddresses128(Vector128<uint> bases, Vector128<uint> indices);

		public static Vector<ulong> Compute32BitAddresses(Vector<ulong> bases, Vector<long> indices) => Compute32BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute32BitAddresses_u64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Compute32BitAddresses128(Vector128<ulong> bases, Vector128<long> indices);

		public static Vector<ulong> Compute32BitAddresses(Vector<ulong> bases, Vector<ulong> indices) => Compute32BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute32BitAddresses_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Compute32BitAddresses128(Vector128<ulong> bases, Vector128<ulong> indices);

		public static Vector<uint> Compute64BitAddresses(Vector<uint> bases, Vector<int> indices) => Compute64BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute64BitAddresses_u32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Compute64BitAddresses128(Vector128<uint> bases, Vector128<int> indices);

		public static Vector<uint> Compute64BitAddresses(Vector<uint> bases, Vector<uint> indices) => Compute64BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute64BitAddresses_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Compute64BitAddresses128(Vector128<uint> bases, Vector128<uint> indices);

		public static Vector<ulong> Compute64BitAddresses(Vector<ulong> bases, Vector<long> indices) => Compute64BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute64BitAddresses_u64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Compute64BitAddresses128(Vector128<ulong> bases, Vector128<long> indices);

		public static Vector<ulong> Compute64BitAddresses(Vector<ulong> bases, Vector<ulong> indices) => Compute64BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute64BitAddresses_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Compute64BitAddresses128(Vector128<ulong> bases, Vector128<ulong> indices);

		public static Vector<uint> Compute8BitAddresses(Vector<uint> bases, Vector<int> indices) => Compute8BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute8BitAddresses_u32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Compute8BitAddresses128(Vector128<uint> bases, Vector128<int> indices);

		public static Vector<uint> Compute8BitAddresses(Vector<uint> bases, Vector<uint> indices) => Compute8BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute8BitAddresses_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Compute8BitAddresses128(Vector128<uint> bases, Vector128<uint> indices);

		public static Vector<ulong> Compute8BitAddresses(Vector<ulong> bases, Vector<long> indices) => Compute8BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute8BitAddresses_u64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Compute8BitAddresses128(Vector128<ulong> bases, Vector128<long> indices);

		public static Vector<ulong> Compute8BitAddresses(Vector<ulong> bases, Vector<ulong> indices) => Compute8BitAddresses128(bases.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Compute8BitAddresses_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Compute8BitAddresses128(Vector128<ulong> bases, Vector128<ulong> indices);

		public static Vector<byte> ConditionalExtractAfterLastActiveElement(Vector<byte> mask, Vector<byte> defaultScalar, Vector<byte> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ConditionalExtractAfterLastActiveElement128(Vector128<byte> mask, Vector128<byte> defaultScalar, Vector128<byte> data);

		public static byte ConditionalExtractAfterLastActiveElement(Vector<byte> mask, byte defaultValue, Vector<byte> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_u8_nu8_u8_rnu8", Header = "il2x_simd.h")]
		private static extern byte ConditionalExtractAfterLastActiveElement128(Vector128<byte> mask, byte defaultValue, Vector128<byte> data);

		public static Vector<double> ConditionalExtractAfterLastActiveElement(Vector<double> mask, Vector<double> defaultScalar, Vector<double> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_f64_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ConditionalExtractAfterLastActiveElement128(Vector128<double> mask, Vector128<double> defaultScalar, Vector128<double> data);

		public static double ConditionalExtractAfterLastActiveElement(Vector<double> mask, double defaultValue, Vector<double> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_f64_nf64_f64_rnf64", Header = "il2x_simd.h")]
		private static extern double ConditionalExtractAfterLastActiveElement128(Vector128<double> mask, double defaultValue, Vector128<double> data);

		public static Vector<float> ConditionalExtractAfterLastActiveElement(Vector<float> mask, Vector<float> defaultScalar, Vector<float> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_f32_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConditionalExtractAfterLastActiveElement128(Vector128<float> mask, Vector128<float> defaultScalar, Vector128<float> data);

		public static float ConditionalExtractAfterLastActiveElement(Vector<float> mask, float defaultValue, Vector<float> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_f32_nf32_f32_rnf32", Header = "il2x_simd.h")]
		private static extern float ConditionalExtractAfterLastActiveElement128(Vector128<float> mask, float defaultValue, Vector128<float> data);

		public static Vector<int> ConditionalExtractAfterLastActiveElement(Vector<int> mask, Vector<int> defaultScalar, Vector<int> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ConditionalExtractAfterLastActiveElement128(Vector128<int> mask, Vector128<int> defaultScalar, Vector128<int> data);

		public static int ConditionalExtractAfterLastActiveElement(Vector<int> mask, int defaultValue, Vector<int> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_s32_ns32_s32_rns32", Header = "il2x_simd.h")]
		private static extern int ConditionalExtractAfterLastActiveElement128(Vector128<int> mask, int defaultValue, Vector128<int> data);

		public static Vector<long> ConditionalExtractAfterLastActiveElement(Vector<long> mask, Vector<long> defaultScalar, Vector<long> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ConditionalExtractAfterLastActiveElement128(Vector128<long> mask, Vector128<long> defaultScalar, Vector128<long> data);

		public static long ConditionalExtractAfterLastActiveElement(Vector<long> mask, long defaultValue, Vector<long> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_s64_ns64_s64_rns64", Header = "il2x_simd.h")]
		private static extern long ConditionalExtractAfterLastActiveElement128(Vector128<long> mask, long defaultValue, Vector128<long> data);

		public static Vector<sbyte> ConditionalExtractAfterLastActiveElement(Vector<sbyte> mask, Vector<sbyte> defaultScalar, Vector<sbyte> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ConditionalExtractAfterLastActiveElement128(Vector128<sbyte> mask, Vector128<sbyte> defaultScalar, Vector128<sbyte> data);

		public static sbyte ConditionalExtractAfterLastActiveElement(Vector<sbyte> mask, sbyte defaultValue, Vector<sbyte> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_s8_ns8_s8_rns8", Header = "il2x_simd.h")]
		private static extern sbyte ConditionalExtractAfterLastActiveElement128(Vector128<sbyte> mask, sbyte defaultValue, Vector128<sbyte> data);

		public static Vector<short> ConditionalExtractAfterLastActiveElement(Vector<short> mask, Vector<short> defaultScalar, Vector<short> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ConditionalExtractAfterLastActiveElement128(Vector128<short> mask, Vector128<short> defaultScalar, Vector128<short> data);

		public static short ConditionalExtractAfterLastActiveElement(Vector<short> mask, short defaultValue, Vector<short> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_s16_ns16_s16_rns16", Header = "il2x_simd.h")]
		private static extern short ConditionalExtractAfterLastActiveElement128(Vector128<short> mask, short defaultValue, Vector128<short> data);

		public static Vector<uint> ConditionalExtractAfterLastActiveElement(Vector<uint> mask, Vector<uint> defaultScalar, Vector<uint> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ConditionalExtractAfterLastActiveElement128(Vector128<uint> mask, Vector128<uint> defaultScalar, Vector128<uint> data);

		public static uint ConditionalExtractAfterLastActiveElement(Vector<uint> mask, uint defaultValue, Vector<uint> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_u32_nu32_u32_rnu32", Header = "il2x_simd.h")]
		private static extern uint ConditionalExtractAfterLastActiveElement128(Vector128<uint> mask, uint defaultValue, Vector128<uint> data);

		public static Vector<ulong> ConditionalExtractAfterLastActiveElement(Vector<ulong> mask, Vector<ulong> defaultScalar, Vector<ulong> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ConditionalExtractAfterLastActiveElement128(Vector128<ulong> mask, Vector128<ulong> defaultScalar, Vector128<ulong> data);

		public static ulong ConditionalExtractAfterLastActiveElement(Vector<ulong> mask, ulong defaultValue, Vector<ulong> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_u64_nu64_u64_rnu64", Header = "il2x_simd.h")]
		private static extern ulong ConditionalExtractAfterLastActiveElement128(Vector128<ulong> mask, ulong defaultValue, Vector128<ulong> data);

		public static Vector<ushort> ConditionalExtractAfterLastActiveElement(Vector<ushort> mask, Vector<ushort> defaultScalar, Vector<ushort> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ConditionalExtractAfterLastActiveElement128(Vector128<ushort> mask, Vector128<ushort> defaultScalar, Vector128<ushort> data);

		public static ushort ConditionalExtractAfterLastActiveElement(Vector<ushort> mask, ushort defaultValue, Vector<ushort> data) => ConditionalExtractAfterLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElement_u16_nu16_u16_rnu16", Header = "il2x_simd.h")]
		private static extern ushort ConditionalExtractAfterLastActiveElement128(Vector128<ushort> mask, ushort defaultValue, Vector128<ushort> data);

		public static Vector<byte> ConditionalExtractAfterLastActiveElementAndReplicate(Vector<byte> mask, Vector<byte> defaultValues, Vector<byte> data) => ConditionalExtractAfterLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ConditionalExtractAfterLastActiveElementAndReplicate128(Vector128<byte> mask, Vector128<byte> defaultValues, Vector128<byte> data);

		public static Vector<double> ConditionalExtractAfterLastActiveElementAndReplicate(Vector<double> mask, Vector<double> defaultValues, Vector<double> data) => ConditionalExtractAfterLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_f64_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ConditionalExtractAfterLastActiveElementAndReplicate128(Vector128<double> mask, Vector128<double> defaultValues, Vector128<double> data);

		public static Vector<float> ConditionalExtractAfterLastActiveElementAndReplicate(Vector<float> mask, Vector<float> defaultValues, Vector<float> data) => ConditionalExtractAfterLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_f32_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConditionalExtractAfterLastActiveElementAndReplicate128(Vector128<float> mask, Vector128<float> defaultValues, Vector128<float> data);

		public static Vector<int> ConditionalExtractAfterLastActiveElementAndReplicate(Vector<int> mask, Vector<int> defaultValues, Vector<int> data) => ConditionalExtractAfterLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ConditionalExtractAfterLastActiveElementAndReplicate128(Vector128<int> mask, Vector128<int> defaultValues, Vector128<int> data);

		public static Vector<long> ConditionalExtractAfterLastActiveElementAndReplicate(Vector<long> mask, Vector<long> defaultValues, Vector<long> data) => ConditionalExtractAfterLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ConditionalExtractAfterLastActiveElementAndReplicate128(Vector128<long> mask, Vector128<long> defaultValues, Vector128<long> data);

		public static Vector<sbyte> ConditionalExtractAfterLastActiveElementAndReplicate(Vector<sbyte> mask, Vector<sbyte> defaultValues, Vector<sbyte> data) => ConditionalExtractAfterLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ConditionalExtractAfterLastActiveElementAndReplicate128(Vector128<sbyte> mask, Vector128<sbyte> defaultValues, Vector128<sbyte> data);

		public static Vector<short> ConditionalExtractAfterLastActiveElementAndReplicate(Vector<short> mask, Vector<short> defaultValues, Vector<short> data) => ConditionalExtractAfterLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ConditionalExtractAfterLastActiveElementAndReplicate128(Vector128<short> mask, Vector128<short> defaultValues, Vector128<short> data);

		public static Vector<uint> ConditionalExtractAfterLastActiveElementAndReplicate(Vector<uint> mask, Vector<uint> defaultValues, Vector<uint> data) => ConditionalExtractAfterLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ConditionalExtractAfterLastActiveElementAndReplicate128(Vector128<uint> mask, Vector128<uint> defaultValues, Vector128<uint> data);

		public static Vector<ulong> ConditionalExtractAfterLastActiveElementAndReplicate(Vector<ulong> mask, Vector<ulong> defaultValues, Vector<ulong> data) => ConditionalExtractAfterLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ConditionalExtractAfterLastActiveElementAndReplicate128(Vector128<ulong> mask, Vector128<ulong> defaultValues, Vector128<ulong> data);

		public static Vector<ushort> ConditionalExtractAfterLastActiveElementAndReplicate(Vector<ushort> mask, Vector<ushort> defaultValues, Vector<ushort> data) => ConditionalExtractAfterLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractAfterLastActiveElementAndReplicate_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ConditionalExtractAfterLastActiveElementAndReplicate128(Vector128<ushort> mask, Vector128<ushort> defaultValues, Vector128<ushort> data);

		public static Vector<byte> ConditionalExtractLastActiveElement(Vector<byte> mask, Vector<byte> defaultScalar, Vector<byte> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ConditionalExtractLastActiveElement128(Vector128<byte> mask, Vector128<byte> defaultScalar, Vector128<byte> data);

		public static byte ConditionalExtractLastActiveElement(Vector<byte> mask, byte defaultValue, Vector<byte> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_u8_nu8_u8_rnu8", Header = "il2x_simd.h")]
		private static extern byte ConditionalExtractLastActiveElement128(Vector128<byte> mask, byte defaultValue, Vector128<byte> data);

		public static Vector<double> ConditionalExtractLastActiveElement(Vector<double> mask, Vector<double> defaultScalar, Vector<double> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_f64_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ConditionalExtractLastActiveElement128(Vector128<double> mask, Vector128<double> defaultScalar, Vector128<double> data);

		public static double ConditionalExtractLastActiveElement(Vector<double> mask, double defaultValue, Vector<double> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_f64_nf64_f64_rnf64", Header = "il2x_simd.h")]
		private static extern double ConditionalExtractLastActiveElement128(Vector128<double> mask, double defaultValue, Vector128<double> data);

		public static Vector<float> ConditionalExtractLastActiveElement(Vector<float> mask, Vector<float> defaultScalar, Vector<float> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_f32_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConditionalExtractLastActiveElement128(Vector128<float> mask, Vector128<float> defaultScalar, Vector128<float> data);

		public static float ConditionalExtractLastActiveElement(Vector<float> mask, float defaultValue, Vector<float> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_f32_nf32_f32_rnf32", Header = "il2x_simd.h")]
		private static extern float ConditionalExtractLastActiveElement128(Vector128<float> mask, float defaultValue, Vector128<float> data);

		public static Vector<int> ConditionalExtractLastActiveElement(Vector<int> mask, Vector<int> defaultScalar, Vector<int> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ConditionalExtractLastActiveElement128(Vector128<int> mask, Vector128<int> defaultScalar, Vector128<int> data);

		public static int ConditionalExtractLastActiveElement(Vector<int> mask, int defaultValue, Vector<int> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_s32_ns32_s32_rns32", Header = "il2x_simd.h")]
		private static extern int ConditionalExtractLastActiveElement128(Vector128<int> mask, int defaultValue, Vector128<int> data);

		public static Vector<long> ConditionalExtractLastActiveElement(Vector<long> mask, Vector<long> defaultScalar, Vector<long> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ConditionalExtractLastActiveElement128(Vector128<long> mask, Vector128<long> defaultScalar, Vector128<long> data);

		public static long ConditionalExtractLastActiveElement(Vector<long> mask, long defaultValue, Vector<long> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_s64_ns64_s64_rns64", Header = "il2x_simd.h")]
		private static extern long ConditionalExtractLastActiveElement128(Vector128<long> mask, long defaultValue, Vector128<long> data);

		public static Vector<sbyte> ConditionalExtractLastActiveElement(Vector<sbyte> mask, Vector<sbyte> defaultScalar, Vector<sbyte> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ConditionalExtractLastActiveElement128(Vector128<sbyte> mask, Vector128<sbyte> defaultScalar, Vector128<sbyte> data);

		public static sbyte ConditionalExtractLastActiveElement(Vector<sbyte> mask, sbyte defaultValue, Vector<sbyte> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_s8_ns8_s8_rns8", Header = "il2x_simd.h")]
		private static extern sbyte ConditionalExtractLastActiveElement128(Vector128<sbyte> mask, sbyte defaultValue, Vector128<sbyte> data);

		public static Vector<short> ConditionalExtractLastActiveElement(Vector<short> mask, Vector<short> defaultScalar, Vector<short> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ConditionalExtractLastActiveElement128(Vector128<short> mask, Vector128<short> defaultScalar, Vector128<short> data);

		public static short ConditionalExtractLastActiveElement(Vector<short> mask, short defaultValue, Vector<short> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_s16_ns16_s16_rns16", Header = "il2x_simd.h")]
		private static extern short ConditionalExtractLastActiveElement128(Vector128<short> mask, short defaultValue, Vector128<short> data);

		public static Vector<uint> ConditionalExtractLastActiveElement(Vector<uint> mask, Vector<uint> defaultScalar, Vector<uint> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ConditionalExtractLastActiveElement128(Vector128<uint> mask, Vector128<uint> defaultScalar, Vector128<uint> data);

		public static uint ConditionalExtractLastActiveElement(Vector<uint> mask, uint defaultValue, Vector<uint> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_u32_nu32_u32_rnu32", Header = "il2x_simd.h")]
		private static extern uint ConditionalExtractLastActiveElement128(Vector128<uint> mask, uint defaultValue, Vector128<uint> data);

		public static Vector<ulong> ConditionalExtractLastActiveElement(Vector<ulong> mask, Vector<ulong> defaultScalar, Vector<ulong> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ConditionalExtractLastActiveElement128(Vector128<ulong> mask, Vector128<ulong> defaultScalar, Vector128<ulong> data);

		public static ulong ConditionalExtractLastActiveElement(Vector<ulong> mask, ulong defaultValue, Vector<ulong> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_u64_nu64_u64_rnu64", Header = "il2x_simd.h")]
		private static extern ulong ConditionalExtractLastActiveElement128(Vector128<ulong> mask, ulong defaultValue, Vector128<ulong> data);

		public static Vector<ushort> ConditionalExtractLastActiveElement(Vector<ushort> mask, Vector<ushort> defaultScalar, Vector<ushort> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultScalar.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ConditionalExtractLastActiveElement128(Vector128<ushort> mask, Vector128<ushort> defaultScalar, Vector128<ushort> data);

		public static ushort ConditionalExtractLastActiveElement(Vector<ushort> mask, ushort defaultValue, Vector<ushort> data) => ConditionalExtractLastActiveElement128(mask.AsVector128(), defaultValue, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElement_u16_nu16_u16_rnu16", Header = "il2x_simd.h")]
		private static extern ushort ConditionalExtractLastActiveElement128(Vector128<ushort> mask, ushort defaultValue, Vector128<ushort> data);

		public static Vector<byte> ConditionalExtractLastActiveElementAndReplicate(Vector<byte> mask, Vector<byte> defaultValues, Vector<byte> data) => ConditionalExtractLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElementAndReplicate_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ConditionalExtractLastActiveElementAndReplicate128(Vector128<byte> mask, Vector128<byte> defaultValues, Vector128<byte> data);

		public static Vector<double> ConditionalExtractLastActiveElementAndReplicate(Vector<double> mask, Vector<double> defaultValues, Vector<double> data) => ConditionalExtractLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElementAndReplicate_f64_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ConditionalExtractLastActiveElementAndReplicate128(Vector128<double> mask, Vector128<double> defaultValues, Vector128<double> data);

		public static Vector<float> ConditionalExtractLastActiveElementAndReplicate(Vector<float> mask, Vector<float> defaultValues, Vector<float> data) => ConditionalExtractLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElementAndReplicate_f32_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConditionalExtractLastActiveElementAndReplicate128(Vector128<float> mask, Vector128<float> defaultValues, Vector128<float> data);

		public static Vector<int> ConditionalExtractLastActiveElementAndReplicate(Vector<int> mask, Vector<int> defaultValues, Vector<int> data) => ConditionalExtractLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElementAndReplicate_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ConditionalExtractLastActiveElementAndReplicate128(Vector128<int> mask, Vector128<int> defaultValues, Vector128<int> data);

		public static Vector<long> ConditionalExtractLastActiveElementAndReplicate(Vector<long> mask, Vector<long> defaultValues, Vector<long> data) => ConditionalExtractLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElementAndReplicate_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ConditionalExtractLastActiveElementAndReplicate128(Vector128<long> mask, Vector128<long> defaultValues, Vector128<long> data);

		public static Vector<sbyte> ConditionalExtractLastActiveElementAndReplicate(Vector<sbyte> mask, Vector<sbyte> defaultValues, Vector<sbyte> data) => ConditionalExtractLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElementAndReplicate_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ConditionalExtractLastActiveElementAndReplicate128(Vector128<sbyte> mask, Vector128<sbyte> defaultValues, Vector128<sbyte> data);

		public static Vector<short> ConditionalExtractLastActiveElementAndReplicate(Vector<short> mask, Vector<short> defaultValues, Vector<short> data) => ConditionalExtractLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElementAndReplicate_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ConditionalExtractLastActiveElementAndReplicate128(Vector128<short> mask, Vector128<short> defaultValues, Vector128<short> data);

		public static Vector<uint> ConditionalExtractLastActiveElementAndReplicate(Vector<uint> mask, Vector<uint> defaultValues, Vector<uint> data) => ConditionalExtractLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElementAndReplicate_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ConditionalExtractLastActiveElementAndReplicate128(Vector128<uint> mask, Vector128<uint> defaultValues, Vector128<uint> data);

		public static Vector<ulong> ConditionalExtractLastActiveElementAndReplicate(Vector<ulong> mask, Vector<ulong> defaultValues, Vector<ulong> data) => ConditionalExtractLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElementAndReplicate_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ConditionalExtractLastActiveElementAndReplicate128(Vector128<ulong> mask, Vector128<ulong> defaultValues, Vector128<ulong> data);

		public static Vector<ushort> ConditionalExtractLastActiveElementAndReplicate(Vector<ushort> mask, Vector<ushort> defaultValues, Vector<ushort> data) => ConditionalExtractLastActiveElementAndReplicate128(mask.AsVector128(), defaultValues.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConditionalExtractLastActiveElementAndReplicate_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ConditionalExtractLastActiveElementAndReplicate128(Vector128<ushort> mask, Vector128<ushort> defaultValues, Vector128<ushort> data);

		public static Vector<double> ConvertToDouble(Vector<float> value) => ConvertToDouble128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToDouble_f32_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ConvertToDouble128(Vector128<float> value);

		public static Vector<double> ConvertToDouble(Vector<int> value) => ConvertToDouble128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToDouble_s32_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ConvertToDouble128(Vector128<int> value);

		public static Vector<double> ConvertToDouble(Vector<long> value) => ConvertToDouble128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToDouble_s64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ConvertToDouble128(Vector128<long> value);

		public static Vector<double> ConvertToDouble(Vector<uint> value) => ConvertToDouble128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToDouble_u32_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ConvertToDouble128(Vector128<uint> value);

		public static Vector<double> ConvertToDouble(Vector<ulong> value) => ConvertToDouble128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToDouble_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ConvertToDouble128(Vector128<ulong> value);

		public static Vector<int> ConvertToInt32(Vector<double> value) => ConvertToInt32128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToInt32_f64_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ConvertToInt32128(Vector128<double> value);

		public static Vector<int> ConvertToInt32(Vector<float> value) => ConvertToInt32128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToInt32_f32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ConvertToInt32128(Vector128<float> value);

		public static Vector<long> ConvertToInt64(Vector<double> value) => ConvertToInt64128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToInt64_f64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ConvertToInt64128(Vector128<double> value);

		public static Vector<long> ConvertToInt64(Vector<float> value) => ConvertToInt64128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToInt64_f32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ConvertToInt64128(Vector128<float> value);

		public static Vector<float> ConvertToSingle(Vector<double> value) => ConvertToSingle128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToSingle_f64_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConvertToSingle128(Vector128<double> value);

		public static Vector<float> ConvertToSingle(Vector<int> value) => ConvertToSingle128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToSingle_s32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConvertToSingle128(Vector128<int> value);

		public static Vector<float> ConvertToSingle(Vector<long> value) => ConvertToSingle128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToSingle_s64_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConvertToSingle128(Vector128<long> value);

		public static Vector<float> ConvertToSingle(Vector<uint> value) => ConvertToSingle128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToSingle_u32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConvertToSingle128(Vector128<uint> value);

		public static Vector<float> ConvertToSingle(Vector<ulong> value) => ConvertToSingle128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToSingle_u64_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ConvertToSingle128(Vector128<ulong> value);

		public static Vector<uint> ConvertToUInt32(Vector<double> value) => ConvertToUInt32128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToUInt32_f64_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ConvertToUInt32128(Vector128<double> value);

		public static Vector<uint> ConvertToUInt32(Vector<float> value) => ConvertToUInt32128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToUInt32_f32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ConvertToUInt32128(Vector128<float> value);

		public static Vector<ulong> ConvertToUInt64(Vector<double> value) => ConvertToUInt64128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToUInt64_f64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ConvertToUInt64128(Vector128<double> value);

		public static Vector<ulong> ConvertToUInt64(Vector<float> value) => ConvertToUInt64128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ConvertToUInt64_f32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ConvertToUInt64128(Vector128<float> value);

		public static Vector<byte> CreateBreakAfterMask(Vector<byte> totalMask, Vector<byte> fromMask) => CreateBreakAfterMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterMask_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateBreakAfterMask128(Vector128<byte> totalMask, Vector128<byte> fromMask);

		public static Vector<double> CreateBreakAfterMask(Vector<double> totalMask, Vector<double> fromMask) => CreateBreakAfterMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterMask_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateBreakAfterMask128(Vector128<double> totalMask, Vector128<double> fromMask);

		public static Vector<float> CreateBreakAfterMask(Vector<float> totalMask, Vector<float> fromMask) => CreateBreakAfterMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterMask_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateBreakAfterMask128(Vector128<float> totalMask, Vector128<float> fromMask);

		public static Vector<int> CreateBreakAfterMask(Vector<int> totalMask, Vector<int> fromMask) => CreateBreakAfterMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterMask_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateBreakAfterMask128(Vector128<int> totalMask, Vector128<int> fromMask);

		public static Vector<long> CreateBreakAfterMask(Vector<long> totalMask, Vector<long> fromMask) => CreateBreakAfterMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterMask_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateBreakAfterMask128(Vector128<long> totalMask, Vector128<long> fromMask);

		public static Vector<sbyte> CreateBreakAfterMask(Vector<sbyte> totalMask, Vector<sbyte> fromMask) => CreateBreakAfterMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterMask_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateBreakAfterMask128(Vector128<sbyte> totalMask, Vector128<sbyte> fromMask);

		public static Vector<short> CreateBreakAfterMask(Vector<short> totalMask, Vector<short> fromMask) => CreateBreakAfterMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterMask_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateBreakAfterMask128(Vector128<short> totalMask, Vector128<short> fromMask);

		public static Vector<uint> CreateBreakAfterMask(Vector<uint> totalMask, Vector<uint> fromMask) => CreateBreakAfterMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterMask_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateBreakAfterMask128(Vector128<uint> totalMask, Vector128<uint> fromMask);

		public static Vector<ulong> CreateBreakAfterMask(Vector<ulong> totalMask, Vector<ulong> fromMask) => CreateBreakAfterMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterMask_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateBreakAfterMask128(Vector128<ulong> totalMask, Vector128<ulong> fromMask);

		public static Vector<ushort> CreateBreakAfterMask(Vector<ushort> totalMask, Vector<ushort> fromMask) => CreateBreakAfterMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterMask_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateBreakAfterMask128(Vector128<ushort> totalMask, Vector128<ushort> fromMask);

		public static Vector<byte> CreateBreakAfterPropagateMask(Vector<byte> mask, Vector<byte> left, Vector<byte> right) => CreateBreakAfterPropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterPropagateMask_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateBreakAfterPropagateMask128(Vector128<byte> mask, Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> CreateBreakAfterPropagateMask(Vector<double> mask, Vector<double> left, Vector<double> right) => CreateBreakAfterPropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterPropagateMask_f64_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateBreakAfterPropagateMask128(Vector128<double> mask, Vector128<double> left, Vector128<double> right);

		public static Vector<float> CreateBreakAfterPropagateMask(Vector<float> mask, Vector<float> left, Vector<float> right) => CreateBreakAfterPropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterPropagateMask_f32_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateBreakAfterPropagateMask128(Vector128<float> mask, Vector128<float> left, Vector128<float> right);

		public static Vector<int> CreateBreakAfterPropagateMask(Vector<int> mask, Vector<int> left, Vector<int> right) => CreateBreakAfterPropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterPropagateMask_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateBreakAfterPropagateMask128(Vector128<int> mask, Vector128<int> left, Vector128<int> right);

		public static Vector<long> CreateBreakAfterPropagateMask(Vector<long> mask, Vector<long> left, Vector<long> right) => CreateBreakAfterPropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterPropagateMask_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateBreakAfterPropagateMask128(Vector128<long> mask, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> CreateBreakAfterPropagateMask(Vector<sbyte> mask, Vector<sbyte> left, Vector<sbyte> right) => CreateBreakAfterPropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterPropagateMask_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateBreakAfterPropagateMask128(Vector128<sbyte> mask, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> CreateBreakAfterPropagateMask(Vector<short> mask, Vector<short> left, Vector<short> right) => CreateBreakAfterPropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterPropagateMask_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateBreakAfterPropagateMask128(Vector128<short> mask, Vector128<short> left, Vector128<short> right);

		public static Vector<uint> CreateBreakAfterPropagateMask(Vector<uint> mask, Vector<uint> left, Vector<uint> right) => CreateBreakAfterPropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterPropagateMask_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateBreakAfterPropagateMask128(Vector128<uint> mask, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> CreateBreakAfterPropagateMask(Vector<ulong> mask, Vector<ulong> left, Vector<ulong> right) => CreateBreakAfterPropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterPropagateMask_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateBreakAfterPropagateMask128(Vector128<ulong> mask, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> CreateBreakAfterPropagateMask(Vector<ushort> mask, Vector<ushort> left, Vector<ushort> right) => CreateBreakAfterPropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakAfterPropagateMask_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateBreakAfterPropagateMask128(Vector128<ushort> mask, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> CreateBreakBeforeMask(Vector<byte> totalMask, Vector<byte> fromMask) => CreateBreakBeforeMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforeMask_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateBreakBeforeMask128(Vector128<byte> totalMask, Vector128<byte> fromMask);

		public static Vector<double> CreateBreakBeforeMask(Vector<double> totalMask, Vector<double> fromMask) => CreateBreakBeforeMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforeMask_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateBreakBeforeMask128(Vector128<double> totalMask, Vector128<double> fromMask);

		public static Vector<float> CreateBreakBeforeMask(Vector<float> totalMask, Vector<float> fromMask) => CreateBreakBeforeMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforeMask_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateBreakBeforeMask128(Vector128<float> totalMask, Vector128<float> fromMask);

		public static Vector<int> CreateBreakBeforeMask(Vector<int> totalMask, Vector<int> fromMask) => CreateBreakBeforeMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforeMask_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateBreakBeforeMask128(Vector128<int> totalMask, Vector128<int> fromMask);

		public static Vector<long> CreateBreakBeforeMask(Vector<long> totalMask, Vector<long> fromMask) => CreateBreakBeforeMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforeMask_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateBreakBeforeMask128(Vector128<long> totalMask, Vector128<long> fromMask);

		public static Vector<sbyte> CreateBreakBeforeMask(Vector<sbyte> totalMask, Vector<sbyte> fromMask) => CreateBreakBeforeMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforeMask_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateBreakBeforeMask128(Vector128<sbyte> totalMask, Vector128<sbyte> fromMask);

		public static Vector<short> CreateBreakBeforeMask(Vector<short> totalMask, Vector<short> fromMask) => CreateBreakBeforeMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforeMask_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateBreakBeforeMask128(Vector128<short> totalMask, Vector128<short> fromMask);

		public static Vector<uint> CreateBreakBeforeMask(Vector<uint> totalMask, Vector<uint> fromMask) => CreateBreakBeforeMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforeMask_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateBreakBeforeMask128(Vector128<uint> totalMask, Vector128<uint> fromMask);

		public static Vector<ulong> CreateBreakBeforeMask(Vector<ulong> totalMask, Vector<ulong> fromMask) => CreateBreakBeforeMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforeMask_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateBreakBeforeMask128(Vector128<ulong> totalMask, Vector128<ulong> fromMask);

		public static Vector<ushort> CreateBreakBeforeMask(Vector<ushort> totalMask, Vector<ushort> fromMask) => CreateBreakBeforeMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforeMask_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateBreakBeforeMask128(Vector128<ushort> totalMask, Vector128<ushort> fromMask);

		public static Vector<byte> CreateBreakBeforePropagateMask(Vector<byte> mask, Vector<byte> left, Vector<byte> right) => CreateBreakBeforePropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforePropagateMask_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateBreakBeforePropagateMask128(Vector128<byte> mask, Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> CreateBreakBeforePropagateMask(Vector<double> mask, Vector<double> left, Vector<double> right) => CreateBreakBeforePropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforePropagateMask_f64_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateBreakBeforePropagateMask128(Vector128<double> mask, Vector128<double> left, Vector128<double> right);

		public static Vector<float> CreateBreakBeforePropagateMask(Vector<float> mask, Vector<float> left, Vector<float> right) => CreateBreakBeforePropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforePropagateMask_f32_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateBreakBeforePropagateMask128(Vector128<float> mask, Vector128<float> left, Vector128<float> right);

		public static Vector<int> CreateBreakBeforePropagateMask(Vector<int> mask, Vector<int> left, Vector<int> right) => CreateBreakBeforePropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforePropagateMask_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateBreakBeforePropagateMask128(Vector128<int> mask, Vector128<int> left, Vector128<int> right);

		public static Vector<long> CreateBreakBeforePropagateMask(Vector<long> mask, Vector<long> left, Vector<long> right) => CreateBreakBeforePropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforePropagateMask_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateBreakBeforePropagateMask128(Vector128<long> mask, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> CreateBreakBeforePropagateMask(Vector<sbyte> mask, Vector<sbyte> left, Vector<sbyte> right) => CreateBreakBeforePropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforePropagateMask_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateBreakBeforePropagateMask128(Vector128<sbyte> mask, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> CreateBreakBeforePropagateMask(Vector<short> mask, Vector<short> left, Vector<short> right) => CreateBreakBeforePropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforePropagateMask_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateBreakBeforePropagateMask128(Vector128<short> mask, Vector128<short> left, Vector128<short> right);

		public static Vector<uint> CreateBreakBeforePropagateMask(Vector<uint> mask, Vector<uint> left, Vector<uint> right) => CreateBreakBeforePropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforePropagateMask_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateBreakBeforePropagateMask128(Vector128<uint> mask, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> CreateBreakBeforePropagateMask(Vector<ulong> mask, Vector<ulong> left, Vector<ulong> right) => CreateBreakBeforePropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforePropagateMask_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateBreakBeforePropagateMask128(Vector128<ulong> mask, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> CreateBreakBeforePropagateMask(Vector<ushort> mask, Vector<ushort> left, Vector<ushort> right) => CreateBreakBeforePropagateMask128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakBeforePropagateMask_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateBreakBeforePropagateMask128(Vector128<ushort> mask, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> CreateBreakPropagateMask(Vector<byte> totalMask, Vector<byte> fromMask) => CreateBreakPropagateMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakPropagateMask_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateBreakPropagateMask128(Vector128<byte> totalMask, Vector128<byte> fromMask);

		public static Vector<double> CreateBreakPropagateMask(Vector<double> totalMask, Vector<double> fromMask) => CreateBreakPropagateMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakPropagateMask_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateBreakPropagateMask128(Vector128<double> totalMask, Vector128<double> fromMask);

		public static Vector<float> CreateBreakPropagateMask(Vector<float> totalMask, Vector<float> fromMask) => CreateBreakPropagateMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakPropagateMask_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateBreakPropagateMask128(Vector128<float> totalMask, Vector128<float> fromMask);

		public static Vector<int> CreateBreakPropagateMask(Vector<int> totalMask, Vector<int> fromMask) => CreateBreakPropagateMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakPropagateMask_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateBreakPropagateMask128(Vector128<int> totalMask, Vector128<int> fromMask);

		public static Vector<long> CreateBreakPropagateMask(Vector<long> totalMask, Vector<long> fromMask) => CreateBreakPropagateMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakPropagateMask_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateBreakPropagateMask128(Vector128<long> totalMask, Vector128<long> fromMask);

		public static Vector<sbyte> CreateBreakPropagateMask(Vector<sbyte> totalMask, Vector<sbyte> fromMask) => CreateBreakPropagateMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakPropagateMask_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateBreakPropagateMask128(Vector128<sbyte> totalMask, Vector128<sbyte> fromMask);

		public static Vector<short> CreateBreakPropagateMask(Vector<short> totalMask, Vector<short> fromMask) => CreateBreakPropagateMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakPropagateMask_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateBreakPropagateMask128(Vector128<short> totalMask, Vector128<short> fromMask);

		public static Vector<uint> CreateBreakPropagateMask(Vector<uint> totalMask, Vector<uint> fromMask) => CreateBreakPropagateMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakPropagateMask_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateBreakPropagateMask128(Vector128<uint> totalMask, Vector128<uint> fromMask);

		public static Vector<ulong> CreateBreakPropagateMask(Vector<ulong> totalMask, Vector<ulong> fromMask) => CreateBreakPropagateMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakPropagateMask_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateBreakPropagateMask128(Vector128<ulong> totalMask, Vector128<ulong> fromMask);

		public static Vector<ushort> CreateBreakPropagateMask(Vector<ushort> totalMask, Vector<ushort> fromMask) => CreateBreakPropagateMask128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateBreakPropagateMask_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateBreakPropagateMask128(Vector128<ushort> totalMask, Vector128<ushort> fromMask);

		public static Vector<byte> CreateMaskForFirstActiveElement(Vector<byte> totalMask, Vector<byte> fromMask) => CreateMaskForFirstActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForFirstActiveElement_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateMaskForFirstActiveElement128(Vector128<byte> totalMask, Vector128<byte> fromMask);

		public static Vector<double> CreateMaskForFirstActiveElement(Vector<double> totalMask, Vector<double> fromMask) => CreateMaskForFirstActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForFirstActiveElement_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> CreateMaskForFirstActiveElement128(Vector128<double> totalMask, Vector128<double> fromMask);

		public static Vector<float> CreateMaskForFirstActiveElement(Vector<float> totalMask, Vector<float> fromMask) => CreateMaskForFirstActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForFirstActiveElement_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> CreateMaskForFirstActiveElement128(Vector128<float> totalMask, Vector128<float> fromMask);

		public static Vector<int> CreateMaskForFirstActiveElement(Vector<int> totalMask, Vector<int> fromMask) => CreateMaskForFirstActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForFirstActiveElement_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> CreateMaskForFirstActiveElement128(Vector128<int> totalMask, Vector128<int> fromMask);

		public static Vector<long> CreateMaskForFirstActiveElement(Vector<long> totalMask, Vector<long> fromMask) => CreateMaskForFirstActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForFirstActiveElement_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> CreateMaskForFirstActiveElement128(Vector128<long> totalMask, Vector128<long> fromMask);

		public static Vector<sbyte> CreateMaskForFirstActiveElement(Vector<sbyte> totalMask, Vector<sbyte> fromMask) => CreateMaskForFirstActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForFirstActiveElement_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> CreateMaskForFirstActiveElement128(Vector128<sbyte> totalMask, Vector128<sbyte> fromMask);

		public static Vector<short> CreateMaskForFirstActiveElement(Vector<short> totalMask, Vector<short> fromMask) => CreateMaskForFirstActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForFirstActiveElement_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> CreateMaskForFirstActiveElement128(Vector128<short> totalMask, Vector128<short> fromMask);

		public static Vector<uint> CreateMaskForFirstActiveElement(Vector<uint> totalMask, Vector<uint> fromMask) => CreateMaskForFirstActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForFirstActiveElement_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateMaskForFirstActiveElement128(Vector128<uint> totalMask, Vector128<uint> fromMask);

		public static Vector<ulong> CreateMaskForFirstActiveElement(Vector<ulong> totalMask, Vector<ulong> fromMask) => CreateMaskForFirstActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForFirstActiveElement_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateMaskForFirstActiveElement128(Vector128<ulong> totalMask, Vector128<ulong> fromMask);

		public static Vector<ushort> CreateMaskForFirstActiveElement(Vector<ushort> totalMask, Vector<ushort> fromMask) => CreateMaskForFirstActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForFirstActiveElement_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateMaskForFirstActiveElement128(Vector128<ushort> totalMask, Vector128<ushort> fromMask);

		public static Vector<byte> CreateMaskForNextActiveElement(Vector<byte> totalMask, Vector<byte> fromMask) => CreateMaskForNextActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForNextActiveElement_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> CreateMaskForNextActiveElement128(Vector128<byte> totalMask, Vector128<byte> fromMask);

		public static Vector<uint> CreateMaskForNextActiveElement(Vector<uint> totalMask, Vector<uint> fromMask) => CreateMaskForNextActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForNextActiveElement_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> CreateMaskForNextActiveElement128(Vector128<uint> totalMask, Vector128<uint> fromMask);

		public static Vector<ulong> CreateMaskForNextActiveElement(Vector<ulong> totalMask, Vector<ulong> fromMask) => CreateMaskForNextActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForNextActiveElement_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> CreateMaskForNextActiveElement128(Vector128<ulong> totalMask, Vector128<ulong> fromMask);

		public static Vector<ushort> CreateMaskForNextActiveElement(Vector<ushort> totalMask, Vector<ushort> fromMask) => CreateMaskForNextActiveElement128(totalMask.AsVector128(), fromMask.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_CreateMaskForNextActiveElement_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> CreateMaskForNextActiveElement128(Vector128<ushort> totalMask, Vector128<ushort> fromMask);

		public static Vector<int> DotProduct(Vector<int> addend, Vector<sbyte> left, Vector<sbyte> right) => DotProduct128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_DotProduct_s32_s8_s8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> DotProduct128(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<long> DotProduct(Vector<long> addend, Vector<short> left, Vector<short> right) => DotProduct128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_DotProduct_s64_s16_s16_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> DotProduct128(Vector128<long> addend, Vector128<short> left, Vector128<short> right);

		public static Vector<uint> DotProduct(Vector<uint> addend, Vector<byte> left, Vector<byte> right) => DotProduct128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_DotProduct_u32_u8_u8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> DotProduct128(Vector128<uint> addend, Vector128<byte> left, Vector128<byte> right);

		public static Vector<ulong> DotProduct(Vector<ulong> addend, Vector<ushort> left, Vector<ushort> right) => DotProduct128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_DotProduct_u64_u16_u16_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> DotProduct128(Vector128<ulong> addend, Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<int> DotProductBySelectedScalar(Vector<int> addend, Vector<sbyte> left, Vector<sbyte> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return DotProductBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DotProductBySelectedScalar_s32_s8_s8_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> DotProductBySelectedScalar128(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right, int rightIndex);

		public static Vector<long> DotProductBySelectedScalar(Vector<long> addend, Vector<short> left, Vector<short> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return DotProductBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DotProductBySelectedScalar_s64_s16_s16_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> DotProductBySelectedScalar128(Vector128<long> addend, Vector128<short> left, Vector128<short> right, int rightIndex);

		public static Vector<uint> DotProductBySelectedScalar(Vector<uint> addend, Vector<byte> left, Vector<byte> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return DotProductBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DotProductBySelectedScalar_u32_u8_u8_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> DotProductBySelectedScalar128(Vector128<uint> addend, Vector128<byte> left, Vector128<byte> right, int rightIndex);

		public static Vector<ulong> DotProductBySelectedScalar(Vector<ulong> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return DotProductBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DotProductBySelectedScalar_u64_u16_u16_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> DotProductBySelectedScalar128(Vector128<ulong> addend, Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		public static Vector<byte> DuplicateSelectedScalarToVector(Vector<byte> data, [ConstantExpected(Min = (byte)(0), Max = (byte)(63))] byte index)
		{
			if (index > 63) throw new ArgumentOutOfRangeException(nameof(index));
			return DuplicateSelectedScalarToVector128(data.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DuplicateSelectedScalarToVector_u8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> DuplicateSelectedScalarToVector128(Vector128<byte> data, byte index);

		public static Vector<double> DuplicateSelectedScalarToVector(Vector<double> data, [ConstantExpected(Min = (byte)(0), Max = (byte)(7))] byte index)
		{
			if (index > 7) throw new ArgumentOutOfRangeException(nameof(index));
			return DuplicateSelectedScalarToVector128(data.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DuplicateSelectedScalarToVector_f64_nu8_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> DuplicateSelectedScalarToVector128(Vector128<double> data, byte index);

		public static Vector<float> DuplicateSelectedScalarToVector(Vector<float> data, [ConstantExpected(Min = (byte)(0), Max = (byte)(15))] byte index)
		{
			if (index > 15) throw new ArgumentOutOfRangeException(nameof(index));
			return DuplicateSelectedScalarToVector128(data.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DuplicateSelectedScalarToVector_f32_nu8_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> DuplicateSelectedScalarToVector128(Vector128<float> data, byte index);

		public static Vector<int> DuplicateSelectedScalarToVector(Vector<int> data, [ConstantExpected(Min = (byte)(0), Max = (byte)(15))] byte index)
		{
			if (index > 15) throw new ArgumentOutOfRangeException(nameof(index));
			return DuplicateSelectedScalarToVector128(data.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DuplicateSelectedScalarToVector_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> DuplicateSelectedScalarToVector128(Vector128<int> data, byte index);

		public static Vector<long> DuplicateSelectedScalarToVector(Vector<long> data, [ConstantExpected(Min = (byte)(0), Max = (byte)(7))] byte index)
		{
			if (index > 7) throw new ArgumentOutOfRangeException(nameof(index));
			return DuplicateSelectedScalarToVector128(data.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DuplicateSelectedScalarToVector_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> DuplicateSelectedScalarToVector128(Vector128<long> data, byte index);

		public static Vector<sbyte> DuplicateSelectedScalarToVector(Vector<sbyte> data, [ConstantExpected(Min = (byte)(0), Max = (byte)(63))] byte index)
		{
			if (index > 63) throw new ArgumentOutOfRangeException(nameof(index));
			return DuplicateSelectedScalarToVector128(data.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DuplicateSelectedScalarToVector_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> DuplicateSelectedScalarToVector128(Vector128<sbyte> data, byte index);

		public static Vector<short> DuplicateSelectedScalarToVector(Vector<short> data, [ConstantExpected(Min = (byte)(0), Max = (byte)(31))] byte index)
		{
			if (index > 31) throw new ArgumentOutOfRangeException(nameof(index));
			return DuplicateSelectedScalarToVector128(data.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DuplicateSelectedScalarToVector_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> DuplicateSelectedScalarToVector128(Vector128<short> data, byte index);

		public static Vector<uint> DuplicateSelectedScalarToVector(Vector<uint> data, [ConstantExpected(Min = (byte)(0), Max = (byte)(15))] byte index)
		{
			if (index > 15) throw new ArgumentOutOfRangeException(nameof(index));
			return DuplicateSelectedScalarToVector128(data.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DuplicateSelectedScalarToVector_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> DuplicateSelectedScalarToVector128(Vector128<uint> data, byte index);

		public static Vector<ulong> DuplicateSelectedScalarToVector(Vector<ulong> data, [ConstantExpected(Min = (byte)(0), Max = (byte)(7))] byte index)
		{
			if (index > 7) throw new ArgumentOutOfRangeException(nameof(index));
			return DuplicateSelectedScalarToVector128(data.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DuplicateSelectedScalarToVector_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> DuplicateSelectedScalarToVector128(Vector128<ulong> data, byte index);

		public static Vector<ushort> DuplicateSelectedScalarToVector(Vector<ushort> data, [ConstantExpected(Min = (byte)(0), Max = (byte)(31))] byte index)
		{
			if (index > 31) throw new ArgumentOutOfRangeException(nameof(index));
			return DuplicateSelectedScalarToVector128(data.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_DuplicateSelectedScalarToVector_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> DuplicateSelectedScalarToVector128(Vector128<ushort> data, byte index);

		public static Vector<byte> ExtractAfterLastActiveElement(Vector<byte> mask, Vector<byte> data) => ExtractAfterLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElement_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ExtractAfterLastActiveElement128(Vector128<byte> mask, Vector128<byte> data);

		public static Vector<double> ExtractAfterLastActiveElement(Vector<double> mask, Vector<double> data) => ExtractAfterLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElement_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ExtractAfterLastActiveElement128(Vector128<double> mask, Vector128<double> data);

		public static Vector<float> ExtractAfterLastActiveElement(Vector<float> mask, Vector<float> data) => ExtractAfterLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElement_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ExtractAfterLastActiveElement128(Vector128<float> mask, Vector128<float> data);

		public static Vector<int> ExtractAfterLastActiveElement(Vector<int> mask, Vector<int> data) => ExtractAfterLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElement_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ExtractAfterLastActiveElement128(Vector128<int> mask, Vector128<int> data);

		public static Vector<long> ExtractAfterLastActiveElement(Vector<long> mask, Vector<long> data) => ExtractAfterLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElement_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ExtractAfterLastActiveElement128(Vector128<long> mask, Vector128<long> data);

		public static Vector<sbyte> ExtractAfterLastActiveElement(Vector<sbyte> mask, Vector<sbyte> data) => ExtractAfterLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElement_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ExtractAfterLastActiveElement128(Vector128<sbyte> mask, Vector128<sbyte> data);

		public static Vector<short> ExtractAfterLastActiveElement(Vector<short> mask, Vector<short> data) => ExtractAfterLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElement_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ExtractAfterLastActiveElement128(Vector128<short> mask, Vector128<short> data);

		public static Vector<uint> ExtractAfterLastActiveElement(Vector<uint> mask, Vector<uint> data) => ExtractAfterLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElement_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ExtractAfterLastActiveElement128(Vector128<uint> mask, Vector128<uint> data);

		public static Vector<ulong> ExtractAfterLastActiveElement(Vector<ulong> mask, Vector<ulong> data) => ExtractAfterLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElement_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ExtractAfterLastActiveElement128(Vector128<ulong> mask, Vector128<ulong> data);

		public static Vector<ushort> ExtractAfterLastActiveElement(Vector<ushort> mask, Vector<ushort> data) => ExtractAfterLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElement_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ExtractAfterLastActiveElement128(Vector128<ushort> mask, Vector128<ushort> data);

		public static byte ExtractAfterLastActiveElementScalar(Vector<byte> mask, Vector<byte> data) => ExtractAfterLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElementScalar_u8_u8_rnu8", Header = "il2x_simd.h")]
		private static extern byte ExtractAfterLastActiveElementScalar128(Vector128<byte> mask, Vector128<byte> data);

		public static double ExtractAfterLastActiveElementScalar(Vector<double> mask, Vector<double> data) => ExtractAfterLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElementScalar_f64_f64_rnf64", Header = "il2x_simd.h")]
		private static extern double ExtractAfterLastActiveElementScalar128(Vector128<double> mask, Vector128<double> data);

		public static float ExtractAfterLastActiveElementScalar(Vector<float> mask, Vector<float> data) => ExtractAfterLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElementScalar_f32_f32_rnf32", Header = "il2x_simd.h")]
		private static extern float ExtractAfterLastActiveElementScalar128(Vector128<float> mask, Vector128<float> data);

		public static int ExtractAfterLastActiveElementScalar(Vector<int> mask, Vector<int> data) => ExtractAfterLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElementScalar_s32_s32_rns32", Header = "il2x_simd.h")]
		private static extern int ExtractAfterLastActiveElementScalar128(Vector128<int> mask, Vector128<int> data);

		public static long ExtractAfterLastActiveElementScalar(Vector<long> mask, Vector<long> data) => ExtractAfterLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElementScalar_s64_s64_rns64", Header = "il2x_simd.h")]
		private static extern long ExtractAfterLastActiveElementScalar128(Vector128<long> mask, Vector128<long> data);

		public static sbyte ExtractAfterLastActiveElementScalar(Vector<sbyte> mask, Vector<sbyte> data) => ExtractAfterLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElementScalar_s8_s8_rns8", Header = "il2x_simd.h")]
		private static extern sbyte ExtractAfterLastActiveElementScalar128(Vector128<sbyte> mask, Vector128<sbyte> data);

		public static short ExtractAfterLastActiveElementScalar(Vector<short> mask, Vector<short> data) => ExtractAfterLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElementScalar_s16_s16_rns16", Header = "il2x_simd.h")]
		private static extern short ExtractAfterLastActiveElementScalar128(Vector128<short> mask, Vector128<short> data);

		public static uint ExtractAfterLastActiveElementScalar(Vector<uint> mask, Vector<uint> data) => ExtractAfterLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElementScalar_u32_u32_rnu32", Header = "il2x_simd.h")]
		private static extern uint ExtractAfterLastActiveElementScalar128(Vector128<uint> mask, Vector128<uint> data);

		public static ulong ExtractAfterLastActiveElementScalar(Vector<ulong> mask, Vector<ulong> data) => ExtractAfterLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElementScalar_u64_u64_rnu64", Header = "il2x_simd.h")]
		private static extern ulong ExtractAfterLastActiveElementScalar128(Vector128<ulong> mask, Vector128<ulong> data);

		public static ushort ExtractAfterLastActiveElementScalar(Vector<ushort> mask, Vector<ushort> data) => ExtractAfterLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractAfterLastActiveElementScalar_u16_u16_rnu16", Header = "il2x_simd.h")]
		private static extern ushort ExtractAfterLastActiveElementScalar128(Vector128<ushort> mask, Vector128<ushort> data);

		public static Vector<byte> ExtractLastActiveElement(Vector<byte> mask, Vector<byte> data) => ExtractLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElement_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ExtractLastActiveElement128(Vector128<byte> mask, Vector128<byte> data);

		public static Vector<double> ExtractLastActiveElement(Vector<double> mask, Vector<double> data) => ExtractLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElement_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ExtractLastActiveElement128(Vector128<double> mask, Vector128<double> data);

		public static Vector<float> ExtractLastActiveElement(Vector<float> mask, Vector<float> data) => ExtractLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElement_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ExtractLastActiveElement128(Vector128<float> mask, Vector128<float> data);

		public static Vector<int> ExtractLastActiveElement(Vector<int> mask, Vector<int> data) => ExtractLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElement_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ExtractLastActiveElement128(Vector128<int> mask, Vector128<int> data);

		public static Vector<long> ExtractLastActiveElement(Vector<long> mask, Vector<long> data) => ExtractLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElement_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ExtractLastActiveElement128(Vector128<long> mask, Vector128<long> data);

		public static Vector<sbyte> ExtractLastActiveElement(Vector<sbyte> mask, Vector<sbyte> data) => ExtractLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElement_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ExtractLastActiveElement128(Vector128<sbyte> mask, Vector128<sbyte> data);

		public static Vector<short> ExtractLastActiveElement(Vector<short> mask, Vector<short> data) => ExtractLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElement_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ExtractLastActiveElement128(Vector128<short> mask, Vector128<short> data);

		public static Vector<uint> ExtractLastActiveElement(Vector<uint> mask, Vector<uint> data) => ExtractLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElement_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ExtractLastActiveElement128(Vector128<uint> mask, Vector128<uint> data);

		public static Vector<ulong> ExtractLastActiveElement(Vector<ulong> mask, Vector<ulong> data) => ExtractLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElement_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ExtractLastActiveElement128(Vector128<ulong> mask, Vector128<ulong> data);

		public static Vector<ushort> ExtractLastActiveElement(Vector<ushort> mask, Vector<ushort> data) => ExtractLastActiveElement128(mask.AsVector128(), data.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElement_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ExtractLastActiveElement128(Vector128<ushort> mask, Vector128<ushort> data);

		public static byte ExtractLastActiveElementScalar(Vector<byte> mask, Vector<byte> data) => ExtractLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElementScalar_u8_u8_rnu8", Header = "il2x_simd.h")]
		private static extern byte ExtractLastActiveElementScalar128(Vector128<byte> mask, Vector128<byte> data);

		public static double ExtractLastActiveElementScalar(Vector<double> mask, Vector<double> data) => ExtractLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElementScalar_f64_f64_rnf64", Header = "il2x_simd.h")]
		private static extern double ExtractLastActiveElementScalar128(Vector128<double> mask, Vector128<double> data);

		public static float ExtractLastActiveElementScalar(Vector<float> mask, Vector<float> data) => ExtractLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElementScalar_f32_f32_rnf32", Header = "il2x_simd.h")]
		private static extern float ExtractLastActiveElementScalar128(Vector128<float> mask, Vector128<float> data);

		public static int ExtractLastActiveElementScalar(Vector<int> mask, Vector<int> data) => ExtractLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElementScalar_s32_s32_rns32", Header = "il2x_simd.h")]
		private static extern int ExtractLastActiveElementScalar128(Vector128<int> mask, Vector128<int> data);

		public static long ExtractLastActiveElementScalar(Vector<long> mask, Vector<long> data) => ExtractLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElementScalar_s64_s64_rns64", Header = "il2x_simd.h")]
		private static extern long ExtractLastActiveElementScalar128(Vector128<long> mask, Vector128<long> data);

		public static sbyte ExtractLastActiveElementScalar(Vector<sbyte> mask, Vector<sbyte> data) => ExtractLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElementScalar_s8_s8_rns8", Header = "il2x_simd.h")]
		private static extern sbyte ExtractLastActiveElementScalar128(Vector128<sbyte> mask, Vector128<sbyte> data);

		public static short ExtractLastActiveElementScalar(Vector<short> mask, Vector<short> data) => ExtractLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElementScalar_s16_s16_rns16", Header = "il2x_simd.h")]
		private static extern short ExtractLastActiveElementScalar128(Vector128<short> mask, Vector128<short> data);

		public static uint ExtractLastActiveElementScalar(Vector<uint> mask, Vector<uint> data) => ExtractLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElementScalar_u32_u32_rnu32", Header = "il2x_simd.h")]
		private static extern uint ExtractLastActiveElementScalar128(Vector128<uint> mask, Vector128<uint> data);

		public static ulong ExtractLastActiveElementScalar(Vector<ulong> mask, Vector<ulong> data) => ExtractLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElementScalar_u64_u64_rnu64", Header = "il2x_simd.h")]
		private static extern ulong ExtractLastActiveElementScalar128(Vector128<ulong> mask, Vector128<ulong> data);

		public static ushort ExtractLastActiveElementScalar(Vector<ushort> mask, Vector<ushort> data) => ExtractLastActiveElementScalar128(mask.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractLastActiveElementScalar_u16_u16_rnu16", Header = "il2x_simd.h")]
		private static extern ushort ExtractLastActiveElementScalar128(Vector128<ushort> mask, Vector128<ushort> data);

		public static Vector<byte> ExtractVector(Vector<byte> upper, Vector<byte> lower, [ConstantExpected] byte index)
		{
			if (index > 15) throw new ArgumentOutOfRangeException(nameof(index));
			return ExtractVector128(upper.AsVector128(), lower.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractVector_u8_u8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ExtractVector128(Vector128<byte> upper, Vector128<byte> lower, int index);

		public static Vector<double> ExtractVector(Vector<double> upper, Vector<double> lower, [ConstantExpected] byte index)
		{
			if (index > 1) throw new ArgumentOutOfRangeException(nameof(index));
			return ExtractVector128(upper.AsVector128(), lower.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractVector_f64_f64_nu8_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ExtractVector128(Vector128<double> upper, Vector128<double> lower, int index);

		public static Vector<float> ExtractVector(Vector<float> upper, Vector<float> lower, [ConstantExpected] byte index)
		{
			if (index > 3) throw new ArgumentOutOfRangeException(nameof(index));
			return ExtractVector128(upper.AsVector128(), lower.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractVector_f32_f32_nu8_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ExtractVector128(Vector128<float> upper, Vector128<float> lower, int index);

		public static Vector<int> ExtractVector(Vector<int> upper, Vector<int> lower, [ConstantExpected] byte index)
		{
			if (index > 3) throw new ArgumentOutOfRangeException(nameof(index));
			return ExtractVector128(upper.AsVector128(), lower.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractVector_s32_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ExtractVector128(Vector128<int> upper, Vector128<int> lower, int index);

		public static Vector<long> ExtractVector(Vector<long> upper, Vector<long> lower, [ConstantExpected] byte index)
		{
			if (index > 1) throw new ArgumentOutOfRangeException(nameof(index));
			return ExtractVector128(upper.AsVector128(), lower.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractVector_s64_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ExtractVector128(Vector128<long> upper, Vector128<long> lower, int index);

		public static Vector<sbyte> ExtractVector(Vector<sbyte> upper, Vector<sbyte> lower, [ConstantExpected] byte index)
		{
			if (index > 15) throw new ArgumentOutOfRangeException(nameof(index));
			return ExtractVector128(upper.AsVector128(), lower.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractVector_s8_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ExtractVector128(Vector128<sbyte> upper, Vector128<sbyte> lower, int index);

		public static Vector<short> ExtractVector(Vector<short> upper, Vector<short> lower, [ConstantExpected] byte index)
		{
			if (index > 7) throw new ArgumentOutOfRangeException(nameof(index));
			return ExtractVector128(upper.AsVector128(), lower.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractVector_s16_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ExtractVector128(Vector128<short> upper, Vector128<short> lower, int index);

		public static Vector<uint> ExtractVector(Vector<uint> upper, Vector<uint> lower, [ConstantExpected] byte index)
		{
			if (index > 3) throw new ArgumentOutOfRangeException(nameof(index));
			return ExtractVector128(upper.AsVector128(), lower.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractVector_u32_u32_nu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ExtractVector128(Vector128<uint> upper, Vector128<uint> lower, int index);

		public static Vector<ulong> ExtractVector(Vector<ulong> upper, Vector<ulong> lower, [ConstantExpected] byte index)
		{
			if (index > 1) throw new ArgumentOutOfRangeException(nameof(index));
			return ExtractVector128(upper.AsVector128(), lower.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractVector_u64_u64_nu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ExtractVector128(Vector128<ulong> upper, Vector128<ulong> lower, int index);

		public static Vector<ushort> ExtractVector(Vector<ushort> upper, Vector<ushort> lower, [ConstantExpected] byte index)
		{
			if (index > 7) throw new ArgumentOutOfRangeException(nameof(index));
			return ExtractVector128(upper.AsVector128(), lower.AsVector128(), index).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ExtractVector_u16_u16_nu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ExtractVector128(Vector128<ushort> upper, Vector128<ushort> lower, int index);

		public static Vector<float> FloatingPointExponentialAccelerator(Vector<uint> value) => FloatingPointExponentialAccelerator128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_FloatingPointExponentialAccelerator_u32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> FloatingPointExponentialAccelerator128(Vector128<uint> value);

		public static Vector<double> FloatingPointExponentialAccelerator(Vector<ulong> value) => FloatingPointExponentialAccelerator128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_FloatingPointExponentialAccelerator_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> FloatingPointExponentialAccelerator128(Vector128<ulong> value);

		public static Vector<double> FusedMultiplyAddBySelectedScalar(Vector<double> addend, Vector<double> left, Vector<double> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return FusedMultiplyAddBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_FusedMultiplyAddBySelectedScalar_f64_f64_f64_nu8_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> FusedMultiplyAddBySelectedScalar128(Vector128<double> addend, Vector128<double> left, Vector128<double> right, int rightIndex);

		public static Vector<float> FusedMultiplyAddBySelectedScalar(Vector<float> addend, Vector<float> left, Vector<float> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return FusedMultiplyAddBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_FusedMultiplyAddBySelectedScalar_f32_f32_f32_nu8_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> FusedMultiplyAddBySelectedScalar128(Vector128<float> addend, Vector128<float> left, Vector128<float> right, int rightIndex);

		public static Vector<double> FusedMultiplyAddNegated(Vector<double> addend, Vector<double> left, Vector<double> right) => FusedMultiplyAddNegated128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_FusedMultiplyAddNegated_f64_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> FusedMultiplyAddNegated128(Vector128<double> addend, Vector128<double> left, Vector128<double> right);

		public static Vector<float> FusedMultiplyAddNegated(Vector<float> addend, Vector<float> left, Vector<float> right) => FusedMultiplyAddNegated128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_FusedMultiplyAddNegated_f32_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> FusedMultiplyAddNegated128(Vector128<float> addend, Vector128<float> left, Vector128<float> right);

		public static Vector<double> FusedMultiplySubtractBySelectedScalar(Vector<double> minuend, Vector<double> left, Vector<double> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return FusedMultiplySubtractBySelectedScalar128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_FusedMultiplySubtractBySelectedScalar_f64_f64_f64_nu8_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> FusedMultiplySubtractBySelectedScalar128(Vector128<double> minuend, Vector128<double> left, Vector128<double> right, int rightIndex);

		public static Vector<float> FusedMultiplySubtractBySelectedScalar(Vector<float> minuend, Vector<float> left, Vector<float> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return FusedMultiplySubtractBySelectedScalar128(minuend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_FusedMultiplySubtractBySelectedScalar_f32_f32_f32_nu8_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> FusedMultiplySubtractBySelectedScalar128(Vector128<float> minuend, Vector128<float> left, Vector128<float> right, int rightIndex);

		public static Vector<double> FusedMultiplySubtractNegated(Vector<double> minuend, Vector<double> left, Vector<double> right) => FusedMultiplySubtractNegated128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_FusedMultiplySubtractNegated_f64_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> FusedMultiplySubtractNegated128(Vector128<double> minuend, Vector128<double> left, Vector128<double> right);

		public static Vector<float> FusedMultiplySubtractNegated(Vector<float> minuend, Vector<float> left, Vector<float> right) => FusedMultiplySubtractNegated128(minuend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_FusedMultiplySubtractNegated_f32_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> FusedMultiplySubtractNegated128(Vector128<float> minuend, Vector128<float> left, Vector128<float> right);

		public static void GatherPrefetch16Bit(Vector<short> mask, Vector<ulong> addresses, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch16Bit128(mask.AsVector128(), addresses.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch16Bit_s16_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch16Bit128(Vector128<short> mask, Vector128<ulong> addresses, int prefetchType);

		public static void GatherPrefetch16Bit(Vector<short> mask, void* address, Vector<int> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch16Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch16Bit_s16_pv_s32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch16Bit128(Vector128<short> mask, void* address, Vector128<int> indices, int prefetchType);

		public static void GatherPrefetch16Bit(Vector<short> mask, void* address, Vector<long> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch16Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch16Bit_s16_pv_s64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch16Bit128(Vector128<short> mask, void* address, Vector128<long> indices, int prefetchType);

		public static void GatherPrefetch16Bit(Vector<short> mask, void* address, Vector<uint> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch16Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch16Bit_s16_pv_u32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch16Bit128(Vector128<short> mask, void* address, Vector128<uint> indices, int prefetchType);

		public static void GatherPrefetch16Bit(Vector<short> mask, void* address, Vector<ulong> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch16Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch16Bit_s16_pv_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch16Bit128(Vector128<short> mask, void* address, Vector128<ulong> indices, int prefetchType);

		public static void GatherPrefetch16Bit(Vector<ushort> mask, Vector<ulong> addresses, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch16Bit128(mask.AsVector128(), addresses.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch16Bit_u16_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch16Bit128(Vector128<ushort> mask, Vector128<ulong> addresses, int prefetchType);

		public static void GatherPrefetch16Bit(Vector<ushort> mask, void* address, Vector<int> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch16Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch16Bit_u16_pv_s32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch16Bit128(Vector128<ushort> mask, void* address, Vector128<int> indices, int prefetchType);

		public static void GatherPrefetch16Bit(Vector<ushort> mask, void* address, Vector<long> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch16Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch16Bit_u16_pv_s64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch16Bit128(Vector128<ushort> mask, void* address, Vector128<long> indices, int prefetchType);

		public static void GatherPrefetch16Bit(Vector<ushort> mask, void* address, Vector<uint> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch16Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch16Bit_u16_pv_u32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch16Bit128(Vector128<ushort> mask, void* address, Vector128<uint> indices, int prefetchType);

		public static void GatherPrefetch16Bit(Vector<ushort> mask, void* address, Vector<ulong> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch16Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch16Bit_u16_pv_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch16Bit128(Vector128<ushort> mask, void* address, Vector128<ulong> indices, int prefetchType);

		public static void GatherPrefetch32Bit(Vector<int> mask, Vector<ulong> addresses, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch32Bit128(mask.AsVector128(), addresses.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch32Bit_s32_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch32Bit128(Vector128<int> mask, Vector128<ulong> addresses, int prefetchType);

		public static void GatherPrefetch32Bit(Vector<int> mask, void* address, Vector<int> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch32Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch32Bit_s32_pv_s32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch32Bit128(Vector128<int> mask, void* address, Vector128<int> indices, int prefetchType);

		public static void GatherPrefetch32Bit(Vector<int> mask, void* address, Vector<long> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch32Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch32Bit_s32_pv_s64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch32Bit128(Vector128<int> mask, void* address, Vector128<long> indices, int prefetchType);

		public static void GatherPrefetch32Bit(Vector<int> mask, void* address, Vector<uint> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch32Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch32Bit_s32_pv_u32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch32Bit128(Vector128<int> mask, void* address, Vector128<uint> indices, int prefetchType);

		public static void GatherPrefetch32Bit(Vector<int> mask, void* address, Vector<ulong> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch32Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch32Bit_s32_pv_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch32Bit128(Vector128<int> mask, void* address, Vector128<ulong> indices, int prefetchType);

		public static void GatherPrefetch32Bit(Vector<uint> mask, Vector<ulong> addresses, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch32Bit128(mask.AsVector128(), addresses.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch32Bit_u32_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch32Bit128(Vector128<uint> mask, Vector128<ulong> addresses, int prefetchType);

		public static void GatherPrefetch32Bit(Vector<uint> mask, void* address, Vector<int> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch32Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch32Bit_u32_pv_s32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch32Bit128(Vector128<uint> mask, void* address, Vector128<int> indices, int prefetchType);

		public static void GatherPrefetch32Bit(Vector<uint> mask, void* address, Vector<long> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch32Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch32Bit_u32_pv_s64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch32Bit128(Vector128<uint> mask, void* address, Vector128<long> indices, int prefetchType);

		public static void GatherPrefetch32Bit(Vector<uint> mask, void* address, Vector<uint> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch32Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch32Bit_u32_pv_u32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch32Bit128(Vector128<uint> mask, void* address, Vector128<uint> indices, int prefetchType);

		public static void GatherPrefetch32Bit(Vector<uint> mask, void* address, Vector<ulong> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch32Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch32Bit_u32_pv_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch32Bit128(Vector128<uint> mask, void* address, Vector128<ulong> indices, int prefetchType);

		public static void GatherPrefetch64Bit(Vector<long> mask, Vector<ulong> addresses, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch64Bit128(mask.AsVector128(), addresses.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch64Bit_s64_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch64Bit128(Vector128<long> mask, Vector128<ulong> addresses, int prefetchType);

		public static void GatherPrefetch64Bit(Vector<long> mask, void* address, Vector<int> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch64Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch64Bit_s64_pv_s32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch64Bit128(Vector128<long> mask, void* address, Vector128<int> indices, int prefetchType);

		public static void GatherPrefetch64Bit(Vector<long> mask, void* address, Vector<long> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch64Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch64Bit_s64_pv_s64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch64Bit128(Vector128<long> mask, void* address, Vector128<long> indices, int prefetchType);

		public static void GatherPrefetch64Bit(Vector<long> mask, void* address, Vector<uint> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch64Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch64Bit_s64_pv_u32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch64Bit128(Vector128<long> mask, void* address, Vector128<uint> indices, int prefetchType);

		public static void GatherPrefetch64Bit(Vector<long> mask, void* address, Vector<ulong> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch64Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch64Bit_s64_pv_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch64Bit128(Vector128<long> mask, void* address, Vector128<ulong> indices, int prefetchType);

		public static void GatherPrefetch64Bit(Vector<ulong> mask, Vector<ulong> addresses, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch64Bit128(mask.AsVector128(), addresses.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch64Bit_u64_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch64Bit128(Vector128<ulong> mask, Vector128<ulong> addresses, int prefetchType);

		public static void GatherPrefetch64Bit(Vector<ulong> mask, void* address, Vector<int> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch64Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch64Bit_u64_pv_s32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch64Bit128(Vector128<ulong> mask, void* address, Vector128<int> indices, int prefetchType);

		public static void GatherPrefetch64Bit(Vector<ulong> mask, void* address, Vector<long> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch64Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch64Bit_u64_pv_s64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch64Bit128(Vector128<ulong> mask, void* address, Vector128<long> indices, int prefetchType);

		public static void GatherPrefetch64Bit(Vector<ulong> mask, void* address, Vector<uint> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch64Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch64Bit_u64_pv_u32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch64Bit128(Vector128<ulong> mask, void* address, Vector128<uint> indices, int prefetchType);

		public static void GatherPrefetch64Bit(Vector<ulong> mask, void* address, Vector<ulong> indices, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch64Bit128(mask.AsVector128(), address, indices.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch64Bit_u64_pv_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch64Bit128(Vector128<ulong> mask, void* address, Vector128<ulong> indices, int prefetchType);

		public static void GatherPrefetch8Bit(Vector<byte> mask, Vector<ulong> addresses, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch8Bit128(mask.AsVector128(), addresses.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch8Bit_u8_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch8Bit128(Vector128<byte> mask, Vector128<ulong> addresses, int prefetchType);

		public static void GatherPrefetch8Bit(Vector<byte> mask, void* address, Vector<int> offsets, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch8Bit128(mask.AsVector128(), address, offsets.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch8Bit_u8_pv_s32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch8Bit128(Vector128<byte> mask, void* address, Vector128<int> offsets, int prefetchType);

		public static void GatherPrefetch8Bit(Vector<byte> mask, void* address, Vector<long> offsets, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch8Bit128(mask.AsVector128(), address, offsets.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch8Bit_u8_pv_s64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch8Bit128(Vector128<byte> mask, void* address, Vector128<long> offsets, int prefetchType);

		public static void GatherPrefetch8Bit(Vector<byte> mask, void* address, Vector<uint> offsets, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch8Bit128(mask.AsVector128(), address, offsets.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch8Bit_u8_pv_u32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch8Bit128(Vector128<byte> mask, void* address, Vector128<uint> offsets, int prefetchType);

		public static void GatherPrefetch8Bit(Vector<byte> mask, void* address, Vector<ulong> offsets, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch8Bit128(mask.AsVector128(), address, offsets.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch8Bit_u8_pv_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch8Bit128(Vector128<byte> mask, void* address, Vector128<ulong> offsets, int prefetchType);

		public static void GatherPrefetch8Bit(Vector<sbyte> mask, Vector<ulong> addresses, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch8Bit128(mask.AsVector128(), addresses.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch8Bit_s8_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch8Bit128(Vector128<sbyte> mask, Vector128<ulong> addresses, int prefetchType);

		public static void GatherPrefetch8Bit(Vector<sbyte> mask, void* address, Vector<int> offsets, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch8Bit128(mask.AsVector128(), address, offsets.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch8Bit_s8_pv_s32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch8Bit128(Vector128<sbyte> mask, void* address, Vector128<int> offsets, int prefetchType);

		public static void GatherPrefetch8Bit(Vector<sbyte> mask, void* address, Vector<long> offsets, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch8Bit128(mask.AsVector128(), address, offsets.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch8Bit_s8_pv_s64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch8Bit128(Vector128<sbyte> mask, void* address, Vector128<long> offsets, int prefetchType);

		public static void GatherPrefetch8Bit(Vector<sbyte> mask, void* address, Vector<uint> offsets, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch8Bit128(mask.AsVector128(), address, offsets.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch8Bit_s8_pv_u32_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch8Bit128(Vector128<sbyte> mask, void* address, Vector128<uint> offsets, int prefetchType);

		public static void GatherPrefetch8Bit(Vector<sbyte> mask, void* address, Vector<ulong> offsets, [ConstantExpected] SvePrefetchType prefetchType) => GatherPrefetch8Bit128(mask.AsVector128(), address, offsets.AsVector128(), (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherPrefetch8Bit_s8_pv_u64_i_rv", Header = "il2x_simd.h")]
		private static extern void GatherPrefetch8Bit128(Vector128<sbyte> mask, void* address, Vector128<ulong> offsets, int prefetchType);

		public static Vector<double> GatherVector(Vector<double> mask, Vector<ulong> addresses) => GatherVector128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_f64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVector128(Vector128<double> mask, Vector128<ulong> addresses);

		public static Vector<double> GatherVector(Vector<double> mask, double* address, Vector<long> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_f64_pf64_s64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVector128(Vector128<double> mask, double* address, Vector128<long> indices);

		public static Vector<double> GatherVector(Vector<double> mask, double* address, Vector<ulong> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_f64_pf64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVector128(Vector128<double> mask, double* address, Vector128<ulong> indices);

		public static Vector<float> GatherVector(Vector<float> mask, float* address, Vector<int> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_f32_pf32_s32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> GatherVector128(Vector128<float> mask, float* address, Vector128<int> indices);

		public static Vector<float> GatherVector(Vector<float> mask, float* address, Vector<uint> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_f32_pf32_u32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> GatherVector128(Vector128<float> mask, float* address, Vector128<uint> indices);

		public static Vector<int> GatherVector(Vector<int> mask, int* address, Vector<int> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_s32_ps32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVector128(Vector128<int> mask, int* address, Vector128<int> indices);

		public static Vector<int> GatherVector(Vector<int> mask, int* address, Vector<uint> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_s32_ps32_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVector128(Vector128<int> mask, int* address, Vector128<uint> indices);

		public static Vector<long> GatherVector(Vector<long> mask, Vector<ulong> addresses) => GatherVector128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVector128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVector(Vector<long> mask, long* address, Vector<long> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_s64_ps64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVector128(Vector128<long> mask, long* address, Vector128<long> indices);

		public static Vector<long> GatherVector(Vector<long> mask, long* address, Vector<ulong> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_s64_ps64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVector128(Vector128<long> mask, long* address, Vector128<ulong> indices);

		public static Vector<uint> GatherVector(Vector<uint> mask, uint* address, Vector<int> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_u32_pu32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVector128(Vector128<uint> mask, uint* address, Vector128<int> indices);

		public static Vector<uint> GatherVector(Vector<uint> mask, uint* address, Vector<uint> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_u32_pu32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVector128(Vector128<uint> mask, uint* address, Vector128<uint> indices);

		public static Vector<ulong> GatherVector(Vector<ulong> mask, Vector<ulong> addresses) => GatherVector128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVector128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVector(Vector<ulong> mask, ulong* address, Vector<long> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_u64_pu64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVector128(Vector128<ulong> mask, ulong* address, Vector128<long> indices);

		public static Vector<ulong> GatherVector(Vector<ulong> mask, ulong* address, Vector<ulong> indices) => GatherVector128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVector_u64_pu64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVector128(Vector128<ulong> mask, ulong* address, Vector128<ulong> indices);

		public static Vector<int> GatherVectorByteZeroExtend(Vector<int> mask, byte* address, Vector<int> indices) => GatherVectorByteZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtend_s32_pu8_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorByteZeroExtend128(Vector128<int> mask, byte* address, Vector128<int> indices);

		public static Vector<int> GatherVectorByteZeroExtend(Vector<int> mask, byte* address, Vector<uint> indices) => GatherVectorByteZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtend_s32_pu8_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorByteZeroExtend128(Vector128<int> mask, byte* address, Vector128<uint> indices);

		public static Vector<long> GatherVectorByteZeroExtend(Vector<long> mask, Vector<ulong> addresses) => GatherVectorByteZeroExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtend_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorByteZeroExtend128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorByteZeroExtend(Vector<long> mask, byte* address, Vector<long> indices) => GatherVectorByteZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtend_s64_pu8_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorByteZeroExtend128(Vector128<long> mask, byte* address, Vector128<long> indices);

		public static Vector<long> GatherVectorByteZeroExtend(Vector<long> mask, byte* address, Vector<ulong> indices) => GatherVectorByteZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtend_s64_pu8_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorByteZeroExtend128(Vector128<long> mask, byte* address, Vector128<ulong> indices);

		public static Vector<uint> GatherVectorByteZeroExtend(Vector<uint> mask, byte* address, Vector<int> indices) => GatherVectorByteZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtend_u32_pu8_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorByteZeroExtend128(Vector128<uint> mask, byte* address, Vector128<int> indices);

		public static Vector<uint> GatherVectorByteZeroExtend(Vector<uint> mask, byte* address, Vector<uint> indices) => GatherVectorByteZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtend_u32_pu8_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorByteZeroExtend128(Vector128<uint> mask, byte* address, Vector128<uint> indices);

		public static Vector<ulong> GatherVectorByteZeroExtend(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorByteZeroExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtend_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorByteZeroExtend128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorByteZeroExtend(Vector<ulong> mask, byte* address, Vector<long> indices) => GatherVectorByteZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtend_u64_pu8_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorByteZeroExtend128(Vector128<ulong> mask, byte* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorByteZeroExtend(Vector<ulong> mask, byte* address, Vector<ulong> indices) => GatherVectorByteZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtend_u64_pu8_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorByteZeroExtend128(Vector128<ulong> mask, byte* address, Vector128<ulong> indices);

		public static Vector<int> GatherVectorByteZeroExtendFirstFaulting(Vector<int> mask, byte* address, Vector<int> offsets) => GatherVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtendFirstFaulting_s32_pu8_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorByteZeroExtendFirstFaulting128(Vector128<int> mask, byte* address, Vector128<int> offsets);

		public static Vector<int> GatherVectorByteZeroExtendFirstFaulting(Vector<int> mask, byte* address, Vector<uint> offsets) => GatherVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtendFirstFaulting_s32_pu8_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorByteZeroExtendFirstFaulting128(Vector128<int> mask, byte* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorByteZeroExtendFirstFaulting(Vector<long> mask, Vector<ulong> addresses) => GatherVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtendFirstFaulting_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorByteZeroExtendFirstFaulting128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorByteZeroExtendFirstFaulting(Vector<long> mask, byte* address, Vector<long> offsets) => GatherVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtendFirstFaulting_s64_pu8_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorByteZeroExtendFirstFaulting128(Vector128<long> mask, byte* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorByteZeroExtendFirstFaulting(Vector<long> mask, byte* address, Vector<ulong> offsets) => GatherVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtendFirstFaulting_s64_pu8_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorByteZeroExtendFirstFaulting128(Vector128<long> mask, byte* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorByteZeroExtendFirstFaulting(Vector<uint> mask, byte* address, Vector<int> offsets) => GatherVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtendFirstFaulting_u32_pu8_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorByteZeroExtendFirstFaulting128(Vector128<uint> mask, byte* address, Vector128<int> offsets);

		public static Vector<uint> GatherVectorByteZeroExtendFirstFaulting(Vector<uint> mask, byte* address, Vector<uint> offsets) => GatherVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtendFirstFaulting_u32_pu8_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorByteZeroExtendFirstFaulting128(Vector128<uint> mask, byte* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorByteZeroExtendFirstFaulting(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtendFirstFaulting_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorByteZeroExtendFirstFaulting128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorByteZeroExtendFirstFaulting(Vector<ulong> mask, byte* address, Vector<long> offsets) => GatherVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtendFirstFaulting_u64_pu8_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorByteZeroExtendFirstFaulting128(Vector128<ulong> mask, byte* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorByteZeroExtendFirstFaulting(Vector<ulong> mask, byte* address, Vector<ulong> offsets) => GatherVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorByteZeroExtendFirstFaulting_u64_pu8_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorByteZeroExtendFirstFaulting128(Vector128<ulong> mask, byte* address, Vector128<ulong> offsets);

		public static Vector<double> GatherVectorFirstFaulting(Vector<double> mask, Vector<ulong> addresses) => GatherVectorFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_f64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorFirstFaulting128(Vector128<double> mask, Vector128<ulong> addresses);

		public static Vector<double> GatherVectorFirstFaulting(Vector<double> mask, double* address, Vector<long> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_f64_pf64_s64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorFirstFaulting128(Vector128<double> mask, double* address, Vector128<long> indices);

		public static Vector<double> GatherVectorFirstFaulting(Vector<double> mask, double* address, Vector<ulong> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_f64_pf64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorFirstFaulting128(Vector128<double> mask, double* address, Vector128<ulong> indices);

		public static Vector<float> GatherVectorFirstFaulting(Vector<float> mask, float* address, Vector<int> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_f32_pf32_s32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> GatherVectorFirstFaulting128(Vector128<float> mask, float* address, Vector128<int> indices);

		public static Vector<float> GatherVectorFirstFaulting(Vector<float> mask, float* address, Vector<uint> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_f32_pf32_u32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> GatherVectorFirstFaulting128(Vector128<float> mask, float* address, Vector128<uint> indices);

		public static Vector<int> GatherVectorFirstFaulting(Vector<int> mask, int* address, Vector<int> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_s32_ps32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorFirstFaulting128(Vector128<int> mask, int* address, Vector128<int> indices);

		public static Vector<int> GatherVectorFirstFaulting(Vector<int> mask, int* address, Vector<uint> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_s32_ps32_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorFirstFaulting128(Vector128<int> mask, int* address, Vector128<uint> indices);

		public static Vector<long> GatherVectorFirstFaulting(Vector<long> mask, Vector<ulong> addresses) => GatherVectorFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorFirstFaulting128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorFirstFaulting(Vector<long> mask, long* address, Vector<long> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_s64_ps64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorFirstFaulting128(Vector128<long> mask, long* address, Vector128<long> indices);

		public static Vector<long> GatherVectorFirstFaulting(Vector<long> mask, long* address, Vector<ulong> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_s64_ps64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorFirstFaulting128(Vector128<long> mask, long* address, Vector128<ulong> indices);

		public static Vector<uint> GatherVectorFirstFaulting(Vector<uint> mask, uint* address, Vector<int> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_u32_pu32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorFirstFaulting128(Vector128<uint> mask, uint* address, Vector128<int> indices);

		public static Vector<uint> GatherVectorFirstFaulting(Vector<uint> mask, uint* address, Vector<uint> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_u32_pu32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorFirstFaulting128(Vector128<uint> mask, uint* address, Vector128<uint> indices);

		public static Vector<ulong> GatherVectorFirstFaulting(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorFirstFaulting128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorFirstFaulting(Vector<ulong> mask, ulong* address, Vector<long> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_u64_pu64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorFirstFaulting128(Vector128<ulong> mask, ulong* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorFirstFaulting(Vector<ulong> mask, ulong* address, Vector<ulong> indices) => GatherVectorFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorFirstFaulting_u64_pu64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorFirstFaulting128(Vector128<ulong> mask, ulong* address, Vector128<ulong> indices);

		public static Vector<int> GatherVectorInt16SignExtend(Vector<int> mask, short* address, Vector<int> indices) => GatherVectorInt16SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtend_s32_ps16_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorInt16SignExtend128(Vector128<int> mask, short* address, Vector128<int> indices);

		public static Vector<int> GatherVectorInt16SignExtend(Vector<int> mask, short* address, Vector<uint> indices) => GatherVectorInt16SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtend_s32_ps16_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorInt16SignExtend128(Vector128<int> mask, short* address, Vector128<uint> indices);

		public static Vector<long> GatherVectorInt16SignExtend(Vector<long> mask, Vector<ulong> addresses) => GatherVectorInt16SignExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtend_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16SignExtend128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorInt16SignExtend(Vector<long> mask, short* address, Vector<long> indices) => GatherVectorInt16SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtend_s64_ps16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16SignExtend128(Vector128<long> mask, short* address, Vector128<long> indices);

		public static Vector<long> GatherVectorInt16SignExtend(Vector<long> mask, short* address, Vector<ulong> indices) => GatherVectorInt16SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtend_s64_ps16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16SignExtend128(Vector128<long> mask, short* address, Vector128<ulong> indices);

		public static Vector<uint> GatherVectorInt16SignExtend(Vector<uint> mask, short* address, Vector<int> indices) => GatherVectorInt16SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtend_u32_ps16_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorInt16SignExtend128(Vector128<uint> mask, short* address, Vector128<int> indices);

		public static Vector<uint> GatherVectorInt16SignExtend(Vector<uint> mask, short* address, Vector<uint> indices) => GatherVectorInt16SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtend_u32_ps16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorInt16SignExtend128(Vector128<uint> mask, short* address, Vector128<uint> indices);

		public static Vector<ulong> GatherVectorInt16SignExtend(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorInt16SignExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtend_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16SignExtend128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorInt16SignExtend(Vector<ulong> mask, short* address, Vector<long> indices) => GatherVectorInt16SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtend_u64_ps16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16SignExtend128(Vector128<ulong> mask, short* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorInt16SignExtend(Vector<ulong> mask, short* address, Vector<ulong> indices) => GatherVectorInt16SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtend_u64_ps16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16SignExtend128(Vector128<ulong> mask, short* address, Vector128<ulong> indices);

		public static Vector<int> GatherVectorInt16SignExtendFirstFaulting(Vector<int> mask, short* address, Vector<int> indices) => GatherVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtendFirstFaulting_s32_ps16_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorInt16SignExtendFirstFaulting128(Vector128<int> mask, short* address, Vector128<int> indices);

		public static Vector<int> GatherVectorInt16SignExtendFirstFaulting(Vector<int> mask, short* address, Vector<uint> indices) => GatherVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtendFirstFaulting_s32_ps16_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorInt16SignExtendFirstFaulting128(Vector128<int> mask, short* address, Vector128<uint> indices);

		public static Vector<long> GatherVectorInt16SignExtendFirstFaulting(Vector<long> mask, Vector<ulong> addresses) => GatherVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtendFirstFaulting_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16SignExtendFirstFaulting128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorInt16SignExtendFirstFaulting(Vector<long> mask, short* address, Vector<long> indices) => GatherVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtendFirstFaulting_s64_ps16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16SignExtendFirstFaulting128(Vector128<long> mask, short* address, Vector128<long> indices);

		public static Vector<long> GatherVectorInt16SignExtendFirstFaulting(Vector<long> mask, short* address, Vector<ulong> indices) => GatherVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtendFirstFaulting_s64_ps16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16SignExtendFirstFaulting128(Vector128<long> mask, short* address, Vector128<ulong> indices);

		public static Vector<uint> GatherVectorInt16SignExtendFirstFaulting(Vector<uint> mask, short* address, Vector<int> indices) => GatherVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtendFirstFaulting_u32_ps16_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorInt16SignExtendFirstFaulting128(Vector128<uint> mask, short* address, Vector128<int> indices);

		public static Vector<uint> GatherVectorInt16SignExtendFirstFaulting(Vector<uint> mask, short* address, Vector<uint> indices) => GatherVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtendFirstFaulting_u32_ps16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorInt16SignExtendFirstFaulting128(Vector128<uint> mask, short* address, Vector128<uint> indices);

		public static Vector<ulong> GatherVectorInt16SignExtendFirstFaulting(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtendFirstFaulting_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16SignExtendFirstFaulting128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorInt16SignExtendFirstFaulting(Vector<ulong> mask, short* address, Vector<long> indices) => GatherVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtendFirstFaulting_u64_ps16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16SignExtendFirstFaulting128(Vector128<ulong> mask, short* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorInt16SignExtendFirstFaulting(Vector<ulong> mask, short* address, Vector<ulong> indices) => GatherVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16SignExtendFirstFaulting_u64_ps16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16SignExtendFirstFaulting128(Vector128<ulong> mask, short* address, Vector128<ulong> indices);

		public static Vector<int> GatherVectorInt16WithByteOffsetsSignExtend(Vector<int> mask, short* address, Vector<int> offsets) => GatherVectorInt16WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_s32_ps16_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorInt16WithByteOffsetsSignExtend128(Vector128<int> mask, short* address, Vector128<int> offsets);

		public static Vector<int> GatherVectorInt16WithByteOffsetsSignExtend(Vector<int> mask, short* address, Vector<uint> offsets) => GatherVectorInt16WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_s32_ps16_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorInt16WithByteOffsetsSignExtend128(Vector128<int> mask, short* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorInt16WithByteOffsetsSignExtend(Vector<long> mask, short* address, Vector<long> offsets) => GatherVectorInt16WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_s64_ps16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16WithByteOffsetsSignExtend128(Vector128<long> mask, short* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorInt16WithByteOffsetsSignExtend(Vector<long> mask, short* address, Vector<ulong> offsets) => GatherVectorInt16WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_s64_ps16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16WithByteOffsetsSignExtend128(Vector128<long> mask, short* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorInt16WithByteOffsetsSignExtend(Vector<uint> mask, short* address, Vector<int> offsets) => GatherVectorInt16WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_u32_ps16_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorInt16WithByteOffsetsSignExtend128(Vector128<uint> mask, short* address, Vector128<int> offsets);

		public static Vector<uint> GatherVectorInt16WithByteOffsetsSignExtend(Vector<uint> mask, short* address, Vector<uint> offsets) => GatherVectorInt16WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_u32_ps16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorInt16WithByteOffsetsSignExtend128(Vector128<uint> mask, short* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorInt16WithByteOffsetsSignExtend(Vector<ulong> mask, short* address, Vector<long> offsets) => GatherVectorInt16WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_u64_ps16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16WithByteOffsetsSignExtend128(Vector128<ulong> mask, short* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorInt16WithByteOffsetsSignExtend(Vector<ulong> mask, short* address, Vector<ulong> offsets) => GatherVectorInt16WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtend_u64_ps16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16WithByteOffsetsSignExtend128(Vector128<ulong> mask, short* address, Vector128<ulong> offsets);

		public static Vector<int> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Vector<int> mask, short* address, Vector<int> offsets) => GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_s32_ps16_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(Vector128<int> mask, short* address, Vector128<int> offsets);

		public static Vector<int> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Vector<int> mask, short* address, Vector<uint> offsets) => GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_s32_ps16_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(Vector128<int> mask, short* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Vector<long> mask, short* address, Vector<long> offsets) => GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_s64_ps16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(Vector128<long> mask, short* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Vector<long> mask, short* address, Vector<ulong> offsets) => GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_s64_ps16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(Vector128<long> mask, short* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Vector<uint> mask, short* address, Vector<int> offsets) => GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_u32_ps16_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(Vector128<uint> mask, short* address, Vector128<int> offsets);

		public static Vector<uint> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Vector<uint> mask, short* address, Vector<uint> offsets) => GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_u32_ps16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(Vector128<uint> mask, short* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Vector<ulong> mask, short* address, Vector<long> offsets) => GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_u64_ps16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(Vector128<ulong> mask, short* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting(Vector<ulong> mask, short* address, Vector<ulong> offsets) => GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting_u64_ps16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt16WithByteOffsetsSignExtendFirstFaulting128(Vector128<ulong> mask, short* address, Vector128<ulong> offsets);

		public static Vector<long> GatherVectorInt32SignExtend(Vector<long> mask, Vector<ulong> addresses) => GatherVectorInt32SignExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtend_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32SignExtend128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorInt32SignExtend(Vector<long> mask, int* address, Vector<long> indices) => GatherVectorInt32SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtend_s64_ps32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32SignExtend128(Vector128<long> mask, int* address, Vector128<long> indices);

		public static Vector<long> GatherVectorInt32SignExtend(Vector<long> mask, int* address, Vector<ulong> indices) => GatherVectorInt32SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtend_s64_ps32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32SignExtend128(Vector128<long> mask, int* address, Vector128<ulong> indices);

		public static Vector<ulong> GatherVectorInt32SignExtend(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorInt32SignExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtend_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32SignExtend128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorInt32SignExtend(Vector<ulong> mask, int* address, Vector<long> indices) => GatherVectorInt32SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtend_u64_ps32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32SignExtend128(Vector128<ulong> mask, int* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorInt32SignExtend(Vector<ulong> mask, int* address, Vector<ulong> indices) => GatherVectorInt32SignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtend_u64_ps32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32SignExtend128(Vector128<ulong> mask, int* address, Vector128<ulong> indices);

		public static Vector<long> GatherVectorInt32SignExtendFirstFaulting(Vector<long> mask, Vector<ulong> addresses) => GatherVectorInt32SignExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtendFirstFaulting_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32SignExtendFirstFaulting128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorInt32SignExtendFirstFaulting(Vector<long> mask, int* address, Vector<long> indices) => GatherVectorInt32SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtendFirstFaulting_s64_ps32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32SignExtendFirstFaulting128(Vector128<long> mask, int* address, Vector128<long> indices);

		public static Vector<long> GatherVectorInt32SignExtendFirstFaulting(Vector<long> mask, int* address, Vector<ulong> indices) => GatherVectorInt32SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtendFirstFaulting_s64_ps32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32SignExtendFirstFaulting128(Vector128<long> mask, int* address, Vector128<ulong> indices);

		public static Vector<ulong> GatherVectorInt32SignExtendFirstFaulting(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorInt32SignExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtendFirstFaulting_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32SignExtendFirstFaulting128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorInt32SignExtendFirstFaulting(Vector<ulong> mask, int* address, Vector<long> indices) => GatherVectorInt32SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtendFirstFaulting_u64_ps32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32SignExtendFirstFaulting128(Vector128<ulong> mask, int* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorInt32SignExtendFirstFaulting(Vector<ulong> mask, int* address, Vector<ulong> indices) => GatherVectorInt32SignExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32SignExtendFirstFaulting_u64_ps32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32SignExtendFirstFaulting128(Vector128<ulong> mask, int* address, Vector128<ulong> indices);

		public static Vector<long> GatherVectorInt32WithByteOffsetsSignExtend(Vector<long> mask, int* address, Vector<long> offsets) => GatherVectorInt32WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32WithByteOffsetsSignExtend_s64_ps32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32WithByteOffsetsSignExtend128(Vector128<long> mask, int* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorInt32WithByteOffsetsSignExtend(Vector<long> mask, int* address, Vector<ulong> offsets) => GatherVectorInt32WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32WithByteOffsetsSignExtend_s64_ps32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32WithByteOffsetsSignExtend128(Vector128<long> mask, int* address, Vector128<ulong> offsets);

		public static Vector<ulong> GatherVectorInt32WithByteOffsetsSignExtend(Vector<ulong> mask, int* address, Vector<long> offsets) => GatherVectorInt32WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32WithByteOffsetsSignExtend_u64_ps32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32WithByteOffsetsSignExtend128(Vector128<ulong> mask, int* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorInt32WithByteOffsetsSignExtend(Vector<ulong> mask, int* address, Vector<ulong> offsets) => GatherVectorInt32WithByteOffsetsSignExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32WithByteOffsetsSignExtend_u64_ps32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32WithByteOffsetsSignExtend128(Vector128<ulong> mask, int* address, Vector128<ulong> offsets);

		public static Vector<long> GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Vector<long> mask, int* address, Vector<long> offsets) => GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting_s64_ps32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting128(Vector128<long> mask, int* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Vector<long> mask, int* address, Vector<ulong> offsets) => GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting_s64_ps32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting128(Vector128<long> mask, int* address, Vector128<ulong> offsets);

		public static Vector<ulong> GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Vector<ulong> mask, int* address, Vector<long> offsets) => GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting_u64_ps32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting128(Vector128<ulong> mask, int* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting(Vector<ulong> mask, int* address, Vector<ulong> offsets) => GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting_u64_ps32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorInt32WithByteOffsetsSignExtendFirstFaulting128(Vector128<ulong> mask, int* address, Vector128<ulong> offsets);

		public static Vector<int> GatherVectorSByteSignExtend(Vector<int> mask, sbyte* address, Vector<int> indices) => GatherVectorSByteSignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtend_s32_ps8_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorSByteSignExtend128(Vector128<int> mask, sbyte* address, Vector128<int> indices);

		public static Vector<int> GatherVectorSByteSignExtend(Vector<int> mask, sbyte* address, Vector<uint> indices) => GatherVectorSByteSignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtend_s32_ps8_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorSByteSignExtend128(Vector128<int> mask, sbyte* address, Vector128<uint> indices);

		public static Vector<long> GatherVectorSByteSignExtend(Vector<long> mask, Vector<ulong> addresses) => GatherVectorSByteSignExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtend_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorSByteSignExtend128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorSByteSignExtend(Vector<long> mask, sbyte* address, Vector<long> indices) => GatherVectorSByteSignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtend_s64_ps8_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorSByteSignExtend128(Vector128<long> mask, sbyte* address, Vector128<long> indices);

		public static Vector<long> GatherVectorSByteSignExtend(Vector<long> mask, sbyte* address, Vector<ulong> indices) => GatherVectorSByteSignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtend_s64_ps8_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorSByteSignExtend128(Vector128<long> mask, sbyte* address, Vector128<ulong> indices);

		public static Vector<uint> GatherVectorSByteSignExtend(Vector<uint> mask, sbyte* address, Vector<int> indices) => GatherVectorSByteSignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtend_u32_ps8_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorSByteSignExtend128(Vector128<uint> mask, sbyte* address, Vector128<int> indices);

		public static Vector<uint> GatherVectorSByteSignExtend(Vector<uint> mask, sbyte* address, Vector<uint> indices) => GatherVectorSByteSignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtend_u32_ps8_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorSByteSignExtend128(Vector128<uint> mask, sbyte* address, Vector128<uint> indices);

		public static Vector<ulong> GatherVectorSByteSignExtend(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorSByteSignExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtend_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorSByteSignExtend128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorSByteSignExtend(Vector<ulong> mask, sbyte* address, Vector<long> indices) => GatherVectorSByteSignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtend_u64_ps8_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorSByteSignExtend128(Vector128<ulong> mask, sbyte* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorSByteSignExtend(Vector<ulong> mask, sbyte* address, Vector<ulong> indices) => GatherVectorSByteSignExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtend_u64_ps8_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorSByteSignExtend128(Vector128<ulong> mask, sbyte* address, Vector128<ulong> indices);

		public static Vector<int> GatherVectorSByteSignExtendFirstFaulting(Vector<int> mask, sbyte* address, Vector<int> offsets) => GatherVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtendFirstFaulting_s32_ps8_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorSByteSignExtendFirstFaulting128(Vector128<int> mask, sbyte* address, Vector128<int> offsets);

		public static Vector<int> GatherVectorSByteSignExtendFirstFaulting(Vector<int> mask, sbyte* address, Vector<uint> offsets) => GatherVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtendFirstFaulting_s32_ps8_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorSByteSignExtendFirstFaulting128(Vector128<int> mask, sbyte* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorSByteSignExtendFirstFaulting(Vector<long> mask, Vector<ulong> addresses) => GatherVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtendFirstFaulting_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorSByteSignExtendFirstFaulting128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorSByteSignExtendFirstFaulting(Vector<long> mask, sbyte* address, Vector<long> offsets) => GatherVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtendFirstFaulting_s64_ps8_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorSByteSignExtendFirstFaulting128(Vector128<long> mask, sbyte* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorSByteSignExtendFirstFaulting(Vector<long> mask, sbyte* address, Vector<ulong> offsets) => GatherVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtendFirstFaulting_s64_ps8_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorSByteSignExtendFirstFaulting128(Vector128<long> mask, sbyte* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorSByteSignExtendFirstFaulting(Vector<uint> mask, sbyte* address, Vector<int> offsets) => GatherVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtendFirstFaulting_u32_ps8_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorSByteSignExtendFirstFaulting128(Vector128<uint> mask, sbyte* address, Vector128<int> offsets);

		public static Vector<uint> GatherVectorSByteSignExtendFirstFaulting(Vector<uint> mask, sbyte* address, Vector<uint> offsets) => GatherVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtendFirstFaulting_u32_ps8_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorSByteSignExtendFirstFaulting128(Vector128<uint> mask, sbyte* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorSByteSignExtendFirstFaulting(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtendFirstFaulting_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorSByteSignExtendFirstFaulting128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorSByteSignExtendFirstFaulting(Vector<ulong> mask, sbyte* address, Vector<long> offsets) => GatherVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtendFirstFaulting_u64_ps8_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorSByteSignExtendFirstFaulting128(Vector128<ulong> mask, sbyte* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorSByteSignExtendFirstFaulting(Vector<ulong> mask, sbyte* address, Vector<ulong> offsets) => GatherVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorSByteSignExtendFirstFaulting_u64_ps8_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorSByteSignExtendFirstFaulting128(Vector128<ulong> mask, sbyte* address, Vector128<ulong> offsets);

		public static Vector<int> GatherVectorUInt16WithByteOffsetsZeroExtend(Vector<int> mask, ushort* address, Vector<int> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_s32_pu16_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorUInt16WithByteOffsetsZeroExtend128(Vector128<int> mask, ushort* address, Vector128<int> offsets);

		public static Vector<int> GatherVectorUInt16WithByteOffsetsZeroExtend(Vector<int> mask, ushort* address, Vector<uint> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_s32_pu16_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorUInt16WithByteOffsetsZeroExtend128(Vector128<int> mask, ushort* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorUInt16WithByteOffsetsZeroExtend(Vector<long> mask, ushort* address, Vector<long> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_s64_pu16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16WithByteOffsetsZeroExtend128(Vector128<long> mask, ushort* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorUInt16WithByteOffsetsZeroExtend(Vector<long> mask, ushort* address, Vector<ulong> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_s64_pu16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16WithByteOffsetsZeroExtend128(Vector128<long> mask, ushort* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorUInt16WithByteOffsetsZeroExtend(Vector<uint> mask, ushort* address, Vector<int> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_u32_pu16_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorUInt16WithByteOffsetsZeroExtend128(Vector128<uint> mask, ushort* address, Vector128<int> offsets);

		public static Vector<uint> GatherVectorUInt16WithByteOffsetsZeroExtend(Vector<uint> mask, ushort* address, Vector<uint> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_u32_pu16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorUInt16WithByteOffsetsZeroExtend128(Vector128<uint> mask, ushort* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorUInt16WithByteOffsetsZeroExtend(Vector<ulong> mask, ushort* address, Vector<long> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_u64_pu16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16WithByteOffsetsZeroExtend128(Vector128<ulong> mask, ushort* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorUInt16WithByteOffsetsZeroExtend(Vector<ulong> mask, ushort* address, Vector<ulong> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtend_u64_pu16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16WithByteOffsetsZeroExtend128(Vector128<ulong> mask, ushort* address, Vector128<ulong> offsets);

		public static Vector<int> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Vector<int> mask, ushort* address, Vector<int> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_s32_pu16_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(Vector128<int> mask, ushort* address, Vector128<int> offsets);

		public static Vector<int> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Vector<int> mask, ushort* address, Vector<uint> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_s32_pu16_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(Vector128<int> mask, ushort* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Vector<long> mask, ushort* address, Vector<long> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_s64_pu16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(Vector128<long> mask, ushort* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Vector<long> mask, ushort* address, Vector<ulong> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_s64_pu16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(Vector128<long> mask, ushort* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Vector<uint> mask, ushort* address, Vector<int> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_u32_pu16_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(Vector128<uint> mask, ushort* address, Vector128<int> offsets);

		public static Vector<uint> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Vector<uint> mask, ushort* address, Vector<uint> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_u32_pu16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(Vector128<uint> mask, ushort* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Vector<ulong> mask, ushort* address, Vector<long> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_u64_pu16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(Vector128<ulong> mask, ushort* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting(Vector<ulong> mask, ushort* address, Vector<ulong> offsets) => GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting_u64_pu16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16WithByteOffsetsZeroExtendFirstFaulting128(Vector128<ulong> mask, ushort* address, Vector128<ulong> offsets);

		public static Vector<int> GatherVectorUInt16ZeroExtend(Vector<int> mask, ushort* address, Vector<int> indices) => GatherVectorUInt16ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtend_s32_pu16_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorUInt16ZeroExtend128(Vector128<int> mask, ushort* address, Vector128<int> indices);

		public static Vector<int> GatherVectorUInt16ZeroExtend(Vector<int> mask, ushort* address, Vector<uint> indices) => GatherVectorUInt16ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtend_s32_pu16_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorUInt16ZeroExtend128(Vector128<int> mask, ushort* address, Vector128<uint> indices);

		public static Vector<long> GatherVectorUInt16ZeroExtend(Vector<long> mask, Vector<ulong> addresses) => GatherVectorUInt16ZeroExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtend_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16ZeroExtend128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorUInt16ZeroExtend(Vector<long> mask, ushort* address, Vector<long> indices) => GatherVectorUInt16ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtend_s64_pu16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16ZeroExtend128(Vector128<long> mask, ushort* address, Vector128<long> indices);

		public static Vector<long> GatherVectorUInt16ZeroExtend(Vector<long> mask, ushort* address, Vector<ulong> indices) => GatherVectorUInt16ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtend_s64_pu16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16ZeroExtend128(Vector128<long> mask, ushort* address, Vector128<ulong> indices);

		public static Vector<uint> GatherVectorUInt16ZeroExtend(Vector<uint> mask, ushort* address, Vector<int> indices) => GatherVectorUInt16ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtend_u32_pu16_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorUInt16ZeroExtend128(Vector128<uint> mask, ushort* address, Vector128<int> indices);

		public static Vector<uint> GatherVectorUInt16ZeroExtend(Vector<uint> mask, ushort* address, Vector<uint> indices) => GatherVectorUInt16ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtend_u32_pu16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorUInt16ZeroExtend128(Vector128<uint> mask, ushort* address, Vector128<uint> indices);

		public static Vector<ulong> GatherVectorUInt16ZeroExtend(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorUInt16ZeroExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtend_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16ZeroExtend128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorUInt16ZeroExtend(Vector<ulong> mask, ushort* address, Vector<long> indices) => GatherVectorUInt16ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtend_u64_pu16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16ZeroExtend128(Vector128<ulong> mask, ushort* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorUInt16ZeroExtend(Vector<ulong> mask, ushort* address, Vector<ulong> indices) => GatherVectorUInt16ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtend_u64_pu16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16ZeroExtend128(Vector128<ulong> mask, ushort* address, Vector128<ulong> indices);

		public static Vector<int> GatherVectorUInt16ZeroExtendFirstFaulting(Vector<int> mask, ushort* address, Vector<int> indices) => GatherVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_s32_pu16_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorUInt16ZeroExtendFirstFaulting128(Vector128<int> mask, ushort* address, Vector128<int> indices);

		public static Vector<int> GatherVectorUInt16ZeroExtendFirstFaulting(Vector<int> mask, ushort* address, Vector<uint> indices) => GatherVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_s32_pu16_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorUInt16ZeroExtendFirstFaulting128(Vector128<int> mask, ushort* address, Vector128<uint> indices);

		public static Vector<long> GatherVectorUInt16ZeroExtendFirstFaulting(Vector<long> mask, Vector<ulong> addresses) => GatherVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16ZeroExtendFirstFaulting128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorUInt16ZeroExtendFirstFaulting(Vector<long> mask, ushort* address, Vector<long> indices) => GatherVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_s64_pu16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16ZeroExtendFirstFaulting128(Vector128<long> mask, ushort* address, Vector128<long> indices);

		public static Vector<long> GatherVectorUInt16ZeroExtendFirstFaulting(Vector<long> mask, ushort* address, Vector<ulong> indices) => GatherVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_s64_pu16_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt16ZeroExtendFirstFaulting128(Vector128<long> mask, ushort* address, Vector128<ulong> indices);

		public static Vector<uint> GatherVectorUInt16ZeroExtendFirstFaulting(Vector<uint> mask, ushort* address, Vector<int> indices) => GatherVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_u32_pu16_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorUInt16ZeroExtendFirstFaulting128(Vector128<uint> mask, ushort* address, Vector128<int> indices);

		public static Vector<uint> GatherVectorUInt16ZeroExtendFirstFaulting(Vector<uint> mask, ushort* address, Vector<uint> indices) => GatherVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_u32_pu16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorUInt16ZeroExtendFirstFaulting128(Vector128<uint> mask, ushort* address, Vector128<uint> indices);

		public static Vector<ulong> GatherVectorUInt16ZeroExtendFirstFaulting(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16ZeroExtendFirstFaulting128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorUInt16ZeroExtendFirstFaulting(Vector<ulong> mask, ushort* address, Vector<long> indices) => GatherVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_u64_pu16_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16ZeroExtendFirstFaulting128(Vector128<ulong> mask, ushort* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorUInt16ZeroExtendFirstFaulting(Vector<ulong> mask, ushort* address, Vector<ulong> indices) => GatherVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt16ZeroExtendFirstFaulting_u64_pu16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt16ZeroExtendFirstFaulting128(Vector128<ulong> mask, ushort* address, Vector128<ulong> indices);

		public static Vector<long> GatherVectorUInt32WithByteOffsetsZeroExtend(Vector<long> mask, uint* address, Vector<long> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtend_s64_pu32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32WithByteOffsetsZeroExtend128(Vector128<long> mask, uint* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorUInt32WithByteOffsetsZeroExtend(Vector<long> mask, uint* address, Vector<ulong> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtend_s64_pu32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32WithByteOffsetsZeroExtend128(Vector128<long> mask, uint* address, Vector128<ulong> offsets);

		public static Vector<ulong> GatherVectorUInt32WithByteOffsetsZeroExtend(Vector<ulong> mask, uint* address, Vector<long> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtend_u64_pu32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32WithByteOffsetsZeroExtend128(Vector128<ulong> mask, uint* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorUInt32WithByteOffsetsZeroExtend(Vector<ulong> mask, uint* address, Vector<ulong> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtend128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtend_u64_pu32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32WithByteOffsetsZeroExtend128(Vector128<ulong> mask, uint* address, Vector128<ulong> offsets);

		public static Vector<long> GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Vector<long> mask, uint* address, Vector<long> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting_s64_pu32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting128(Vector128<long> mask, uint* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Vector<long> mask, uint* address, Vector<ulong> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting_s64_pu32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting128(Vector128<long> mask, uint* address, Vector128<ulong> offsets);

		public static Vector<ulong> GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Vector<ulong> mask, uint* address, Vector<long> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting_u64_pu32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting128(Vector128<ulong> mask, uint* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting(Vector<ulong> mask, uint* address, Vector<ulong> offsets) => GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting_u64_pu32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32WithByteOffsetsZeroExtendFirstFaulting128(Vector128<ulong> mask, uint* address, Vector128<ulong> offsets);

		public static Vector<long> GatherVectorUInt32ZeroExtend(Vector<long> mask, Vector<ulong> addresses) => GatherVectorUInt32ZeroExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtend_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32ZeroExtend128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorUInt32ZeroExtend(Vector<long> mask, uint* address, Vector<long> indices) => GatherVectorUInt32ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtend_s64_pu32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32ZeroExtend128(Vector128<long> mask, uint* address, Vector128<long> indices);

		public static Vector<long> GatherVectorUInt32ZeroExtend(Vector<long> mask, uint* address, Vector<ulong> indices) => GatherVectorUInt32ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtend_s64_pu32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32ZeroExtend128(Vector128<long> mask, uint* address, Vector128<ulong> indices);

		public static Vector<ulong> GatherVectorUInt32ZeroExtend(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorUInt32ZeroExtend128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtend_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32ZeroExtend128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorUInt32ZeroExtend(Vector<ulong> mask, uint* address, Vector<long> indices) => GatherVectorUInt32ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtend_u64_pu32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32ZeroExtend128(Vector128<ulong> mask, uint* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorUInt32ZeroExtend(Vector<ulong> mask, uint* address, Vector<ulong> indices) => GatherVectorUInt32ZeroExtend128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtend_u64_pu32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32ZeroExtend128(Vector128<ulong> mask, uint* address, Vector128<ulong> indices);

		public static Vector<long> GatherVectorUInt32ZeroExtendFirstFaulting(Vector<long> mask, Vector<ulong> addresses) => GatherVectorUInt32ZeroExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32ZeroExtendFirstFaulting128(Vector128<long> mask, Vector128<ulong> addresses);

		public static Vector<long> GatherVectorUInt32ZeroExtendFirstFaulting(Vector<long> mask, uint* address, Vector<long> indices) => GatherVectorUInt32ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_s64_pu32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32ZeroExtendFirstFaulting128(Vector128<long> mask, uint* address, Vector128<long> indices);

		public static Vector<long> GatherVectorUInt32ZeroExtendFirstFaulting(Vector<long> mask, uint* address, Vector<ulong> indices) => GatherVectorUInt32ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_s64_pu32_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorUInt32ZeroExtendFirstFaulting128(Vector128<long> mask, uint* address, Vector128<ulong> indices);

		public static Vector<ulong> GatherVectorUInt32ZeroExtendFirstFaulting(Vector<ulong> mask, Vector<ulong> addresses) => GatherVectorUInt32ZeroExtendFirstFaulting128(mask.AsVector128(), addresses.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32ZeroExtendFirstFaulting128(Vector128<ulong> mask, Vector128<ulong> addresses);

		public static Vector<ulong> GatherVectorUInt32ZeroExtendFirstFaulting(Vector<ulong> mask, uint* address, Vector<long> indices) => GatherVectorUInt32ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_u64_pu32_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32ZeroExtendFirstFaulting128(Vector128<ulong> mask, uint* address, Vector128<long> indices);

		public static Vector<ulong> GatherVectorUInt32ZeroExtendFirstFaulting(Vector<ulong> mask, uint* address, Vector<ulong> indices) => GatherVectorUInt32ZeroExtendFirstFaulting128(mask.AsVector128(), address, indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorUInt32ZeroExtendFirstFaulting_u64_pu32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorUInt32ZeroExtendFirstFaulting128(Vector128<ulong> mask, uint* address, Vector128<ulong> indices);

		public static Vector<double> GatherVectorWithByteOffsetFirstFaulting(Vector<double> mask, double* address, Vector<long> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_f64_pf64_s64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorWithByteOffsetFirstFaulting128(Vector128<double> mask, double* address, Vector128<long> offsets);

		public static Vector<double> GatherVectorWithByteOffsetFirstFaulting(Vector<double> mask, double* address, Vector<ulong> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_f64_pf64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorWithByteOffsetFirstFaulting128(Vector128<double> mask, double* address, Vector128<ulong> offsets);

		public static Vector<float> GatherVectorWithByteOffsetFirstFaulting(Vector<float> mask, float* address, Vector<int> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_f32_pf32_s32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> GatherVectorWithByteOffsetFirstFaulting128(Vector128<float> mask, float* address, Vector128<int> offsets);

		public static Vector<float> GatherVectorWithByteOffsetFirstFaulting(Vector<float> mask, float* address, Vector<uint> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_f32_pf32_u32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> GatherVectorWithByteOffsetFirstFaulting128(Vector128<float> mask, float* address, Vector128<uint> offsets);

		public static Vector<int> GatherVectorWithByteOffsetFirstFaulting(Vector<int> mask, int* address, Vector<int> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_s32_ps32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorWithByteOffsetFirstFaulting128(Vector128<int> mask, int* address, Vector128<int> offsets);

		public static Vector<int> GatherVectorWithByteOffsetFirstFaulting(Vector<int> mask, int* address, Vector<uint> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_s32_ps32_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorWithByteOffsetFirstFaulting128(Vector128<int> mask, int* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorWithByteOffsetFirstFaulting(Vector<long> mask, long* address, Vector<long> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_s64_ps64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorWithByteOffsetFirstFaulting128(Vector128<long> mask, long* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorWithByteOffsetFirstFaulting(Vector<long> mask, long* address, Vector<ulong> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_s64_ps64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorWithByteOffsetFirstFaulting128(Vector128<long> mask, long* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorWithByteOffsetFirstFaulting(Vector<uint> mask, uint* address, Vector<int> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_u32_pu32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorWithByteOffsetFirstFaulting128(Vector128<uint> mask, uint* address, Vector128<int> offsets);

		public static Vector<uint> GatherVectorWithByteOffsetFirstFaulting(Vector<uint> mask, uint* address, Vector<uint> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_u32_pu32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorWithByteOffsetFirstFaulting128(Vector128<uint> mask, uint* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorWithByteOffsetFirstFaulting(Vector<ulong> mask, ulong* address, Vector<long> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_u64_pu64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorWithByteOffsetFirstFaulting128(Vector128<ulong> mask, ulong* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorWithByteOffsetFirstFaulting(Vector<ulong> mask, ulong* address, Vector<ulong> offsets) => GatherVectorWithByteOffsetFirstFaulting128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsetFirstFaulting_u64_pu64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorWithByteOffsetFirstFaulting128(Vector128<ulong> mask, ulong* address, Vector128<ulong> offsets);

		public static Vector<double> GatherVectorWithByteOffsets(Vector<double> mask, double* address, Vector<long> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_f64_pf64_s64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorWithByteOffsets128(Vector128<double> mask, double* address, Vector128<long> offsets);

		public static Vector<double> GatherVectorWithByteOffsets(Vector<double> mask, double* address, Vector<ulong> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_f64_pf64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GatherVectorWithByteOffsets128(Vector128<double> mask, double* address, Vector128<ulong> offsets);

		public static Vector<float> GatherVectorWithByteOffsets(Vector<float> mask, float* address, Vector<int> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_f32_pf32_s32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> GatherVectorWithByteOffsets128(Vector128<float> mask, float* address, Vector128<int> offsets);

		public static Vector<float> GatherVectorWithByteOffsets(Vector<float> mask, float* address, Vector<uint> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_f32_pf32_u32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> GatherVectorWithByteOffsets128(Vector128<float> mask, float* address, Vector128<uint> offsets);

		public static Vector<int> GatherVectorWithByteOffsets(Vector<int> mask, int* address, Vector<int> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_s32_ps32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorWithByteOffsets128(Vector128<int> mask, int* address, Vector128<int> offsets);

		public static Vector<int> GatherVectorWithByteOffsets(Vector<int> mask, int* address, Vector<uint> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_s32_ps32_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GatherVectorWithByteOffsets128(Vector128<int> mask, int* address, Vector128<uint> offsets);

		public static Vector<long> GatherVectorWithByteOffsets(Vector<long> mask, long* address, Vector<long> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_s64_ps64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorWithByteOffsets128(Vector128<long> mask, long* address, Vector128<long> offsets);

		public static Vector<long> GatherVectorWithByteOffsets(Vector<long> mask, long* address, Vector<ulong> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_s64_ps64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GatherVectorWithByteOffsets128(Vector128<long> mask, long* address, Vector128<ulong> offsets);

		public static Vector<uint> GatherVectorWithByteOffsets(Vector<uint> mask, uint* address, Vector<int> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_u32_pu32_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorWithByteOffsets128(Vector128<uint> mask, uint* address, Vector128<int> offsets);

		public static Vector<uint> GatherVectorWithByteOffsets(Vector<uint> mask, uint* address, Vector<uint> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_u32_pu32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GatherVectorWithByteOffsets128(Vector128<uint> mask, uint* address, Vector128<uint> offsets);

		public static Vector<ulong> GatherVectorWithByteOffsets(Vector<ulong> mask, ulong* address, Vector<long> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_u64_pu64_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorWithByteOffsets128(Vector128<ulong> mask, ulong* address, Vector128<long> offsets);

		public static Vector<ulong> GatherVectorWithByteOffsets(Vector<ulong> mask, ulong* address, Vector<ulong> offsets) => GatherVectorWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GatherVectorWithByteOffsets_u64_pu64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GatherVectorWithByteOffsets128(Vector128<ulong> mask, ulong* address, Vector128<ulong> offsets);

		public static Vector<byte> GetFfrByte() => GetFfrByte128().AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GetFfrByte_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> GetFfrByte128();

		public static Vector<double> GetFfrDouble() => GetFfrDouble128().AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GetFfrDouble_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> GetFfrDouble128();

		public static Vector<short> GetFfrInt16() => GetFfrInt16128().AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GetFfrInt16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> GetFfrInt16128();

		public static Vector<int> GetFfrInt32() => GetFfrInt32128().AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GetFfrInt32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> GetFfrInt32128();

		public static Vector<long> GetFfrInt64() => GetFfrInt64128().AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GetFfrInt64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> GetFfrInt64128();

		public static Vector<sbyte> GetFfrSByte() => GetFfrSByte128().AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GetFfrSByte_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> GetFfrSByte128();

		public static Vector<float> GetFfrSingle() => GetFfrSingle128().AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GetFfrSingle_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> GetFfrSingle128();

		public static Vector<ushort> GetFfrUInt16() => GetFfrUInt16128().AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GetFfrUInt16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> GetFfrUInt16128();

		public static Vector<uint> GetFfrUInt32() => GetFfrUInt32128().AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GetFfrUInt32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> GetFfrUInt32128();

		public static Vector<ulong> GetFfrUInt64() => GetFfrUInt64128().AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_GetFfrUInt64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> GetFfrUInt64128();

		public static Vector<byte> InsertIntoShiftedVector(Vector<byte> left, byte right) => InsertIntoShiftedVector128(left.AsVector128(), right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_InsertIntoShiftedVector_u8_nu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> InsertIntoShiftedVector128(Vector128<byte> left, byte right);

		public static Vector<double> InsertIntoShiftedVector(Vector<double> left, double right) => InsertIntoShiftedVector128(left.AsVector128(), right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_InsertIntoShiftedVector_f64_nf64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> InsertIntoShiftedVector128(Vector128<double> left, double right);

		public static Vector<float> InsertIntoShiftedVector(Vector<float> left, float right) => InsertIntoShiftedVector128(left.AsVector128(), right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_InsertIntoShiftedVector_f32_nf32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> InsertIntoShiftedVector128(Vector128<float> left, float right);

		public static Vector<int> InsertIntoShiftedVector(Vector<int> left, int right) => InsertIntoShiftedVector128(left.AsVector128(), right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_InsertIntoShiftedVector_s32_ns32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> InsertIntoShiftedVector128(Vector128<int> left, int right);

		public static Vector<long> InsertIntoShiftedVector(Vector<long> left, long right) => InsertIntoShiftedVector128(left.AsVector128(), right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_InsertIntoShiftedVector_s64_ns64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> InsertIntoShiftedVector128(Vector128<long> left, long right);

		public static Vector<sbyte> InsertIntoShiftedVector(Vector<sbyte> left, sbyte right) => InsertIntoShiftedVector128(left.AsVector128(), right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_InsertIntoShiftedVector_s8_ns8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> InsertIntoShiftedVector128(Vector128<sbyte> left, sbyte right);

		public static Vector<short> InsertIntoShiftedVector(Vector<short> left, short right) => InsertIntoShiftedVector128(left.AsVector128(), right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_InsertIntoShiftedVector_s16_ns16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> InsertIntoShiftedVector128(Vector128<short> left, short right);

		public static Vector<uint> InsertIntoShiftedVector(Vector<uint> left, uint right) => InsertIntoShiftedVector128(left.AsVector128(), right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_InsertIntoShiftedVector_u32_nu32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> InsertIntoShiftedVector128(Vector128<uint> left, uint right);

		public static Vector<ulong> InsertIntoShiftedVector(Vector<ulong> left, ulong right) => InsertIntoShiftedVector128(left.AsVector128(), right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_InsertIntoShiftedVector_u64_nu64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> InsertIntoShiftedVector128(Vector128<ulong> left, ulong right);

		public static Vector<ushort> InsertIntoShiftedVector(Vector<ushort> left, ushort right) => InsertIntoShiftedVector128(left.AsVector128(), right).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_InsertIntoShiftedVector_u16_nu16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> InsertIntoShiftedVector128(Vector128<ushort> left, ushort right);

		public static Vector<uint> LeadingSignCount(Vector<int> value) => LeadingSignCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingSignCount_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LeadingSignCount128(Vector128<int> value);

		public static Vector<ulong> LeadingSignCount(Vector<long> value) => LeadingSignCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingSignCount_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LeadingSignCount128(Vector128<long> value);

		public static Vector<byte> LeadingSignCount(Vector<sbyte> value) => LeadingSignCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingSignCount_s8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> LeadingSignCount128(Vector128<sbyte> value);

		public static Vector<ushort> LeadingSignCount(Vector<short> value) => LeadingSignCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingSignCount_s16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LeadingSignCount128(Vector128<short> value);

		public static Vector<byte> LeadingZeroCount(Vector<byte> value) => LeadingZeroCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingZeroCount_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> LeadingZeroCount128(Vector128<byte> value);

		public static Vector<uint> LeadingZeroCount(Vector<int> value) => LeadingZeroCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingZeroCount_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LeadingZeroCount128(Vector128<int> value);

		public static Vector<ulong> LeadingZeroCount(Vector<long> value) => LeadingZeroCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingZeroCount_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LeadingZeroCount128(Vector128<long> value);

		public static Vector<byte> LeadingZeroCount(Vector<sbyte> value) => LeadingZeroCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingZeroCount_s8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> LeadingZeroCount128(Vector128<sbyte> value);

		public static Vector<ushort> LeadingZeroCount(Vector<short> value) => LeadingZeroCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingZeroCount_s16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LeadingZeroCount128(Vector128<short> value);

		public static Vector<uint> LeadingZeroCount(Vector<uint> value) => LeadingZeroCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingZeroCount_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LeadingZeroCount128(Vector128<uint> value);

		public static Vector<ulong> LeadingZeroCount(Vector<ulong> value) => LeadingZeroCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingZeroCount_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LeadingZeroCount128(Vector128<ulong> value);

		public static Vector<ushort> LeadingZeroCount(Vector<ushort> value) => LeadingZeroCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LeadingZeroCount_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LeadingZeroCount128(Vector128<ushort> value);

		public static (Vector<byte> Value1, Vector<byte> Value2) Load2xVectorAndUnzip(Vector<byte> mask, byte* address)
		{
			Vector128<byte> value1, value2;
			Load2xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2);
			return (value1.AsVector(), value2.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld2_u8", Header = "il2x_simd.h")]
		private static extern void Load2xVectorAndUnzip128(Vector128<byte> mask, byte* address, Vector128<byte>* value1, Vector128<byte>* value2);

		public static (Vector<double> Value1, Vector<double> Value2) Load2xVectorAndUnzip(Vector<double> mask, double* address)
		{
			Vector128<double> value1, value2;
			Load2xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2);
			return (value1.AsVector(), value2.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld2_f64", Header = "il2x_simd.h")]
		private static extern void Load2xVectorAndUnzip128(Vector128<double> mask, double* address, Vector128<double>* value1, Vector128<double>* value2);

		public static (Vector<float> Value1, Vector<float> Value2) Load2xVectorAndUnzip(Vector<float> mask, float* address)
		{
			Vector128<float> value1, value2;
			Load2xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2);
			return (value1.AsVector(), value2.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld2_f32", Header = "il2x_simd.h")]
		private static extern void Load2xVectorAndUnzip128(Vector128<float> mask, float* address, Vector128<float>* value1, Vector128<float>* value2);

		public static (Vector<int> Value1, Vector<int> Value2) Load2xVectorAndUnzip(Vector<int> mask, int* address)
		{
			Vector128<int> value1, value2;
			Load2xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2);
			return (value1.AsVector(), value2.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld2_s32", Header = "il2x_simd.h")]
		private static extern void Load2xVectorAndUnzip128(Vector128<int> mask, int* address, Vector128<int>* value1, Vector128<int>* value2);

		public static (Vector<long> Value1, Vector<long> Value2) Load2xVectorAndUnzip(Vector<long> mask, long* address)
		{
			Vector128<long> value1, value2;
			Load2xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2);
			return (value1.AsVector(), value2.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld2_s64", Header = "il2x_simd.h")]
		private static extern void Load2xVectorAndUnzip128(Vector128<long> mask, long* address, Vector128<long>* value1, Vector128<long>* value2);

		public static (Vector<sbyte> Value1, Vector<sbyte> Value2) Load2xVectorAndUnzip(Vector<sbyte> mask, sbyte* address)
		{
			Vector128<sbyte> value1, value2;
			Load2xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2);
			return (value1.AsVector(), value2.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld2_s8", Header = "il2x_simd.h")]
		private static extern void Load2xVectorAndUnzip128(Vector128<sbyte> mask, sbyte* address, Vector128<sbyte>* value1, Vector128<sbyte>* value2);

		public static (Vector<short> Value1, Vector<short> Value2) Load2xVectorAndUnzip(Vector<short> mask, short* address)
		{
			Vector128<short> value1, value2;
			Load2xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2);
			return (value1.AsVector(), value2.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld2_s16", Header = "il2x_simd.h")]
		private static extern void Load2xVectorAndUnzip128(Vector128<short> mask, short* address, Vector128<short>* value1, Vector128<short>* value2);

		public static (Vector<uint> Value1, Vector<uint> Value2) Load2xVectorAndUnzip(Vector<uint> mask, uint* address)
		{
			Vector128<uint> value1, value2;
			Load2xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2);
			return (value1.AsVector(), value2.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld2_u32", Header = "il2x_simd.h")]
		private static extern void Load2xVectorAndUnzip128(Vector128<uint> mask, uint* address, Vector128<uint>* value1, Vector128<uint>* value2);

		public static (Vector<ulong> Value1, Vector<ulong> Value2) Load2xVectorAndUnzip(Vector<ulong> mask, ulong* address)
		{
			Vector128<ulong> value1, value2;
			Load2xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2);
			return (value1.AsVector(), value2.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld2_u64", Header = "il2x_simd.h")]
		private static extern void Load2xVectorAndUnzip128(Vector128<ulong> mask, ulong* address, Vector128<ulong>* value1, Vector128<ulong>* value2);

		public static (Vector<ushort> Value1, Vector<ushort> Value2) Load2xVectorAndUnzip(Vector<ushort> mask, ushort* address)
		{
			Vector128<ushort> value1, value2;
			Load2xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2);
			return (value1.AsVector(), value2.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld2_u16", Header = "il2x_simd.h")]
		private static extern void Load2xVectorAndUnzip128(Vector128<ushort> mask, ushort* address, Vector128<ushort>* value1, Vector128<ushort>* value2);

		public static (Vector<byte> Value1, Vector<byte> Value2, Vector<byte> Value3) Load3xVectorAndUnzip(Vector<byte> mask, byte* address)
		{
			Vector128<byte> value1, value2, value3;
			Load3xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld3_u8", Header = "il2x_simd.h")]
		private static extern void Load3xVectorAndUnzip128(Vector128<byte> mask, byte* address, Vector128<byte>* value1, Vector128<byte>* value2, Vector128<byte>* value3);

		public static (Vector<double> Value1, Vector<double> Value2, Vector<double> Value3) Load3xVectorAndUnzip(Vector<double> mask, double* address)
		{
			Vector128<double> value1, value2, value3;
			Load3xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld3_f64", Header = "il2x_simd.h")]
		private static extern void Load3xVectorAndUnzip128(Vector128<double> mask, double* address, Vector128<double>* value1, Vector128<double>* value2, Vector128<double>* value3);

		public static (Vector<float> Value1, Vector<float> Value2, Vector<float> Value3) Load3xVectorAndUnzip(Vector<float> mask, float* address)
		{
			Vector128<float> value1, value2, value3;
			Load3xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld3_f32", Header = "il2x_simd.h")]
		private static extern void Load3xVectorAndUnzip128(Vector128<float> mask, float* address, Vector128<float>* value1, Vector128<float>* value2, Vector128<float>* value3);

		public static (Vector<int> Value1, Vector<int> Value2, Vector<int> Value3) Load3xVectorAndUnzip(Vector<int> mask, int* address)
		{
			Vector128<int> value1, value2, value3;
			Load3xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld3_s32", Header = "il2x_simd.h")]
		private static extern void Load3xVectorAndUnzip128(Vector128<int> mask, int* address, Vector128<int>* value1, Vector128<int>* value2, Vector128<int>* value3);

		public static (Vector<long> Value1, Vector<long> Value2, Vector<long> Value3) Load3xVectorAndUnzip(Vector<long> mask, long* address)
		{
			Vector128<long> value1, value2, value3;
			Load3xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld3_s64", Header = "il2x_simd.h")]
		private static extern void Load3xVectorAndUnzip128(Vector128<long> mask, long* address, Vector128<long>* value1, Vector128<long>* value2, Vector128<long>* value3);

		public static (Vector<sbyte> Value1, Vector<sbyte> Value2, Vector<sbyte> Value3) Load3xVectorAndUnzip(Vector<sbyte> mask, sbyte* address)
		{
			Vector128<sbyte> value1, value2, value3;
			Load3xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld3_s8", Header = "il2x_simd.h")]
		private static extern void Load3xVectorAndUnzip128(Vector128<sbyte> mask, sbyte* address, Vector128<sbyte>* value1, Vector128<sbyte>* value2, Vector128<sbyte>* value3);

		public static (Vector<short> Value1, Vector<short> Value2, Vector<short> Value3) Load3xVectorAndUnzip(Vector<short> mask, short* address)
		{
			Vector128<short> value1, value2, value3;
			Load3xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld3_s16", Header = "il2x_simd.h")]
		private static extern void Load3xVectorAndUnzip128(Vector128<short> mask, short* address, Vector128<short>* value1, Vector128<short>* value2, Vector128<short>* value3);

		public static (Vector<uint> Value1, Vector<uint> Value2, Vector<uint> Value3) Load3xVectorAndUnzip(Vector<uint> mask, uint* address)
		{
			Vector128<uint> value1, value2, value3;
			Load3xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld3_u32", Header = "il2x_simd.h")]
		private static extern void Load3xVectorAndUnzip128(Vector128<uint> mask, uint* address, Vector128<uint>* value1, Vector128<uint>* value2, Vector128<uint>* value3);

		public static (Vector<ulong> Value1, Vector<ulong> Value2, Vector<ulong> Value3) Load3xVectorAndUnzip(Vector<ulong> mask, ulong* address)
		{
			Vector128<ulong> value1, value2, value3;
			Load3xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld3_u64", Header = "il2x_simd.h")]
		private static extern void Load3xVectorAndUnzip128(Vector128<ulong> mask, ulong* address, Vector128<ulong>* value1, Vector128<ulong>* value2, Vector128<ulong>* value3);

		public static (Vector<ushort> Value1, Vector<ushort> Value2, Vector<ushort> Value3) Load3xVectorAndUnzip(Vector<ushort> mask, ushort* address)
		{
			Vector128<ushort> value1, value2, value3;
			Load3xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld3_u16", Header = "il2x_simd.h")]
		private static extern void Load3xVectorAndUnzip128(Vector128<ushort> mask, ushort* address, Vector128<ushort>* value1, Vector128<ushort>* value2, Vector128<ushort>* value3);

		public static (Vector<byte> Value1, Vector<byte> Value2, Vector<byte> Value3, Vector<byte> Value4) Load4xVectorAndUnzip(Vector<byte> mask, byte* address)
		{
			Vector128<byte> value1, value2, value3, value4;
			Load4xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3, &value4);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector(), value4.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld4_u8", Header = "il2x_simd.h")]
		private static extern void Load4xVectorAndUnzip128(Vector128<byte> mask, byte* address, Vector128<byte>* value1, Vector128<byte>* value2, Vector128<byte>* value3, Vector128<byte>* value4);

		public static (Vector<double> Value1, Vector<double> Value2, Vector<double> Value3, Vector<double> Value4) Load4xVectorAndUnzip(Vector<double> mask, double* address)
		{
			Vector128<double> value1, value2, value3, value4;
			Load4xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3, &value4);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector(), value4.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld4_f64", Header = "il2x_simd.h")]
		private static extern void Load4xVectorAndUnzip128(Vector128<double> mask, double* address, Vector128<double>* value1, Vector128<double>* value2, Vector128<double>* value3, Vector128<double>* value4);

		public static (Vector<float> Value1, Vector<float> Value2, Vector<float> Value3, Vector<float> Value4) Load4xVectorAndUnzip(Vector<float> mask, float* address)
		{
			Vector128<float> value1, value2, value3, value4;
			Load4xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3, &value4);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector(), value4.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld4_f32", Header = "il2x_simd.h")]
		private static extern void Load4xVectorAndUnzip128(Vector128<float> mask, float* address, Vector128<float>* value1, Vector128<float>* value2, Vector128<float>* value3, Vector128<float>* value4);

		public static (Vector<int> Value1, Vector<int> Value2, Vector<int> Value3, Vector<int> Value4) Load4xVectorAndUnzip(Vector<int> mask, int* address)
		{
			Vector128<int> value1, value2, value3, value4;
			Load4xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3, &value4);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector(), value4.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld4_s32", Header = "il2x_simd.h")]
		private static extern void Load4xVectorAndUnzip128(Vector128<int> mask, int* address, Vector128<int>* value1, Vector128<int>* value2, Vector128<int>* value3, Vector128<int>* value4);

		public static (Vector<long> Value1, Vector<long> Value2, Vector<long> Value3, Vector<long> Value4) Load4xVectorAndUnzip(Vector<long> mask, long* address)
		{
			Vector128<long> value1, value2, value3, value4;
			Load4xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3, &value4);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector(), value4.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld4_s64", Header = "il2x_simd.h")]
		private static extern void Load4xVectorAndUnzip128(Vector128<long> mask, long* address, Vector128<long>* value1, Vector128<long>* value2, Vector128<long>* value3, Vector128<long>* value4);

		public static (Vector<sbyte> Value1, Vector<sbyte> Value2, Vector<sbyte> Value3, Vector<sbyte> Value4) Load4xVectorAndUnzip(Vector<sbyte> mask, sbyte* address)
		{
			Vector128<sbyte> value1, value2, value3, value4;
			Load4xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3, &value4);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector(), value4.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld4_s8", Header = "il2x_simd.h")]
		private static extern void Load4xVectorAndUnzip128(Vector128<sbyte> mask, sbyte* address, Vector128<sbyte>* value1, Vector128<sbyte>* value2, Vector128<sbyte>* value3, Vector128<sbyte>* value4);

		public static (Vector<short> Value1, Vector<short> Value2, Vector<short> Value3, Vector<short> Value4) Load4xVectorAndUnzip(Vector<short> mask, short* address)
		{
			Vector128<short> value1, value2, value3, value4;
			Load4xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3, &value4);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector(), value4.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld4_s16", Header = "il2x_simd.h")]
		private static extern void Load4xVectorAndUnzip128(Vector128<short> mask, short* address, Vector128<short>* value1, Vector128<short>* value2, Vector128<short>* value3, Vector128<short>* value4);

		public static (Vector<uint> Value1, Vector<uint> Value2, Vector<uint> Value3, Vector<uint> Value4) Load4xVectorAndUnzip(Vector<uint> mask, uint* address)
		{
			Vector128<uint> value1, value2, value3, value4;
			Load4xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3, &value4);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector(), value4.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld4_u32", Header = "il2x_simd.h")]
		private static extern void Load4xVectorAndUnzip128(Vector128<uint> mask, uint* address, Vector128<uint>* value1, Vector128<uint>* value2, Vector128<uint>* value3, Vector128<uint>* value4);

		public static (Vector<ulong> Value1, Vector<ulong> Value2, Vector<ulong> Value3, Vector<ulong> Value4) Load4xVectorAndUnzip(Vector<ulong> mask, ulong* address)
		{
			Vector128<ulong> value1, value2, value3, value4;
			Load4xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3, &value4);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector(), value4.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld4_u64", Header = "il2x_simd.h")]
		private static extern void Load4xVectorAndUnzip128(Vector128<ulong> mask, ulong* address, Vector128<ulong>* value1, Vector128<ulong>* value2, Vector128<ulong>* value3, Vector128<ulong>* value4);

		public static (Vector<ushort> Value1, Vector<ushort> Value2, Vector<ushort> Value3, Vector<ushort> Value4) Load4xVectorAndUnzip(Vector<ushort> mask, ushort* address)
		{
			Vector128<ushort> value1, value2, value3, value4;
			Load4xVectorAndUnzip128(mask.AsVector128(), address, &value1, &value2, &value3, &value4);
			return (value1.AsVector(), value2.AsVector(), value3.AsVector(), value4.AsVector());
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ld4_u16", Header = "il2x_simd.h")]
		private static extern void Load4xVectorAndUnzip128(Vector128<ushort> mask, ushort* address, Vector128<ushort>* value1, Vector128<ushort>* value2, Vector128<ushort>* value3, Vector128<ushort>* value4);

		public static Vector<byte> LoadVector128AndReplicateToVector(Vector<byte> mask, byte* address) => LoadVector128AndReplicateToVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVector128AndReplicateToVector_u8_pu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> LoadVector128AndReplicateToVector128(Vector128<byte> mask, byte* address);

		public static Vector<double> LoadVector128AndReplicateToVector(Vector<double> mask, double* address) => LoadVector128AndReplicateToVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVector128AndReplicateToVector_f64_pf64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> LoadVector128AndReplicateToVector128(Vector128<double> mask, double* address);

		public static Vector<float> LoadVector128AndReplicateToVector(Vector<float> mask, float* address) => LoadVector128AndReplicateToVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVector128AndReplicateToVector_f32_pf32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> LoadVector128AndReplicateToVector128(Vector128<float> mask, float* address);

		public static Vector<int> LoadVector128AndReplicateToVector(Vector<int> mask, int* address) => LoadVector128AndReplicateToVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVector128AndReplicateToVector_s32_ps32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVector128AndReplicateToVector128(Vector128<int> mask, int* address);

		public static Vector<long> LoadVector128AndReplicateToVector(Vector<long> mask, long* address) => LoadVector128AndReplicateToVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVector128AndReplicateToVector_s64_ps64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVector128AndReplicateToVector128(Vector128<long> mask, long* address);

		public static Vector<sbyte> LoadVector128AndReplicateToVector(Vector<sbyte> mask, sbyte* address) => LoadVector128AndReplicateToVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVector128AndReplicateToVector_s8_ps8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> LoadVector128AndReplicateToVector128(Vector128<sbyte> mask, sbyte* address);

		public static Vector<short> LoadVector128AndReplicateToVector(Vector<short> mask, short* address) => LoadVector128AndReplicateToVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVector128AndReplicateToVector_s16_ps16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> LoadVector128AndReplicateToVector128(Vector128<short> mask, short* address);

		public static Vector<uint> LoadVector128AndReplicateToVector(Vector<uint> mask, uint* address) => LoadVector128AndReplicateToVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVector128AndReplicateToVector_u32_pu32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVector128AndReplicateToVector128(Vector128<uint> mask, uint* address);

		public static Vector<ulong> LoadVector128AndReplicateToVector(Vector<ulong> mask, ulong* address) => LoadVector128AndReplicateToVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVector128AndReplicateToVector_u64_pu64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVector128AndReplicateToVector128(Vector128<ulong> mask, ulong* address);

		public static Vector<ushort> LoadVector128AndReplicateToVector(Vector<ushort> mask, ushort* address) => LoadVector128AndReplicateToVector128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVector128AndReplicateToVector_u16_pu16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LoadVector128AndReplicateToVector128(Vector128<ushort> mask, ushort* address);

		public static Vector<short> LoadVectorByteNonFaultingZeroExtendToInt16(Vector<short> mask, byte* address) => LoadVectorByteNonFaultingZeroExtendToInt16128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteNonFaultingZeroExtendToInt16_s16_pu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> LoadVectorByteNonFaultingZeroExtendToInt16128(Vector128<short> mask, byte* address);

		public static Vector<int> LoadVectorByteNonFaultingZeroExtendToInt32(Vector<int> mask, byte* address) => LoadVectorByteNonFaultingZeroExtendToInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteNonFaultingZeroExtendToInt32_s32_pu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorByteNonFaultingZeroExtendToInt32128(Vector128<int> mask, byte* address);

		public static Vector<long> LoadVectorByteNonFaultingZeroExtendToInt64(Vector<long> mask, byte* address) => LoadVectorByteNonFaultingZeroExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteNonFaultingZeroExtendToInt64_s64_pu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorByteNonFaultingZeroExtendToInt64128(Vector128<long> mask, byte* address);

		public static Vector<ushort> LoadVectorByteNonFaultingZeroExtendToUInt16(Vector<ushort> mask, byte* address) => LoadVectorByteNonFaultingZeroExtendToUInt16128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteNonFaultingZeroExtendToUInt16_u16_pu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LoadVectorByteNonFaultingZeroExtendToUInt16128(Vector128<ushort> mask, byte* address);

		public static Vector<uint> LoadVectorByteNonFaultingZeroExtendToUInt32(Vector<uint> mask, byte* address) => LoadVectorByteNonFaultingZeroExtendToUInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteNonFaultingZeroExtendToUInt32_u32_pu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorByteNonFaultingZeroExtendToUInt32128(Vector128<uint> mask, byte* address);

		public static Vector<ulong> LoadVectorByteNonFaultingZeroExtendToUInt64(Vector<ulong> mask, byte* address) => LoadVectorByteNonFaultingZeroExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteNonFaultingZeroExtendToUInt64_u64_pu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorByteNonFaultingZeroExtendToUInt64128(Vector128<ulong> mask, byte* address);

		public static Vector<int> LoadVectorByteZeroExtendFirstFaulting(Vector<int> mask, byte* address) => LoadVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendFirstFaulting_s32_pu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorByteZeroExtendFirstFaulting128(Vector128<int> mask, byte* address);

		public static Vector<long> LoadVectorByteZeroExtendFirstFaulting(Vector<long> mask, byte* address) => LoadVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendFirstFaulting_s64_pu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorByteZeroExtendFirstFaulting128(Vector128<long> mask, byte* address);

		public static Vector<short> LoadVectorByteZeroExtendFirstFaulting(Vector<short> mask, byte* address) => LoadVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendFirstFaulting_s16_pu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> LoadVectorByteZeroExtendFirstFaulting128(Vector128<short> mask, byte* address);

		public static Vector<uint> LoadVectorByteZeroExtendFirstFaulting(Vector<uint> mask, byte* address) => LoadVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendFirstFaulting_u32_pu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorByteZeroExtendFirstFaulting128(Vector128<uint> mask, byte* address);

		public static Vector<ulong> LoadVectorByteZeroExtendFirstFaulting(Vector<ulong> mask, byte* address) => LoadVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendFirstFaulting_u64_pu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorByteZeroExtendFirstFaulting128(Vector128<ulong> mask, byte* address);

		public static Vector<ushort> LoadVectorByteZeroExtendFirstFaulting(Vector<ushort> mask, byte* address) => LoadVectorByteZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendFirstFaulting_u16_pu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LoadVectorByteZeroExtendFirstFaulting128(Vector128<ushort> mask, byte* address);

		public static Vector<short> LoadVectorByteZeroExtendToInt16(Vector<short> mask, byte* address) => LoadVectorByteZeroExtendToInt16128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendToInt16_s16_pu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> LoadVectorByteZeroExtendToInt16128(Vector128<short> mask, byte* address);

		public static Vector<int> LoadVectorByteZeroExtendToInt32(Vector<int> mask, byte* address) => LoadVectorByteZeroExtendToInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendToInt32_s32_pu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorByteZeroExtendToInt32128(Vector128<int> mask, byte* address);

		public static Vector<long> LoadVectorByteZeroExtendToInt64(Vector<long> mask, byte* address) => LoadVectorByteZeroExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendToInt64_s64_pu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorByteZeroExtendToInt64128(Vector128<long> mask, byte* address);

		public static Vector<ushort> LoadVectorByteZeroExtendToUInt16(Vector<ushort> mask, byte* address) => LoadVectorByteZeroExtendToUInt16128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendToUInt16_u16_pu8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LoadVectorByteZeroExtendToUInt16128(Vector128<ushort> mask, byte* address);

		public static Vector<uint> LoadVectorByteZeroExtendToUInt32(Vector<uint> mask, byte* address) => LoadVectorByteZeroExtendToUInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendToUInt32_u32_pu8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorByteZeroExtendToUInt32128(Vector128<uint> mask, byte* address);

		public static Vector<ulong> LoadVectorByteZeroExtendToUInt64(Vector<ulong> mask, byte* address) => LoadVectorByteZeroExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorByteZeroExtendToUInt64_u64_pu8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorByteZeroExtendToUInt64128(Vector128<ulong> mask, byte* address);

		public static Vector<byte> LoadVectorFirstFaulting(Vector<byte> mask, byte* address) => LoadVectorFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorFirstFaulting_u8_pu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> LoadVectorFirstFaulting128(Vector128<byte> mask, byte* address);

		public static Vector<double> LoadVectorFirstFaulting(Vector<double> mask, double* address) => LoadVectorFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorFirstFaulting_f64_pf64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> LoadVectorFirstFaulting128(Vector128<double> mask, double* address);

		public static Vector<float> LoadVectorFirstFaulting(Vector<float> mask, float* address) => LoadVectorFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorFirstFaulting_f32_pf32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> LoadVectorFirstFaulting128(Vector128<float> mask, float* address);

		public static Vector<int> LoadVectorFirstFaulting(Vector<int> mask, int* address) => LoadVectorFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorFirstFaulting_s32_ps32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorFirstFaulting128(Vector128<int> mask, int* address);

		public static Vector<long> LoadVectorFirstFaulting(Vector<long> mask, long* address) => LoadVectorFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorFirstFaulting_s64_ps64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorFirstFaulting128(Vector128<long> mask, long* address);

		public static Vector<sbyte> LoadVectorFirstFaulting(Vector<sbyte> mask, sbyte* address) => LoadVectorFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorFirstFaulting_s8_ps8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> LoadVectorFirstFaulting128(Vector128<sbyte> mask, sbyte* address);

		public static Vector<short> LoadVectorFirstFaulting(Vector<short> mask, short* address) => LoadVectorFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorFirstFaulting_s16_ps16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> LoadVectorFirstFaulting128(Vector128<short> mask, short* address);

		public static Vector<uint> LoadVectorFirstFaulting(Vector<uint> mask, uint* address) => LoadVectorFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorFirstFaulting_u32_pu32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorFirstFaulting128(Vector128<uint> mask, uint* address);

		public static Vector<ulong> LoadVectorFirstFaulting(Vector<ulong> mask, ulong* address) => LoadVectorFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorFirstFaulting_u64_pu64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorFirstFaulting128(Vector128<ulong> mask, ulong* address);

		public static Vector<ushort> LoadVectorFirstFaulting(Vector<ushort> mask, ushort* address) => LoadVectorFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorFirstFaulting_u16_pu16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LoadVectorFirstFaulting128(Vector128<ushort> mask, ushort* address);

		public static Vector<int> LoadVectorInt16NonFaultingSignExtendToInt32(Vector<int> mask, short* address) => LoadVectorInt16NonFaultingSignExtendToInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16NonFaultingSignExtendToInt32_s32_ps16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorInt16NonFaultingSignExtendToInt32128(Vector128<int> mask, short* address);

		public static Vector<long> LoadVectorInt16NonFaultingSignExtendToInt64(Vector<long> mask, short* address) => LoadVectorInt16NonFaultingSignExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16NonFaultingSignExtendToInt64_s64_ps16_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorInt16NonFaultingSignExtendToInt64128(Vector128<long> mask, short* address);

		public static Vector<uint> LoadVectorInt16NonFaultingSignExtendToUInt32(Vector<uint> mask, short* address) => LoadVectorInt16NonFaultingSignExtendToUInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16NonFaultingSignExtendToUInt32_u32_ps16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorInt16NonFaultingSignExtendToUInt32128(Vector128<uint> mask, short* address);

		public static Vector<ulong> LoadVectorInt16NonFaultingSignExtendToUInt64(Vector<ulong> mask, short* address) => LoadVectorInt16NonFaultingSignExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16NonFaultingSignExtendToUInt64_u64_ps16_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorInt16NonFaultingSignExtendToUInt64128(Vector128<ulong> mask, short* address);

		public static Vector<int> LoadVectorInt16SignExtendFirstFaulting(Vector<int> mask, short* address) => LoadVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16SignExtendFirstFaulting_s32_ps16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorInt16SignExtendFirstFaulting128(Vector128<int> mask, short* address);

		public static Vector<long> LoadVectorInt16SignExtendFirstFaulting(Vector<long> mask, short* address) => LoadVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16SignExtendFirstFaulting_s64_ps16_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorInt16SignExtendFirstFaulting128(Vector128<long> mask, short* address);

		public static Vector<uint> LoadVectorInt16SignExtendFirstFaulting(Vector<uint> mask, short* address) => LoadVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16SignExtendFirstFaulting_u32_ps16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorInt16SignExtendFirstFaulting128(Vector128<uint> mask, short* address);

		public static Vector<ulong> LoadVectorInt16SignExtendFirstFaulting(Vector<ulong> mask, short* address) => LoadVectorInt16SignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16SignExtendFirstFaulting_u64_ps16_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorInt16SignExtendFirstFaulting128(Vector128<ulong> mask, short* address);

		public static Vector<int> LoadVectorInt16SignExtendToInt32(Vector<int> mask, short* address) => LoadVectorInt16SignExtendToInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16SignExtendToInt32_s32_ps16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorInt16SignExtendToInt32128(Vector128<int> mask, short* address);

		public static Vector<long> LoadVectorInt16SignExtendToInt64(Vector<long> mask, short* address) => LoadVectorInt16SignExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16SignExtendToInt64_s64_ps16_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorInt16SignExtendToInt64128(Vector128<long> mask, short* address);

		public static Vector<uint> LoadVectorInt16SignExtendToUInt32(Vector<uint> mask, short* address) => LoadVectorInt16SignExtendToUInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16SignExtendToUInt32_u32_ps16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorInt16SignExtendToUInt32128(Vector128<uint> mask, short* address);

		public static Vector<ulong> LoadVectorInt16SignExtendToUInt64(Vector<ulong> mask, short* address) => LoadVectorInt16SignExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt16SignExtendToUInt64_u64_ps16_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorInt16SignExtendToUInt64128(Vector128<ulong> mask, short* address);

		public static Vector<long> LoadVectorInt32NonFaultingSignExtendToInt64(Vector<long> mask, int* address) => LoadVectorInt32NonFaultingSignExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt32NonFaultingSignExtendToInt64_s64_ps32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorInt32NonFaultingSignExtendToInt64128(Vector128<long> mask, int* address);

		public static Vector<ulong> LoadVectorInt32NonFaultingSignExtendToUInt64(Vector<ulong> mask, int* address) => LoadVectorInt32NonFaultingSignExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt32NonFaultingSignExtendToUInt64_u64_ps32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorInt32NonFaultingSignExtendToUInt64128(Vector128<ulong> mask, int* address);

		public static Vector<long> LoadVectorInt32SignExtendFirstFaulting(Vector<long> mask, int* address) => LoadVectorInt32SignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt32SignExtendFirstFaulting_s64_ps32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorInt32SignExtendFirstFaulting128(Vector128<long> mask, int* address);

		public static Vector<ulong> LoadVectorInt32SignExtendFirstFaulting(Vector<ulong> mask, int* address) => LoadVectorInt32SignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt32SignExtendFirstFaulting_u64_ps32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorInt32SignExtendFirstFaulting128(Vector128<ulong> mask, int* address);

		public static Vector<long> LoadVectorInt32SignExtendToInt64(Vector<long> mask, int* address) => LoadVectorInt32SignExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt32SignExtendToInt64_s64_ps32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorInt32SignExtendToInt64128(Vector128<long> mask, int* address);

		public static Vector<ulong> LoadVectorInt32SignExtendToUInt64(Vector<ulong> mask, int* address) => LoadVectorInt32SignExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorInt32SignExtendToUInt64_u64_ps32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorInt32SignExtendToUInt64128(Vector128<ulong> mask, int* address);

		public static Vector<byte> LoadVectorNonFaulting(Vector<byte> mask, byte* address) => LoadVectorNonFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorNonFaulting_u8_pu8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> LoadVectorNonFaulting128(Vector128<byte> mask, byte* address);

		public static Vector<double> LoadVectorNonFaulting(Vector<double> mask, double* address) => LoadVectorNonFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorNonFaulting_f64_pf64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> LoadVectorNonFaulting128(Vector128<double> mask, double* address);

		public static Vector<float> LoadVectorNonFaulting(Vector<float> mask, float* address) => LoadVectorNonFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorNonFaulting_f32_pf32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> LoadVectorNonFaulting128(Vector128<float> mask, float* address);

		public static Vector<int> LoadVectorNonFaulting(Vector<int> mask, int* address) => LoadVectorNonFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorNonFaulting_s32_ps32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorNonFaulting128(Vector128<int> mask, int* address);

		public static Vector<long> LoadVectorNonFaulting(Vector<long> mask, long* address) => LoadVectorNonFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorNonFaulting_s64_ps64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorNonFaulting128(Vector128<long> mask, long* address);

		public static Vector<sbyte> LoadVectorNonFaulting(Vector<sbyte> mask, sbyte* address) => LoadVectorNonFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorNonFaulting_s8_ps8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> LoadVectorNonFaulting128(Vector128<sbyte> mask, sbyte* address);

		public static Vector<short> LoadVectorNonFaulting(Vector<short> mask, short* address) => LoadVectorNonFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorNonFaulting_s16_ps16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> LoadVectorNonFaulting128(Vector128<short> mask, short* address);

		public static Vector<uint> LoadVectorNonFaulting(Vector<uint> mask, uint* address) => LoadVectorNonFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorNonFaulting_u32_pu32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorNonFaulting128(Vector128<uint> mask, uint* address);

		public static Vector<ulong> LoadVectorNonFaulting(Vector<ulong> mask, ulong* address) => LoadVectorNonFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorNonFaulting_u64_pu64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorNonFaulting128(Vector128<ulong> mask, ulong* address);

		public static Vector<ushort> LoadVectorNonFaulting(Vector<ushort> mask, ushort* address) => LoadVectorNonFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorNonFaulting_u16_pu16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LoadVectorNonFaulting128(Vector128<ushort> mask, ushort* address);

		public static Vector<short> LoadVectorSByteNonFaultingSignExtendToInt16(Vector<short> mask, sbyte* address) => LoadVectorSByteNonFaultingSignExtendToInt16128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteNonFaultingSignExtendToInt16_s16_ps8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> LoadVectorSByteNonFaultingSignExtendToInt16128(Vector128<short> mask, sbyte* address);

		public static Vector<int> LoadVectorSByteNonFaultingSignExtendToInt32(Vector<int> mask, sbyte* address) => LoadVectorSByteNonFaultingSignExtendToInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteNonFaultingSignExtendToInt32_s32_ps8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorSByteNonFaultingSignExtendToInt32128(Vector128<int> mask, sbyte* address);

		public static Vector<long> LoadVectorSByteNonFaultingSignExtendToInt64(Vector<long> mask, sbyte* address) => LoadVectorSByteNonFaultingSignExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteNonFaultingSignExtendToInt64_s64_ps8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorSByteNonFaultingSignExtendToInt64128(Vector128<long> mask, sbyte* address);

		public static Vector<ushort> LoadVectorSByteNonFaultingSignExtendToUInt16(Vector<ushort> mask, sbyte* address) => LoadVectorSByteNonFaultingSignExtendToUInt16128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteNonFaultingSignExtendToUInt16_u16_ps8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LoadVectorSByteNonFaultingSignExtendToUInt16128(Vector128<ushort> mask, sbyte* address);

		public static Vector<uint> LoadVectorSByteNonFaultingSignExtendToUInt32(Vector<uint> mask, sbyte* address) => LoadVectorSByteNonFaultingSignExtendToUInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteNonFaultingSignExtendToUInt32_u32_ps8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorSByteNonFaultingSignExtendToUInt32128(Vector128<uint> mask, sbyte* address);

		public static Vector<ulong> LoadVectorSByteNonFaultingSignExtendToUInt64(Vector<ulong> mask, sbyte* address) => LoadVectorSByteNonFaultingSignExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteNonFaultingSignExtendToUInt64_u64_ps8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorSByteNonFaultingSignExtendToUInt64128(Vector128<ulong> mask, sbyte* address);

		public static Vector<int> LoadVectorSByteSignExtendFirstFaulting(Vector<int> mask, sbyte* address) => LoadVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendFirstFaulting_s32_ps8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorSByteSignExtendFirstFaulting128(Vector128<int> mask, sbyte* address);

		public static Vector<long> LoadVectorSByteSignExtendFirstFaulting(Vector<long> mask, sbyte* address) => LoadVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendFirstFaulting_s64_ps8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorSByteSignExtendFirstFaulting128(Vector128<long> mask, sbyte* address);

		public static Vector<short> LoadVectorSByteSignExtendFirstFaulting(Vector<short> mask, sbyte* address) => LoadVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendFirstFaulting_s16_ps8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> LoadVectorSByteSignExtendFirstFaulting128(Vector128<short> mask, sbyte* address);

		public static Vector<uint> LoadVectorSByteSignExtendFirstFaulting(Vector<uint> mask, sbyte* address) => LoadVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendFirstFaulting_u32_ps8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorSByteSignExtendFirstFaulting128(Vector128<uint> mask, sbyte* address);

		public static Vector<ulong> LoadVectorSByteSignExtendFirstFaulting(Vector<ulong> mask, sbyte* address) => LoadVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendFirstFaulting_u64_ps8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorSByteSignExtendFirstFaulting128(Vector128<ulong> mask, sbyte* address);

		public static Vector<ushort> LoadVectorSByteSignExtendFirstFaulting(Vector<ushort> mask, sbyte* address) => LoadVectorSByteSignExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendFirstFaulting_u16_ps8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LoadVectorSByteSignExtendFirstFaulting128(Vector128<ushort> mask, sbyte* address);

		public static Vector<short> LoadVectorSByteSignExtendToInt16(Vector<short> mask, sbyte* address) => LoadVectorSByteSignExtendToInt16128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendToInt16_s16_ps8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> LoadVectorSByteSignExtendToInt16128(Vector128<short> mask, sbyte* address);

		public static Vector<int> LoadVectorSByteSignExtendToInt32(Vector<int> mask, sbyte* address) => LoadVectorSByteSignExtendToInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendToInt32_s32_ps8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorSByteSignExtendToInt32128(Vector128<int> mask, sbyte* address);

		public static Vector<long> LoadVectorSByteSignExtendToInt64(Vector<long> mask, sbyte* address) => LoadVectorSByteSignExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendToInt64_s64_ps8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorSByteSignExtendToInt64128(Vector128<long> mask, sbyte* address);

		public static Vector<ushort> LoadVectorSByteSignExtendToUInt16(Vector<ushort> mask, sbyte* address) => LoadVectorSByteSignExtendToUInt16128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendToUInt16_u16_ps8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> LoadVectorSByteSignExtendToUInt16128(Vector128<ushort> mask, sbyte* address);

		public static Vector<uint> LoadVectorSByteSignExtendToUInt32(Vector<uint> mask, sbyte* address) => LoadVectorSByteSignExtendToUInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendToUInt32_u32_ps8_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorSByteSignExtendToUInt32128(Vector128<uint> mask, sbyte* address);

		public static Vector<ulong> LoadVectorSByteSignExtendToUInt64(Vector<ulong> mask, sbyte* address) => LoadVectorSByteSignExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorSByteSignExtendToUInt64_u64_ps8_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorSByteSignExtendToUInt64128(Vector128<ulong> mask, sbyte* address);

		public static Vector<int> LoadVectorUInt16NonFaultingZeroExtendToInt32(Vector<int> mask, ushort* address) => LoadVectorUInt16NonFaultingZeroExtendToInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16NonFaultingZeroExtendToInt32_s32_pu16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorUInt16NonFaultingZeroExtendToInt32128(Vector128<int> mask, ushort* address);

		public static Vector<long> LoadVectorUInt16NonFaultingZeroExtendToInt64(Vector<long> mask, ushort* address) => LoadVectorUInt16NonFaultingZeroExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16NonFaultingZeroExtendToInt64_s64_pu16_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorUInt16NonFaultingZeroExtendToInt64128(Vector128<long> mask, ushort* address);

		public static Vector<uint> LoadVectorUInt16NonFaultingZeroExtendToUInt32(Vector<uint> mask, ushort* address) => LoadVectorUInt16NonFaultingZeroExtendToUInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16NonFaultingZeroExtendToUInt32_u32_pu16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorUInt16NonFaultingZeroExtendToUInt32128(Vector128<uint> mask, ushort* address);

		public static Vector<ulong> LoadVectorUInt16NonFaultingZeroExtendToUInt64(Vector<ulong> mask, ushort* address) => LoadVectorUInt16NonFaultingZeroExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16NonFaultingZeroExtendToUInt64_u64_pu16_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorUInt16NonFaultingZeroExtendToUInt64128(Vector128<ulong> mask, ushort* address);

		public static Vector<int> LoadVectorUInt16ZeroExtendFirstFaulting(Vector<int> mask, ushort* address) => LoadVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16ZeroExtendFirstFaulting_s32_pu16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorUInt16ZeroExtendFirstFaulting128(Vector128<int> mask, ushort* address);

		public static Vector<long> LoadVectorUInt16ZeroExtendFirstFaulting(Vector<long> mask, ushort* address) => LoadVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16ZeroExtendFirstFaulting_s64_pu16_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorUInt16ZeroExtendFirstFaulting128(Vector128<long> mask, ushort* address);

		public static Vector<uint> LoadVectorUInt16ZeroExtendFirstFaulting(Vector<uint> mask, ushort* address) => LoadVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16ZeroExtendFirstFaulting_u32_pu16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorUInt16ZeroExtendFirstFaulting128(Vector128<uint> mask, ushort* address);

		public static Vector<ulong> LoadVectorUInt16ZeroExtendFirstFaulting(Vector<ulong> mask, ushort* address) => LoadVectorUInt16ZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16ZeroExtendFirstFaulting_u64_pu16_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorUInt16ZeroExtendFirstFaulting128(Vector128<ulong> mask, ushort* address);

		public static Vector<int> LoadVectorUInt16ZeroExtendToInt32(Vector<int> mask, ushort* address) => LoadVectorUInt16ZeroExtendToInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16ZeroExtendToInt32_s32_pu16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> LoadVectorUInt16ZeroExtendToInt32128(Vector128<int> mask, ushort* address);

		public static Vector<long> LoadVectorUInt16ZeroExtendToInt64(Vector<long> mask, ushort* address) => LoadVectorUInt16ZeroExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16ZeroExtendToInt64_s64_pu16_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorUInt16ZeroExtendToInt64128(Vector128<long> mask, ushort* address);

		public static Vector<uint> LoadVectorUInt16ZeroExtendToUInt32(Vector<uint> mask, ushort* address) => LoadVectorUInt16ZeroExtendToUInt32128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16ZeroExtendToUInt32_u32_pu16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> LoadVectorUInt16ZeroExtendToUInt32128(Vector128<uint> mask, ushort* address);

		public static Vector<ulong> LoadVectorUInt16ZeroExtendToUInt64(Vector<ulong> mask, ushort* address) => LoadVectorUInt16ZeroExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt16ZeroExtendToUInt64_u64_pu16_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorUInt16ZeroExtendToUInt64128(Vector128<ulong> mask, ushort* address);

		public static Vector<long> LoadVectorUInt32NonFaultingZeroExtendToInt64(Vector<long> mask, uint* address) => LoadVectorUInt32NonFaultingZeroExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt32NonFaultingZeroExtendToInt64_s64_pu32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorUInt32NonFaultingZeroExtendToInt64128(Vector128<long> mask, uint* address);

		public static Vector<ulong> LoadVectorUInt32NonFaultingZeroExtendToUInt64(Vector<ulong> mask, uint* address) => LoadVectorUInt32NonFaultingZeroExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt32NonFaultingZeroExtendToUInt64_u64_pu32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorUInt32NonFaultingZeroExtendToUInt64128(Vector128<ulong> mask, uint* address);

		public static Vector<long> LoadVectorUInt32ZeroExtendFirstFaulting(Vector<long> mask, uint* address) => LoadVectorUInt32ZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt32ZeroExtendFirstFaulting_s64_pu32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorUInt32ZeroExtendFirstFaulting128(Vector128<long> mask, uint* address);

		public static Vector<ulong> LoadVectorUInt32ZeroExtendFirstFaulting(Vector<ulong> mask, uint* address) => LoadVectorUInt32ZeroExtendFirstFaulting128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt32ZeroExtendFirstFaulting_u64_pu32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorUInt32ZeroExtendFirstFaulting128(Vector128<ulong> mask, uint* address);

		public static Vector<long> LoadVectorUInt32ZeroExtendToInt64(Vector<long> mask, uint* address) => LoadVectorUInt32ZeroExtendToInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt32ZeroExtendToInt64_s64_pu32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> LoadVectorUInt32ZeroExtendToInt64128(Vector128<long> mask, uint* address);

		public static Vector<ulong> LoadVectorUInt32ZeroExtendToUInt64(Vector<ulong> mask, uint* address) => LoadVectorUInt32ZeroExtendToUInt64128(mask.AsVector128(), address).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_LoadVectorUInt32ZeroExtendToUInt64_u64_pu32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> LoadVectorUInt32ZeroExtendToUInt64128(Vector128<ulong> mask, uint* address);

		public static Vector<double> MultiplyAddRotateComplex(Vector<double> addend, Vector<double> left, Vector<double> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_MultiplyAddRotateComplex_f64_f64_f64_nu8_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MultiplyAddRotateComplex128(Vector128<double> addend, Vector128<double> left, Vector128<double> right, int rotation);

		public static Vector<float> MultiplyAddRotateComplex(Vector<float> addend, Vector<float> left, Vector<float> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplex128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_MultiplyAddRotateComplex_f32_f32_f32_nu8_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MultiplyAddRotateComplex128(Vector128<float> addend, Vector128<float> left, Vector128<float> right, int rotation);

		public static Vector<float> MultiplyAddRotateComplexBySelectedScalar(Vector<float> addend, Vector<float> left, Vector<float> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(1))] byte rightIndex, [ConstantExpected(Min = (byte)(0), Max = (byte)(3))] byte rotation)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			if (rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
			return MultiplyAddRotateComplexBySelectedScalar128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex, rotation).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_MultiplyAddRotateComplexBySelectedScalar_f32_f32_f32_nu8_nu8_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MultiplyAddRotateComplexBySelectedScalar128(Vector128<float> addend, Vector128<float> left, Vector128<float> right, int rightIndex, int rotation);

		public static Vector<double> MultiplyBySelectedScalar(Vector<double> left, Vector<double> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 1) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_MultiplyBySelectedScalar_f64_f64_nu8_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MultiplyBySelectedScalar128(Vector128<double> left, Vector128<double> right, int rightIndex);

		public static Vector<float> MultiplyBySelectedScalar(Vector<float> left, Vector<float> right, [ConstantExpected] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyBySelectedScalar128(left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_MultiplyBySelectedScalar_f32_f32_nu8_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MultiplyBySelectedScalar128(Vector128<float> left, Vector128<float> right, int rightIndex);

		public static Vector<double> MultiplyExtended(Vector<double> left, Vector<double> right) => MultiplyExtended128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_MultiplyExtended_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> MultiplyExtended128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> MultiplyExtended(Vector<float> left, Vector<float> right) => MultiplyExtended128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_MultiplyExtended_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MultiplyExtended128(Vector128<float> left, Vector128<float> right);

		public static Vector<byte> PopCount(Vector<byte> value) => PopCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_PopCount_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> PopCount128(Vector128<byte> value);

		public static Vector<ulong> PopCount(Vector<double> value) => PopCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_PopCount_f64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> PopCount128(Vector128<double> value);

		public static Vector<uint> PopCount(Vector<float> value) => PopCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_PopCount_f32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> PopCount128(Vector128<float> value);

		public static Vector<uint> PopCount(Vector<int> value) => PopCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_PopCount_s32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> PopCount128(Vector128<int> value);

		public static Vector<ulong> PopCount(Vector<long> value) => PopCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_PopCount_s64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> PopCount128(Vector128<long> value);

		public static Vector<byte> PopCount(Vector<sbyte> value) => PopCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_PopCount_s8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> PopCount128(Vector128<sbyte> value);

		public static Vector<ushort> PopCount(Vector<short> value) => PopCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_PopCount_s16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> PopCount128(Vector128<short> value);

		public static Vector<uint> PopCount(Vector<uint> value) => PopCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_PopCount_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> PopCount128(Vector128<uint> value);

		public static Vector<ulong> PopCount(Vector<ulong> value) => PopCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_PopCount_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> PopCount128(Vector128<ulong> value);

		public static Vector<ushort> PopCount(Vector<ushort> value) => PopCount128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_PopCount_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> PopCount128(Vector128<ushort> value);

		public static void Prefetch16Bit(Vector<ushort> mask, void* address, [ConstantExpected] SvePrefetchType prefetchType) => Prefetch16Bit128(mask.AsVector128(), address, (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_Prefetch16Bit_u16_pv_i_rv", Header = "il2x_simd.h")]
		private static extern void Prefetch16Bit128(Vector128<ushort> mask, void* address, int prefetchType);

		public static void Prefetch32Bit(Vector<uint> mask, void* address, [ConstantExpected] SvePrefetchType prefetchType) => Prefetch32Bit128(mask.AsVector128(), address, (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_Prefetch32Bit_u32_pv_i_rv", Header = "il2x_simd.h")]
		private static extern void Prefetch32Bit128(Vector128<uint> mask, void* address, int prefetchType);

		public static void Prefetch64Bit(Vector<ulong> mask, void* address, [ConstantExpected] SvePrefetchType prefetchType) => Prefetch64Bit128(mask.AsVector128(), address, (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_Prefetch64Bit_u64_pv_i_rv", Header = "il2x_simd.h")]
		private static extern void Prefetch64Bit128(Vector128<ulong> mask, void* address, int prefetchType);

		public static void Prefetch8Bit(Vector<byte> mask, void* address, [ConstantExpected] SvePrefetchType prefetchType) => Prefetch8Bit128(mask.AsVector128(), address, (int)prefetchType);
		[NativeExtern(NativeTarget.C, "il2x_svx_Prefetch8Bit_u8_pv_i_rv", Header = "il2x_simd.h")]
		private static extern void Prefetch8Bit128(Vector128<byte> mask, void* address, int prefetchType);

		public static Vector<double> ReciprocalEstimate(Vector<double> value) => ReciprocalEstimate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReciprocalEstimate_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ReciprocalEstimate128(Vector128<double> value);

		public static Vector<float> ReciprocalEstimate(Vector<float> value) => ReciprocalEstimate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReciprocalEstimate_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ReciprocalEstimate128(Vector128<float> value);

		public static Vector<double> ReciprocalExponent(Vector<double> value) => ReciprocalExponent128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReciprocalExponent_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ReciprocalExponent128(Vector128<double> value);

		public static Vector<float> ReciprocalExponent(Vector<float> value) => ReciprocalExponent128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReciprocalExponent_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ReciprocalExponent128(Vector128<float> value);

		public static Vector<double> ReciprocalSqrtEstimate(Vector<double> value) => ReciprocalSqrtEstimate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReciprocalSqrtEstimate_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ReciprocalSqrtEstimate128(Vector128<double> value);

		public static Vector<float> ReciprocalSqrtEstimate(Vector<float> value) => ReciprocalSqrtEstimate128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReciprocalSqrtEstimate_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ReciprocalSqrtEstimate128(Vector128<float> value);

		public static Vector<double> ReciprocalSqrtStep(Vector<double> left, Vector<double> right) => ReciprocalSqrtStep128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReciprocalSqrtStep_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ReciprocalSqrtStep128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> ReciprocalSqrtStep(Vector<float> left, Vector<float> right) => ReciprocalSqrtStep128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReciprocalSqrtStep_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ReciprocalSqrtStep128(Vector128<float> left, Vector128<float> right);

		public static Vector<double> ReciprocalStep(Vector<double> left, Vector<double> right) => ReciprocalStep128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReciprocalStep_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ReciprocalStep128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> ReciprocalStep(Vector<float> left, Vector<float> right) => ReciprocalStep128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReciprocalStep_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ReciprocalStep128(Vector128<float> left, Vector128<float> right);

		public static Vector<byte> ReverseBits(Vector<byte> value) => ReverseBits128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseBits_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ReverseBits128(Vector128<byte> value);

		public static Vector<int> ReverseBits(Vector<int> value) => ReverseBits128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseBits_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ReverseBits128(Vector128<int> value);

		public static Vector<long> ReverseBits(Vector<long> value) => ReverseBits128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseBits_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ReverseBits128(Vector128<long> value);

		public static Vector<sbyte> ReverseBits(Vector<sbyte> value) => ReverseBits128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseBits_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ReverseBits128(Vector128<sbyte> value);

		public static Vector<short> ReverseBits(Vector<short> value) => ReverseBits128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseBits_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ReverseBits128(Vector128<short> value);

		public static Vector<uint> ReverseBits(Vector<uint> value) => ReverseBits128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseBits_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ReverseBits128(Vector128<uint> value);

		public static Vector<ulong> ReverseBits(Vector<ulong> value) => ReverseBits128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseBits_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ReverseBits128(Vector128<ulong> value);

		public static Vector<ushort> ReverseBits(Vector<ushort> value) => ReverseBits128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseBits_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ReverseBits128(Vector128<ushort> value);

		public static Vector<byte> ReverseElement(Vector<byte> value) => ReverseElement128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ReverseElement128(Vector128<byte> value);

		public static Vector<double> ReverseElement(Vector<double> value) => ReverseElement128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ReverseElement128(Vector128<double> value);

		public static Vector<float> ReverseElement(Vector<float> value) => ReverseElement128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ReverseElement128(Vector128<float> value);

		public static Vector<int> ReverseElement(Vector<int> value) => ReverseElement128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ReverseElement128(Vector128<int> value);

		public static Vector<long> ReverseElement(Vector<long> value) => ReverseElement128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ReverseElement128(Vector128<long> value);

		public static Vector<sbyte> ReverseElement(Vector<sbyte> value) => ReverseElement128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ReverseElement128(Vector128<sbyte> value);

		public static Vector<short> ReverseElement(Vector<short> value) => ReverseElement128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ReverseElement128(Vector128<short> value);

		public static Vector<uint> ReverseElement(Vector<uint> value) => ReverseElement128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ReverseElement128(Vector128<uint> value);

		public static Vector<ulong> ReverseElement(Vector<ulong> value) => ReverseElement128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ReverseElement128(Vector128<ulong> value);

		public static Vector<ushort> ReverseElement(Vector<ushort> value) => ReverseElement128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ReverseElement128(Vector128<ushort> value);

		public static Vector<int> ReverseElement16(Vector<int> value) => ReverseElement16128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement16_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ReverseElement16128(Vector128<int> value);

		public static Vector<long> ReverseElement16(Vector<long> value) => ReverseElement16128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ReverseElement16128(Vector128<long> value);

		public static Vector<uint> ReverseElement16(Vector<uint> value) => ReverseElement16128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ReverseElement16128(Vector128<uint> value);

		public static Vector<ulong> ReverseElement16(Vector<ulong> value) => ReverseElement16128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ReverseElement16128(Vector128<ulong> value);

		public static Vector<long> ReverseElement32(Vector<long> value) => ReverseElement32128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ReverseElement32128(Vector128<long> value);

		public static Vector<ulong> ReverseElement32(Vector<ulong> value) => ReverseElement32128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ReverseElement32128(Vector128<ulong> value);

		public static Vector<int> ReverseElement8(Vector<int> value) => ReverseElement8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement8_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ReverseElement8128(Vector128<int> value);

		public static Vector<long> ReverseElement8(Vector<long> value) => ReverseElement8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement8_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ReverseElement8128(Vector128<long> value);

		public static Vector<short> ReverseElement8(Vector<short> value) => ReverseElement8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement8_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ReverseElement8128(Vector128<short> value);

		public static Vector<uint> ReverseElement8(Vector<uint> value) => ReverseElement8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement8_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ReverseElement8128(Vector128<uint> value);

		public static Vector<ulong> ReverseElement8(Vector<ulong> value) => ReverseElement8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement8_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ReverseElement8128(Vector128<ulong> value);

		public static Vector<ushort> ReverseElement8(Vector<ushort> value) => ReverseElement8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ReverseElement8_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ReverseElement8128(Vector128<ushort> value);

		public static Vector<double> RoundAwayFromZero(Vector<double> value) => RoundAwayFromZero128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_RoundAwayFromZero_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> RoundAwayFromZero128(Vector128<double> value);

		public static Vector<float> RoundAwayFromZero(Vector<float> value) => RoundAwayFromZero128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_RoundAwayFromZero_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> RoundAwayFromZero128(Vector128<float> value);

		public static Vector<double> RoundToNearest(Vector<double> value) => RoundToNearest128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_RoundToNearest_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> RoundToNearest128(Vector128<double> value);

		public static Vector<float> RoundToNearest(Vector<float> value) => RoundToNearest128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_RoundToNearest_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> RoundToNearest128(Vector128<float> value);

		public static Vector<double> RoundToNegativeInfinity(Vector<double> value) => RoundToNegativeInfinity128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_RoundToNegativeInfinity_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> RoundToNegativeInfinity128(Vector128<double> value);

		public static Vector<float> RoundToNegativeInfinity(Vector<float> value) => RoundToNegativeInfinity128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_RoundToNegativeInfinity_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> RoundToNegativeInfinity128(Vector128<float> value);

		public static Vector<double> RoundToPositiveInfinity(Vector<double> value) => RoundToPositiveInfinity128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_RoundToPositiveInfinity_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> RoundToPositiveInfinity128(Vector128<double> value);

		public static Vector<float> RoundToPositiveInfinity(Vector<float> value) => RoundToPositiveInfinity128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_RoundToPositiveInfinity_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> RoundToPositiveInfinity128(Vector128<float> value);

		public static Vector<double> RoundToZero(Vector<double> value) => RoundToZero128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_RoundToZero_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> RoundToZero128(Vector128<double> value);

		public static Vector<float> RoundToZero(Vector<float> value) => RoundToZero128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_RoundToZero_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> RoundToZero128(Vector128<float> value);

		public static Vector<short> SaturatingDecrementBy16BitElementCount(Vector<short> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return SubtractSaturate(value, new Vector<short>((short)(ElementsOf(pattern, 8) * scale)));
		}

		public static Vector<ushort> SaturatingDecrementBy16BitElementCount(Vector<ushort> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return SubtractSaturate(value, new Vector<ushort>((ushort)(ElementsOf(pattern, 8) * scale)));
		}

		public static int SaturatingDecrementBy16BitElementCount(int value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (int)Math.Clamp((long)value - ElementsOf(pattern, 8) * scale, int.MinValue, int.MaxValue);
		}

		public static long SaturatingDecrementBy16BitElementCount(long value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			long by = ElementsOf(pattern, 8) * scale; long result = unchecked(value - by); return result > value ? long.MinValue : result;
		}

		public static uint SaturatingDecrementBy16BitElementCount(uint value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (uint)Math.Clamp((long)value - ElementsOf(pattern, 8) * scale, 0L, uint.MaxValue);
		}

		public static ulong SaturatingDecrementBy16BitElementCount(ulong value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			ulong by = (ulong)(ElementsOf(pattern, 8) * scale); ulong result = unchecked(value - by); return result > value ? 0UL : result;
		}

		public static Vector<int> SaturatingDecrementBy32BitElementCount(Vector<int> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return SubtractSaturate(value, new Vector<int>((int)(ElementsOf(pattern, 4) * scale)));
		}

		public static Vector<uint> SaturatingDecrementBy32BitElementCount(Vector<uint> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return SubtractSaturate(value, new Vector<uint>((uint)(ElementsOf(pattern, 4) * scale)));
		}

		public static int SaturatingDecrementBy32BitElementCount(int value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (int)Math.Clamp((long)value - ElementsOf(pattern, 4) * scale, int.MinValue, int.MaxValue);
		}

		public static long SaturatingDecrementBy32BitElementCount(long value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			long by = ElementsOf(pattern, 4) * scale; long result = unchecked(value - by); return result > value ? long.MinValue : result;
		}

		public static uint SaturatingDecrementBy32BitElementCount(uint value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (uint)Math.Clamp((long)value - ElementsOf(pattern, 4) * scale, 0L, uint.MaxValue);
		}

		public static ulong SaturatingDecrementBy32BitElementCount(ulong value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			ulong by = (ulong)(ElementsOf(pattern, 4) * scale); ulong result = unchecked(value - by); return result > value ? 0UL : result;
		}

		public static Vector<long> SaturatingDecrementBy64BitElementCount(Vector<long> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return SubtractSaturate(value, new Vector<long>((long)(ElementsOf(pattern, 2) * scale)));
		}

		public static Vector<ulong> SaturatingDecrementBy64BitElementCount(Vector<ulong> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return SubtractSaturate(value, new Vector<ulong>((ulong)(ElementsOf(pattern, 2) * scale)));
		}

		public static int SaturatingDecrementBy64BitElementCount(int value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (int)Math.Clamp((long)value - ElementsOf(pattern, 2) * scale, int.MinValue, int.MaxValue);
		}

		public static long SaturatingDecrementBy64BitElementCount(long value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			long by = ElementsOf(pattern, 2) * scale; long result = unchecked(value - by); return result > value ? long.MinValue : result;
		}

		public static uint SaturatingDecrementBy64BitElementCount(uint value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (uint)Math.Clamp((long)value - ElementsOf(pattern, 2) * scale, 0L, uint.MaxValue);
		}

		public static ulong SaturatingDecrementBy64BitElementCount(ulong value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			ulong by = (ulong)(ElementsOf(pattern, 2) * scale); ulong result = unchecked(value - by); return result > value ? 0UL : result;
		}

		public static int SaturatingDecrementBy8BitElementCount(int value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (int)Math.Clamp((long)value - ElementsOf(pattern, 16) * scale, int.MinValue, int.MaxValue);
		}

		public static long SaturatingDecrementBy8BitElementCount(long value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			long by = ElementsOf(pattern, 16) * scale; long result = unchecked(value - by); return result > value ? long.MinValue : result;
		}

		public static uint SaturatingDecrementBy8BitElementCount(uint value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (uint)Math.Clamp((long)value - ElementsOf(pattern, 16) * scale, 0L, uint.MaxValue);
		}

		public static ulong SaturatingDecrementBy8BitElementCount(ulong value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			ulong by = (ulong)(ElementsOf(pattern, 16) * scale); ulong result = unchecked(value - by); return result > value ? 0UL : result;
		}

		public static Vector<int> SaturatingDecrementByActiveElementCount(Vector<int> value, Vector<int> from) => SaturatingDecrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SaturatingDecrementByActiveElementCount128(Vector128<int> value, Vector128<int> from);

		public static Vector<long> SaturatingDecrementByActiveElementCount(Vector<long> value, Vector<long> from) => SaturatingDecrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SaturatingDecrementByActiveElementCount128(Vector128<long> value, Vector128<long> from);

		public static Vector<short> SaturatingDecrementByActiveElementCount(Vector<short> value, Vector<short> from) => SaturatingDecrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SaturatingDecrementByActiveElementCount128(Vector128<short> value, Vector128<short> from);

		public static Vector<uint> SaturatingDecrementByActiveElementCount(Vector<uint> value, Vector<uint> from) => SaturatingDecrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SaturatingDecrementByActiveElementCount128(Vector128<uint> value, Vector128<uint> from);

		public static Vector<ulong> SaturatingDecrementByActiveElementCount(Vector<ulong> value, Vector<ulong> from) => SaturatingDecrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> SaturatingDecrementByActiveElementCount128(Vector128<ulong> value, Vector128<ulong> from);

		public static Vector<ushort> SaturatingDecrementByActiveElementCount(Vector<ushort> value, Vector<ushort> from) => SaturatingDecrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SaturatingDecrementByActiveElementCount128(Vector128<ushort> value, Vector128<ushort> from);

		public static long SaturatingDecrementByActiveElementCount(int value, Vector<byte> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_ns32_u8_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingDecrementByActiveElementCount128(int value, Vector128<byte> from);

		public static long SaturatingDecrementByActiveElementCount(int value, Vector<uint> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_ns32_u32_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingDecrementByActiveElementCount128(int value, Vector128<uint> from);

		public static long SaturatingDecrementByActiveElementCount(int value, Vector<ulong> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_ns32_u64_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingDecrementByActiveElementCount128(int value, Vector128<ulong> from);

		public static long SaturatingDecrementByActiveElementCount(int value, Vector<ushort> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_ns32_u16_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingDecrementByActiveElementCount128(int value, Vector128<ushort> from);

		public static long SaturatingDecrementByActiveElementCount(long value, Vector<byte> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_ns64_u8_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingDecrementByActiveElementCount128(long value, Vector128<byte> from);

		public static long SaturatingDecrementByActiveElementCount(long value, Vector<uint> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_ns64_u32_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingDecrementByActiveElementCount128(long value, Vector128<uint> from);

		public static long SaturatingDecrementByActiveElementCount(long value, Vector<ulong> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_ns64_u64_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingDecrementByActiveElementCount128(long value, Vector128<ulong> from);

		public static long SaturatingDecrementByActiveElementCount(long value, Vector<ushort> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_ns64_u16_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingDecrementByActiveElementCount128(long value, Vector128<ushort> from);

		public static ulong SaturatingDecrementByActiveElementCount(uint value, Vector<byte> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_nu32_u8_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingDecrementByActiveElementCount128(uint value, Vector128<byte> from);

		public static ulong SaturatingDecrementByActiveElementCount(uint value, Vector<uint> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_nu32_u32_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingDecrementByActiveElementCount128(uint value, Vector128<uint> from);

		public static ulong SaturatingDecrementByActiveElementCount(uint value, Vector<ulong> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_nu32_u64_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingDecrementByActiveElementCount128(uint value, Vector128<ulong> from);

		public static ulong SaturatingDecrementByActiveElementCount(uint value, Vector<ushort> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_nu32_u16_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingDecrementByActiveElementCount128(uint value, Vector128<ushort> from);

		public static ulong SaturatingDecrementByActiveElementCount(ulong value, Vector<byte> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_nu64_u8_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingDecrementByActiveElementCount128(ulong value, Vector128<byte> from);

		public static ulong SaturatingDecrementByActiveElementCount(ulong value, Vector<uint> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_nu64_u32_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingDecrementByActiveElementCount128(ulong value, Vector128<uint> from);

		public static ulong SaturatingDecrementByActiveElementCount(ulong value, Vector<ulong> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_nu64_u64_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingDecrementByActiveElementCount128(ulong value, Vector128<ulong> from);

		public static ulong SaturatingDecrementByActiveElementCount(ulong value, Vector<ushort> from) => SaturatingDecrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingDecrementByActiveElementCount_nu64_u16_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingDecrementByActiveElementCount128(ulong value, Vector128<ushort> from);

		public static Vector<short> SaturatingIncrementBy16BitElementCount(Vector<short> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return AddSaturate(value, new Vector<short>((short)(ElementsOf(pattern, 8) * scale)));
		}

		public static Vector<ushort> SaturatingIncrementBy16BitElementCount(Vector<ushort> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return AddSaturate(value, new Vector<ushort>((ushort)(ElementsOf(pattern, 8) * scale)));
		}

		public static int SaturatingIncrementBy16BitElementCount(int value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (int)Math.Clamp((long)value + ElementsOf(pattern, 8) * scale, int.MinValue, int.MaxValue);
		}

		public static long SaturatingIncrementBy16BitElementCount(long value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			long by = ElementsOf(pattern, 8) * scale; long result = unchecked(value + by); return result < value ? long.MaxValue : result;
		}

		public static uint SaturatingIncrementBy16BitElementCount(uint value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (uint)Math.Clamp((long)value + ElementsOf(pattern, 8) * scale, 0L, uint.MaxValue);
		}

		public static ulong SaturatingIncrementBy16BitElementCount(ulong value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			ulong by = (ulong)(ElementsOf(pattern, 8) * scale); ulong result = unchecked(value + by); return result < value ? ulong.MaxValue : result;
		}

		public static Vector<int> SaturatingIncrementBy32BitElementCount(Vector<int> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return AddSaturate(value, new Vector<int>((int)(ElementsOf(pattern, 4) * scale)));
		}

		public static Vector<uint> SaturatingIncrementBy32BitElementCount(Vector<uint> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return AddSaturate(value, new Vector<uint>((uint)(ElementsOf(pattern, 4) * scale)));
		}

		public static int SaturatingIncrementBy32BitElementCount(int value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (int)Math.Clamp((long)value + ElementsOf(pattern, 4) * scale, int.MinValue, int.MaxValue);
		}

		public static long SaturatingIncrementBy32BitElementCount(long value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			long by = ElementsOf(pattern, 4) * scale; long result = unchecked(value + by); return result < value ? long.MaxValue : result;
		}

		public static uint SaturatingIncrementBy32BitElementCount(uint value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (uint)Math.Clamp((long)value + ElementsOf(pattern, 4) * scale, 0L, uint.MaxValue);
		}

		public static ulong SaturatingIncrementBy32BitElementCount(ulong value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			ulong by = (ulong)(ElementsOf(pattern, 4) * scale); ulong result = unchecked(value + by); return result < value ? ulong.MaxValue : result;
		}

		public static Vector<long> SaturatingIncrementBy64BitElementCount(Vector<long> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return AddSaturate(value, new Vector<long>((long)(ElementsOf(pattern, 2) * scale)));
		}

		public static Vector<ulong> SaturatingIncrementBy64BitElementCount(Vector<ulong> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return AddSaturate(value, new Vector<ulong>((ulong)(ElementsOf(pattern, 2) * scale)));
		}

		public static int SaturatingIncrementBy64BitElementCount(int value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (int)Math.Clamp((long)value + ElementsOf(pattern, 2) * scale, int.MinValue, int.MaxValue);
		}

		public static long SaturatingIncrementBy64BitElementCount(long value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			long by = ElementsOf(pattern, 2) * scale; long result = unchecked(value + by); return result < value ? long.MaxValue : result;
		}

		public static uint SaturatingIncrementBy64BitElementCount(uint value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (uint)Math.Clamp((long)value + ElementsOf(pattern, 2) * scale, 0L, uint.MaxValue);
		}

		public static ulong SaturatingIncrementBy64BitElementCount(ulong value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			ulong by = (ulong)(ElementsOf(pattern, 2) * scale); ulong result = unchecked(value + by); return result < value ? ulong.MaxValue : result;
		}

		public static int SaturatingIncrementBy8BitElementCount(int value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (int)Math.Clamp((long)value + ElementsOf(pattern, 16) * scale, int.MinValue, int.MaxValue);
		}

		public static long SaturatingIncrementBy8BitElementCount(long value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			long by = ElementsOf(pattern, 16) * scale; long result = unchecked(value + by); return result < value ? long.MaxValue : result;
		}

		public static uint SaturatingIncrementBy8BitElementCount(uint value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			return (uint)Math.Clamp((long)value + ElementsOf(pattern, 16) * scale, 0L, uint.MaxValue);
		}

		public static ulong SaturatingIncrementBy8BitElementCount(ulong value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte scale, [ConstantExpected] SveMaskPattern pattern = SveMaskPattern.All)
		{
			if (scale < 1 || scale > 16) throw new ArgumentOutOfRangeException(nameof(scale));
			ulong by = (ulong)(ElementsOf(pattern, 16) * scale); ulong result = unchecked(value + by); return result < value ? ulong.MaxValue : result;
		}

		public static Vector<int> SaturatingIncrementByActiveElementCount(Vector<int> value, Vector<int> from) => SaturatingIncrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SaturatingIncrementByActiveElementCount128(Vector128<int> value, Vector128<int> from);

		public static Vector<long> SaturatingIncrementByActiveElementCount(Vector<long> value, Vector<long> from) => SaturatingIncrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SaturatingIncrementByActiveElementCount128(Vector128<long> value, Vector128<long> from);

		public static Vector<short> SaturatingIncrementByActiveElementCount(Vector<short> value, Vector<short> from) => SaturatingIncrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SaturatingIncrementByActiveElementCount128(Vector128<short> value, Vector128<short> from);

		public static Vector<uint> SaturatingIncrementByActiveElementCount(Vector<uint> value, Vector<uint> from) => SaturatingIncrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> SaturatingIncrementByActiveElementCount128(Vector128<uint> value, Vector128<uint> from);

		public static Vector<ulong> SaturatingIncrementByActiveElementCount(Vector<ulong> value, Vector<ulong> from) => SaturatingIncrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> SaturatingIncrementByActiveElementCount128(Vector128<ulong> value, Vector128<ulong> from);

		public static Vector<ushort> SaturatingIncrementByActiveElementCount(Vector<ushort> value, Vector<ushort> from) => SaturatingIncrementByActiveElementCount128(value.AsVector128(), from.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> SaturatingIncrementByActiveElementCount128(Vector128<ushort> value, Vector128<ushort> from);

		public static long SaturatingIncrementByActiveElementCount(int value, Vector<byte> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_ns32_u8_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingIncrementByActiveElementCount128(int value, Vector128<byte> from);

		public static long SaturatingIncrementByActiveElementCount(int value, Vector<uint> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_ns32_u32_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingIncrementByActiveElementCount128(int value, Vector128<uint> from);

		public static long SaturatingIncrementByActiveElementCount(int value, Vector<ulong> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_ns32_u64_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingIncrementByActiveElementCount128(int value, Vector128<ulong> from);

		public static long SaturatingIncrementByActiveElementCount(int value, Vector<ushort> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_ns32_u16_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingIncrementByActiveElementCount128(int value, Vector128<ushort> from);

		public static long SaturatingIncrementByActiveElementCount(long value, Vector<byte> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_ns64_u8_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingIncrementByActiveElementCount128(long value, Vector128<byte> from);

		public static long SaturatingIncrementByActiveElementCount(long value, Vector<uint> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_ns64_u32_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingIncrementByActiveElementCount128(long value, Vector128<uint> from);

		public static long SaturatingIncrementByActiveElementCount(long value, Vector<ulong> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_ns64_u64_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingIncrementByActiveElementCount128(long value, Vector128<ulong> from);

		public static long SaturatingIncrementByActiveElementCount(long value, Vector<ushort> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_ns64_u16_rns64", Header = "il2x_simd.h")]
		private static extern long SaturatingIncrementByActiveElementCount128(long value, Vector128<ushort> from);

		public static ulong SaturatingIncrementByActiveElementCount(uint value, Vector<byte> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_nu32_u8_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingIncrementByActiveElementCount128(uint value, Vector128<byte> from);

		public static ulong SaturatingIncrementByActiveElementCount(uint value, Vector<uint> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_nu32_u32_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingIncrementByActiveElementCount128(uint value, Vector128<uint> from);

		public static ulong SaturatingIncrementByActiveElementCount(uint value, Vector<ulong> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_nu32_u64_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingIncrementByActiveElementCount128(uint value, Vector128<ulong> from);

		public static ulong SaturatingIncrementByActiveElementCount(uint value, Vector<ushort> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_nu32_u16_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingIncrementByActiveElementCount128(uint value, Vector128<ushort> from);

		public static ulong SaturatingIncrementByActiveElementCount(ulong value, Vector<byte> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_nu64_u8_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingIncrementByActiveElementCount128(ulong value, Vector128<byte> from);

		public static ulong SaturatingIncrementByActiveElementCount(ulong value, Vector<uint> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_nu64_u32_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingIncrementByActiveElementCount128(ulong value, Vector128<uint> from);

		public static ulong SaturatingIncrementByActiveElementCount(ulong value, Vector<ulong> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_nu64_u64_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingIncrementByActiveElementCount128(ulong value, Vector128<ulong> from);

		public static ulong SaturatingIncrementByActiveElementCount(ulong value, Vector<ushort> from) => SaturatingIncrementByActiveElementCount128(value, from.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SaturatingIncrementByActiveElementCount_nu64_u16_rnu64", Header = "il2x_simd.h")]
		private static extern ulong SaturatingIncrementByActiveElementCount128(ulong value, Vector128<ushort> from);

		public static Vector<double> Scale(Vector<double> left, Vector<long> right) => Scale128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Scale_f64_s64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Scale128(Vector128<double> left, Vector128<long> right);

		public static Vector<float> Scale(Vector<float> left, Vector<int> right) => Scale128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Scale_f32_s32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Scale128(Vector128<float> left, Vector128<int> right);

		public static void Scatter(Vector<double> mask, Vector<ulong> addresses, Vector<double> data) => Scatter128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_f64_u64_f64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<double> mask, Vector128<ulong> addresses, Vector128<double> data);

		public static void Scatter(Vector<double> mask, double* address, Vector<long> indicies, Vector<double> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_f64_pf64_s64_f64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<double> mask, double* address, Vector128<long> indicies, Vector128<double> data);

		public static void Scatter(Vector<double> mask, double* address, Vector<ulong> indicies, Vector<double> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_f64_pf64_u64_f64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<double> mask, double* address, Vector128<ulong> indicies, Vector128<double> data);

		public static void Scatter(Vector<float> mask, float* address, Vector<int> indicies, Vector<float> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_f32_pf32_s32_f32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<float> mask, float* address, Vector128<int> indicies, Vector128<float> data);

		public static void Scatter(Vector<float> mask, float* address, Vector<uint> indicies, Vector<float> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_f32_pf32_u32_f32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<float> mask, float* address, Vector128<uint> indicies, Vector128<float> data);

		public static void Scatter(Vector<int> mask, int* address, Vector<int> indicies, Vector<int> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_s32_ps32_s32_s32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<int> mask, int* address, Vector128<int> indicies, Vector128<int> data);

		public static void Scatter(Vector<int> mask, int* address, Vector<uint> indicies, Vector<int> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_s32_ps32_u32_s32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<int> mask, int* address, Vector128<uint> indicies, Vector128<int> data);

		public static void Scatter(Vector<long> mask, Vector<ulong> addresses, Vector<long> data) => Scatter128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_s64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<long> mask, Vector128<ulong> addresses, Vector128<long> data);

		public static void Scatter(Vector<long> mask, long* address, Vector<long> indicies, Vector<long> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_s64_ps64_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<long> mask, long* address, Vector128<long> indicies, Vector128<long> data);

		public static void Scatter(Vector<long> mask, long* address, Vector<ulong> indicies, Vector<long> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_s64_ps64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<long> mask, long* address, Vector128<ulong> indicies, Vector128<long> data);

		public static void Scatter(Vector<uint> mask, uint* address, Vector<int> indicies, Vector<uint> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_u32_pu32_s32_u32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<uint> mask, uint* address, Vector128<int> indicies, Vector128<uint> data);

		public static void Scatter(Vector<uint> mask, uint* address, Vector<uint> indicies, Vector<uint> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_u32_pu32_u32_u32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<uint> mask, uint* address, Vector128<uint> indicies, Vector128<uint> data);

		public static void Scatter(Vector<ulong> mask, Vector<ulong> addresses, Vector<ulong> data) => Scatter128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_u64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<ulong> mask, Vector128<ulong> addresses, Vector128<ulong> data);

		public static void Scatter(Vector<ulong> mask, ulong* address, Vector<long> indicies, Vector<ulong> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_u64_pu64_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<ulong> mask, ulong* address, Vector128<long> indicies, Vector128<ulong> data);

		public static void Scatter(Vector<ulong> mask, ulong* address, Vector<ulong> indicies, Vector<ulong> data) => Scatter128(mask.AsVector128(), address, indicies.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter_u64_pu64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter128(Vector128<ulong> mask, ulong* address, Vector128<ulong> indicies, Vector128<ulong> data);

		public static void Scatter16BitNarrowing(Vector<int> mask, short* address, Vector<int> indices, Vector<int> data) => Scatter16BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitNarrowing_s32_ps16_s32_s32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowing128(Vector128<int> mask, short* address, Vector128<int> indices, Vector128<int> data);

		public static void Scatter16BitNarrowing(Vector<int> mask, short* address, Vector<uint> indices, Vector<int> data) => Scatter16BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitNarrowing_s32_ps16_u32_s32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowing128(Vector128<int> mask, short* address, Vector128<uint> indices, Vector128<int> data);

		public static void Scatter16BitNarrowing(Vector<long> mask, Vector<ulong> addresses, Vector<long> data) => Scatter16BitNarrowing128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitNarrowing_s64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowing128(Vector128<long> mask, Vector128<ulong> addresses, Vector128<long> data);

		public static void Scatter16BitNarrowing(Vector<long> mask, short* address, Vector<long> indices, Vector<long> data) => Scatter16BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitNarrowing_s64_ps16_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowing128(Vector128<long> mask, short* address, Vector128<long> indices, Vector128<long> data);

		public static void Scatter16BitNarrowing(Vector<long> mask, short* address, Vector<ulong> indices, Vector<long> data) => Scatter16BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitNarrowing_s64_ps16_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowing128(Vector128<long> mask, short* address, Vector128<ulong> indices, Vector128<long> data);

		public static void Scatter16BitNarrowing(Vector<uint> mask, ushort* address, Vector<int> indices, Vector<uint> data) => Scatter16BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitNarrowing_u32_pu16_s32_u32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowing128(Vector128<uint> mask, ushort* address, Vector128<int> indices, Vector128<uint> data);

		public static void Scatter16BitNarrowing(Vector<uint> mask, ushort* address, Vector<uint> indices, Vector<uint> data) => Scatter16BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitNarrowing_u32_pu16_u32_u32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowing128(Vector128<uint> mask, ushort* address, Vector128<uint> indices, Vector128<uint> data);

		public static void Scatter16BitNarrowing(Vector<ulong> mask, Vector<ulong> addresses, Vector<ulong> data) => Scatter16BitNarrowing128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitNarrowing_u64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowing128(Vector128<ulong> mask, Vector128<ulong> addresses, Vector128<ulong> data);

		public static void Scatter16BitNarrowing(Vector<ulong> mask, ushort* address, Vector<long> indices, Vector<ulong> data) => Scatter16BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitNarrowing_u64_pu16_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowing128(Vector128<ulong> mask, ushort* address, Vector128<long> indices, Vector128<ulong> data);

		public static void Scatter16BitNarrowing(Vector<ulong> mask, ushort* address, Vector<ulong> indices, Vector<ulong> data) => Scatter16BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitNarrowing_u64_pu16_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitNarrowing128(Vector128<ulong> mask, ushort* address, Vector128<ulong> indices, Vector128<ulong> data);

		public static void Scatter16BitWithByteOffsetsNarrowing(Vector<int> mask, short* address, Vector<int> offsets, Vector<int> data) => Scatter16BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitWithByteOffsetsNarrowing_s32_ps16_s32_s32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowing128(Vector128<int> mask, short* address, Vector128<int> offsets, Vector128<int> data);

		public static void Scatter16BitWithByteOffsetsNarrowing(Vector<int> mask, short* address, Vector<uint> offsets, Vector<int> data) => Scatter16BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitWithByteOffsetsNarrowing_s32_ps16_u32_s32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowing128(Vector128<int> mask, short* address, Vector128<uint> offsets, Vector128<int> data);

		public static void Scatter16BitWithByteOffsetsNarrowing(Vector<long> mask, short* address, Vector<long> offsets, Vector<long> data) => Scatter16BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitWithByteOffsetsNarrowing_s64_ps16_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowing128(Vector128<long> mask, short* address, Vector128<long> offsets, Vector128<long> data);

		public static void Scatter16BitWithByteOffsetsNarrowing(Vector<long> mask, short* address, Vector<ulong> offsets, Vector<long> data) => Scatter16BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitWithByteOffsetsNarrowing_s64_ps16_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowing128(Vector128<long> mask, short* address, Vector128<ulong> offsets, Vector128<long> data);

		public static void Scatter16BitWithByteOffsetsNarrowing(Vector<uint> mask, ushort* address, Vector<int> offsets, Vector<uint> data) => Scatter16BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitWithByteOffsetsNarrowing_u32_pu16_s32_u32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowing128(Vector128<uint> mask, ushort* address, Vector128<int> offsets, Vector128<uint> data);

		public static void Scatter16BitWithByteOffsetsNarrowing(Vector<uint> mask, ushort* address, Vector<uint> offsets, Vector<uint> data) => Scatter16BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitWithByteOffsetsNarrowing_u32_pu16_u32_u32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowing128(Vector128<uint> mask, ushort* address, Vector128<uint> offsets, Vector128<uint> data);

		public static void Scatter16BitWithByteOffsetsNarrowing(Vector<ulong> mask, ushort* address, Vector<long> offsets, Vector<ulong> data) => Scatter16BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitWithByteOffsetsNarrowing_u64_pu16_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowing128(Vector128<ulong> mask, ushort* address, Vector128<long> offsets, Vector128<ulong> data);

		public static void Scatter16BitWithByteOffsetsNarrowing(Vector<ulong> mask, ushort* address, Vector<ulong> offsets, Vector<ulong> data) => Scatter16BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter16BitWithByteOffsetsNarrowing_u64_pu16_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter16BitWithByteOffsetsNarrowing128(Vector128<ulong> mask, ushort* address, Vector128<ulong> offsets, Vector128<ulong> data);

		public static void Scatter32BitNarrowing(Vector<long> mask, Vector<ulong> addresses, Vector<long> data) => Scatter32BitNarrowing128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter32BitNarrowing_s64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowing128(Vector128<long> mask, Vector128<ulong> addresses, Vector128<long> data);

		public static void Scatter32BitNarrowing(Vector<long> mask, int* address, Vector<long> indices, Vector<long> data) => Scatter32BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter32BitNarrowing_s64_ps32_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowing128(Vector128<long> mask, int* address, Vector128<long> indices, Vector128<long> data);

		public static void Scatter32BitNarrowing(Vector<long> mask, int* address, Vector<ulong> indices, Vector<long> data) => Scatter32BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter32BitNarrowing_s64_ps32_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowing128(Vector128<long> mask, int* address, Vector128<ulong> indices, Vector128<long> data);

		public static void Scatter32BitNarrowing(Vector<ulong> mask, Vector<ulong> addresses, Vector<ulong> data) => Scatter32BitNarrowing128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter32BitNarrowing_u64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowing128(Vector128<ulong> mask, Vector128<ulong> addresses, Vector128<ulong> data);

		public static void Scatter32BitNarrowing(Vector<ulong> mask, uint* address, Vector<long> indices, Vector<ulong> data) => Scatter32BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter32BitNarrowing_u64_pu32_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowing128(Vector128<ulong> mask, uint* address, Vector128<long> indices, Vector128<ulong> data);

		public static void Scatter32BitNarrowing(Vector<ulong> mask, uint* address, Vector<ulong> indices, Vector<ulong> data) => Scatter32BitNarrowing128(mask.AsVector128(), address, indices.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter32BitNarrowing_u64_pu32_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitNarrowing128(Vector128<ulong> mask, uint* address, Vector128<ulong> indices, Vector128<ulong> data);

		public static void Scatter32BitWithByteOffsetsNarrowing(Vector<long> mask, int* address, Vector<long> offsets, Vector<long> data) => Scatter32BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter32BitWithByteOffsetsNarrowing_s64_ps32_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitWithByteOffsetsNarrowing128(Vector128<long> mask, int* address, Vector128<long> offsets, Vector128<long> data);

		public static void Scatter32BitWithByteOffsetsNarrowing(Vector<long> mask, int* address, Vector<ulong> offsets, Vector<long> data) => Scatter32BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter32BitWithByteOffsetsNarrowing_s64_ps32_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitWithByteOffsetsNarrowing128(Vector128<long> mask, int* address, Vector128<ulong> offsets, Vector128<long> data);

		public static void Scatter32BitWithByteOffsetsNarrowing(Vector<ulong> mask, uint* address, Vector<long> offsets, Vector<ulong> data) => Scatter32BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter32BitWithByteOffsetsNarrowing_u64_pu32_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitWithByteOffsetsNarrowing128(Vector128<ulong> mask, uint* address, Vector128<long> offsets, Vector128<ulong> data);

		public static void Scatter32BitWithByteOffsetsNarrowing(Vector<ulong> mask, uint* address, Vector<ulong> offsets, Vector<ulong> data) => Scatter32BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter32BitWithByteOffsetsNarrowing_u64_pu32_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter32BitWithByteOffsetsNarrowing128(Vector128<ulong> mask, uint* address, Vector128<ulong> offsets, Vector128<ulong> data);

		public static void Scatter8BitNarrowing(Vector<long> mask, Vector<ulong> addresses, Vector<long> data) => Scatter8BitNarrowing128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter8BitNarrowing_s64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitNarrowing128(Vector128<long> mask, Vector128<ulong> addresses, Vector128<long> data);

		public static void Scatter8BitNarrowing(Vector<ulong> mask, Vector<ulong> addresses, Vector<ulong> data) => Scatter8BitNarrowing128(mask.AsVector128(), addresses.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter8BitNarrowing_u64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitNarrowing128(Vector128<ulong> mask, Vector128<ulong> addresses, Vector128<ulong> data);

		public static void Scatter8BitWithByteOffsetsNarrowing(Vector<int> mask, sbyte* address, Vector<int> offsets, Vector<int> data) => Scatter8BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter8BitWithByteOffsetsNarrowing_s32_ps8_s32_s32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowing128(Vector128<int> mask, sbyte* address, Vector128<int> offsets, Vector128<int> data);

		public static void Scatter8BitWithByteOffsetsNarrowing(Vector<int> mask, sbyte* address, Vector<uint> offsets, Vector<int> data) => Scatter8BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter8BitWithByteOffsetsNarrowing_s32_ps8_u32_s32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowing128(Vector128<int> mask, sbyte* address, Vector128<uint> offsets, Vector128<int> data);

		public static void Scatter8BitWithByteOffsetsNarrowing(Vector<long> mask, sbyte* address, Vector<long> offsets, Vector<long> data) => Scatter8BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter8BitWithByteOffsetsNarrowing_s64_ps8_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowing128(Vector128<long> mask, sbyte* address, Vector128<long> offsets, Vector128<long> data);

		public static void Scatter8BitWithByteOffsetsNarrowing(Vector<long> mask, sbyte* address, Vector<ulong> offsets, Vector<long> data) => Scatter8BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter8BitWithByteOffsetsNarrowing_s64_ps8_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowing128(Vector128<long> mask, sbyte* address, Vector128<ulong> offsets, Vector128<long> data);

		public static void Scatter8BitWithByteOffsetsNarrowing(Vector<uint> mask, byte* address, Vector<int> offsets, Vector<uint> data) => Scatter8BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter8BitWithByteOffsetsNarrowing_u32_pu8_s32_u32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowing128(Vector128<uint> mask, byte* address, Vector128<int> offsets, Vector128<uint> data);

		public static void Scatter8BitWithByteOffsetsNarrowing(Vector<uint> mask, byte* address, Vector<uint> offsets, Vector<uint> data) => Scatter8BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter8BitWithByteOffsetsNarrowing_u32_pu8_u32_u32_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowing128(Vector128<uint> mask, byte* address, Vector128<uint> offsets, Vector128<uint> data);

		public static void Scatter8BitWithByteOffsetsNarrowing(Vector<ulong> mask, byte* address, Vector<long> offsets, Vector<ulong> data) => Scatter8BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter8BitWithByteOffsetsNarrowing_u64_pu8_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowing128(Vector128<ulong> mask, byte* address, Vector128<long> offsets, Vector128<ulong> data);

		public static void Scatter8BitWithByteOffsetsNarrowing(Vector<ulong> mask, byte* address, Vector<ulong> offsets, Vector<ulong> data) => Scatter8BitWithByteOffsetsNarrowing128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_Scatter8BitWithByteOffsetsNarrowing_u64_pu8_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void Scatter8BitWithByteOffsetsNarrowing128(Vector128<ulong> mask, byte* address, Vector128<ulong> offsets, Vector128<ulong> data);

		public static void ScatterWithByteOffsets(Vector<double> mask, double* address, Vector<long> offsets, Vector<double> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_f64_pf64_s64_f64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<double> mask, double* address, Vector128<long> offsets, Vector128<double> data);

		public static void ScatterWithByteOffsets(Vector<double> mask, double* address, Vector<ulong> offsets, Vector<double> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_f64_pf64_u64_f64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<double> mask, double* address, Vector128<ulong> offsets, Vector128<double> data);

		public static void ScatterWithByteOffsets(Vector<float> mask, float* address, Vector<int> offsets, Vector<float> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_f32_pf32_s32_f32_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<float> mask, float* address, Vector128<int> offsets, Vector128<float> data);

		public static void ScatterWithByteOffsets(Vector<float> mask, float* address, Vector<uint> offsets, Vector<float> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_f32_pf32_u32_f32_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<float> mask, float* address, Vector128<uint> offsets, Vector128<float> data);

		public static void ScatterWithByteOffsets(Vector<int> mask, int* address, Vector<int> offsets, Vector<int> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_s32_ps32_s32_s32_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<int> mask, int* address, Vector128<int> offsets, Vector128<int> data);

		public static void ScatterWithByteOffsets(Vector<int> mask, int* address, Vector<uint> offsets, Vector<int> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_s32_ps32_u32_s32_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<int> mask, int* address, Vector128<uint> offsets, Vector128<int> data);

		public static void ScatterWithByteOffsets(Vector<long> mask, long* address, Vector<long> offsets, Vector<long> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_s64_ps64_s64_s64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<long> mask, long* address, Vector128<long> offsets, Vector128<long> data);

		public static void ScatterWithByteOffsets(Vector<long> mask, long* address, Vector<ulong> offsets, Vector<long> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_s64_ps64_u64_s64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<long> mask, long* address, Vector128<ulong> offsets, Vector128<long> data);

		public static void ScatterWithByteOffsets(Vector<uint> mask, uint* address, Vector<int> offsets, Vector<uint> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_u32_pu32_s32_u32_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<uint> mask, uint* address, Vector128<int> offsets, Vector128<uint> data);

		public static void ScatterWithByteOffsets(Vector<uint> mask, uint* address, Vector<uint> offsets, Vector<uint> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_u32_pu32_u32_u32_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<uint> mask, uint* address, Vector128<uint> offsets, Vector128<uint> data);

		public static void ScatterWithByteOffsets(Vector<ulong> mask, ulong* address, Vector<long> offsets, Vector<ulong> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_u64_pu64_s64_u64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<ulong> mask, ulong* address, Vector128<long> offsets, Vector128<ulong> data);

		public static void ScatterWithByteOffsets(Vector<ulong> mask, ulong* address, Vector<ulong> offsets, Vector<ulong> data) => ScatterWithByteOffsets128(mask.AsVector128(), address, offsets.AsVector128(), data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_ScatterWithByteOffsets_u64_pu64_u64_u64_rv", Header = "il2x_simd.h")]
		private static extern void ScatterWithByteOffsets128(Vector128<ulong> mask, ulong* address, Vector128<ulong> offsets, Vector128<ulong> data);

		public static void SetFfr(Vector<byte> value) => SetFfr128(value.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SetFfr_u8_rv", Header = "il2x_simd.h")]
		private static extern void SetFfr128(Vector128<byte> value);

		public static void SetFfr(Vector<double> value) => SetFfr128(value.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SetFfr_f64_rv", Header = "il2x_simd.h")]
		private static extern void SetFfr128(Vector128<double> value);

		public static void SetFfr(Vector<float> value) => SetFfr128(value.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SetFfr_f32_rv", Header = "il2x_simd.h")]
		private static extern void SetFfr128(Vector128<float> value);

		public static void SetFfr(Vector<int> value) => SetFfr128(value.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SetFfr_s32_rv", Header = "il2x_simd.h")]
		private static extern void SetFfr128(Vector128<int> value);

		public static void SetFfr(Vector<long> value) => SetFfr128(value.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SetFfr_s64_rv", Header = "il2x_simd.h")]
		private static extern void SetFfr128(Vector128<long> value);

		public static void SetFfr(Vector<sbyte> value) => SetFfr128(value.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SetFfr_s8_rv", Header = "il2x_simd.h")]
		private static extern void SetFfr128(Vector128<sbyte> value);

		public static void SetFfr(Vector<short> value) => SetFfr128(value.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SetFfr_s16_rv", Header = "il2x_simd.h")]
		private static extern void SetFfr128(Vector128<short> value);

		public static void SetFfr(Vector<uint> value) => SetFfr128(value.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SetFfr_u32_rv", Header = "il2x_simd.h")]
		private static extern void SetFfr128(Vector128<uint> value);

		public static void SetFfr(Vector<ulong> value) => SetFfr128(value.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SetFfr_u64_rv", Header = "il2x_simd.h")]
		private static extern void SetFfr128(Vector128<ulong> value);

		public static void SetFfr(Vector<ushort> value) => SetFfr128(value.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_SetFfr_u16_rv", Header = "il2x_simd.h")]
		private static extern void SetFfr128(Vector128<ushort> value);

		public static Vector<int> ShiftRightArithmeticForDivide(Vector<int> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(32))] byte control)
		{
			if (control < 1 || control > 32) throw new ArgumentOutOfRangeException(nameof(control));
			return ShiftRightArithmeticForDivide128(value.AsVector128(), control).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ShiftRightArithmeticForDivide_s32_nu8_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ShiftRightArithmeticForDivide128(Vector128<int> value, int control);

		public static Vector<long> ShiftRightArithmeticForDivide(Vector<long> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(64))] byte control)
		{
			if (control < 1 || control > 64) throw new ArgumentOutOfRangeException(nameof(control));
			return ShiftRightArithmeticForDivide128(value.AsVector128(), control).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ShiftRightArithmeticForDivide_s64_nu8_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ShiftRightArithmeticForDivide128(Vector128<long> value, int control);

		public static Vector<sbyte> ShiftRightArithmeticForDivide(Vector<sbyte> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(8))] byte control)
		{
			if (control < 1 || control > 8) throw new ArgumentOutOfRangeException(nameof(control));
			return ShiftRightArithmeticForDivide128(value.AsVector128(), control).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ShiftRightArithmeticForDivide_s8_nu8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ShiftRightArithmeticForDivide128(Vector128<sbyte> value, int control);

		public static Vector<short> ShiftRightArithmeticForDivide(Vector<short> value, [ConstantExpected(Min = (byte)(1), Max = (byte)(16))] byte control)
		{
			if (control < 1 || control > 16) throw new ArgumentOutOfRangeException(nameof(control));
			return ShiftRightArithmeticForDivide128(value.AsVector128(), control).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_ShiftRightArithmeticForDivide_s16_nu8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ShiftRightArithmeticForDivide128(Vector128<short> value, int control);

		public static Vector<int> SignExtend16(Vector<int> value) => SignExtend16128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtend16_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SignExtend16128(Vector128<int> value);

		public static Vector<long> SignExtend16(Vector<long> value) => SignExtend16128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtend16_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SignExtend16128(Vector128<long> value);

		public static Vector<long> SignExtend32(Vector<long> value) => SignExtend32128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtend32_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SignExtend32128(Vector128<long> value);

		public static Vector<int> SignExtend8(Vector<int> value) => SignExtend8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtend8_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SignExtend8128(Vector128<int> value);

		public static Vector<long> SignExtend8(Vector<long> value) => SignExtend8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtend8_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SignExtend8128(Vector128<long> value);

		public static Vector<short> SignExtend8(Vector<short> value) => SignExtend8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtend8_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SignExtend8128(Vector128<short> value);

		public static Vector<long> SignExtendWideningLower(Vector<int> value) => SignExtendWideningLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtendWideningLower_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SignExtendWideningLower128(Vector128<int> value);

		public static Vector<short> SignExtendWideningLower(Vector<sbyte> value) => SignExtendWideningLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtendWideningLower_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SignExtendWideningLower128(Vector128<sbyte> value);

		public static Vector<int> SignExtendWideningLower(Vector<short> value) => SignExtendWideningLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtendWideningLower_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SignExtendWideningLower128(Vector128<short> value);

		public static Vector<long> SignExtendWideningUpper(Vector<int> value) => SignExtendWideningUpper128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtendWideningUpper_s32_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> SignExtendWideningUpper128(Vector128<int> value);

		public static Vector<short> SignExtendWideningUpper(Vector<sbyte> value) => SignExtendWideningUpper128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtendWideningUpper_s8_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> SignExtendWideningUpper128(Vector128<sbyte> value);

		public static Vector<int> SignExtendWideningUpper(Vector<short> value) => SignExtendWideningUpper128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_SignExtendWideningUpper_s16_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> SignExtendWideningUpper128(Vector128<short> value);

		public static Vector<byte> Splice(Vector<byte> mask, Vector<byte> left, Vector<byte> right) => Splice128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Splice_u8_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Splice128(Vector128<byte> mask, Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> Splice(Vector<double> mask, Vector<double> left, Vector<double> right) => Splice128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Splice_f64_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> Splice128(Vector128<double> mask, Vector128<double> left, Vector128<double> right);

		public static Vector<float> Splice(Vector<float> mask, Vector<float> left, Vector<float> right) => Splice128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Splice_f32_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> Splice128(Vector128<float> mask, Vector128<float> left, Vector128<float> right);

		public static Vector<int> Splice(Vector<int> mask, Vector<int> left, Vector<int> right) => Splice128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Splice_s32_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> Splice128(Vector128<int> mask, Vector128<int> left, Vector128<int> right);

		public static Vector<long> Splice(Vector<long> mask, Vector<long> left, Vector<long> right) => Splice128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Splice_s64_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> Splice128(Vector128<long> mask, Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> Splice(Vector<sbyte> mask, Vector<sbyte> left, Vector<sbyte> right) => Splice128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Splice_s8_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> Splice128(Vector128<sbyte> mask, Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> Splice(Vector<short> mask, Vector<short> left, Vector<short> right) => Splice128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Splice_s16_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> Splice128(Vector128<short> mask, Vector128<short> left, Vector128<short> right);

		public static Vector<uint> Splice(Vector<uint> mask, Vector<uint> left, Vector<uint> right) => Splice128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Splice_u32_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> Splice128(Vector128<uint> mask, Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> Splice(Vector<ulong> mask, Vector<ulong> left, Vector<ulong> right) => Splice128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Splice_u64_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Splice128(Vector128<ulong> mask, Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> Splice(Vector<ushort> mask, Vector<ushort> left, Vector<ushort> right) => Splice128(mask.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_Splice_u16_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> Splice128(Vector128<ushort> mask, Vector128<ushort> left, Vector128<ushort> right);

		public static void StoreAndZip(Vector<byte> mask, byte* address, (Vector<byte> Value1, Vector<byte> Value2, Vector<byte> Value3, Vector<byte> Value4) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128(), data.Value4.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st4_u8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<byte> mask, byte* address, Vector128<byte> value1, Vector128<byte> value2, Vector128<byte> value3, Vector128<byte> value4);

		public static void StoreAndZip(Vector<byte> mask, byte* address, (Vector<byte> Value1, Vector<byte> Value2, Vector<byte> Value3) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st3_u8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<byte> mask, byte* address, Vector128<byte> value1, Vector128<byte> value2, Vector128<byte> value3);

		public static void StoreAndZip(Vector<byte> mask, byte* address, (Vector<byte> Value1, Vector<byte> Value2) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st2_u8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<byte> mask, byte* address, Vector128<byte> value1, Vector128<byte> value2);

		public static void StoreAndZip(Vector<double> mask, double* address, (Vector<double> Value1, Vector<double> Value2, Vector<double> Value3, Vector<double> Value4) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128(), data.Value4.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st4_f64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<double> mask, double* address, Vector128<double> value1, Vector128<double> value2, Vector128<double> value3, Vector128<double> value4);

		public static void StoreAndZip(Vector<double> mask, double* address, (Vector<double> Value1, Vector<double> Value2, Vector<double> Value3) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st3_f64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<double> mask, double* address, Vector128<double> value1, Vector128<double> value2, Vector128<double> value3);

		public static void StoreAndZip(Vector<double> mask, double* address, (Vector<double> Value1, Vector<double> Value2) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st2_f64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<double> mask, double* address, Vector128<double> value1, Vector128<double> value2);

		public static void StoreAndZip(Vector<float> mask, float* address, (Vector<float> Value1, Vector<float> Value2, Vector<float> Value3, Vector<float> Value4) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128(), data.Value4.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st4_f32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<float> mask, float* address, Vector128<float> value1, Vector128<float> value2, Vector128<float> value3, Vector128<float> value4);

		public static void StoreAndZip(Vector<float> mask, float* address, (Vector<float> Value1, Vector<float> Value2, Vector<float> Value3) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st3_f32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<float> mask, float* address, Vector128<float> value1, Vector128<float> value2, Vector128<float> value3);

		public static void StoreAndZip(Vector<float> mask, float* address, (Vector<float> Value1, Vector<float> Value2) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st2_f32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<float> mask, float* address, Vector128<float> value1, Vector128<float> value2);

		public static void StoreAndZip(Vector<int> mask, int* address, (Vector<int> Value1, Vector<int> Value2, Vector<int> Value3, Vector<int> Value4) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128(), data.Value4.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st4_s32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<int> mask, int* address, Vector128<int> value1, Vector128<int> value2, Vector128<int> value3, Vector128<int> value4);

		public static void StoreAndZip(Vector<int> mask, int* address, (Vector<int> Value1, Vector<int> Value2, Vector<int> Value3) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st3_s32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<int> mask, int* address, Vector128<int> value1, Vector128<int> value2, Vector128<int> value3);

		public static void StoreAndZip(Vector<int> mask, int* address, (Vector<int> Value1, Vector<int> Value2) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st2_s32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<int> mask, int* address, Vector128<int> value1, Vector128<int> value2);

		public static void StoreAndZip(Vector<long> mask, long* address, (Vector<long> Value1, Vector<long> Value2, Vector<long> Value3, Vector<long> Value4) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128(), data.Value4.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st4_s64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<long> mask, long* address, Vector128<long> value1, Vector128<long> value2, Vector128<long> value3, Vector128<long> value4);

		public static void StoreAndZip(Vector<long> mask, long* address, (Vector<long> Value1, Vector<long> Value2, Vector<long> Value3) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st3_s64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<long> mask, long* address, Vector128<long> value1, Vector128<long> value2, Vector128<long> value3);

		public static void StoreAndZip(Vector<long> mask, long* address, (Vector<long> Value1, Vector<long> Value2) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st2_s64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<long> mask, long* address, Vector128<long> value1, Vector128<long> value2);

		public static void StoreAndZip(Vector<sbyte> mask, sbyte* address, (Vector<sbyte> Value1, Vector<sbyte> Value2, Vector<sbyte> Value3, Vector<sbyte> Value4) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128(), data.Value4.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st4_s8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<sbyte> mask, sbyte* address, Vector128<sbyte> value1, Vector128<sbyte> value2, Vector128<sbyte> value3, Vector128<sbyte> value4);

		public static void StoreAndZip(Vector<sbyte> mask, sbyte* address, (Vector<sbyte> Value1, Vector<sbyte> Value2, Vector<sbyte> Value3) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st3_s8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<sbyte> mask, sbyte* address, Vector128<sbyte> value1, Vector128<sbyte> value2, Vector128<sbyte> value3);

		public static void StoreAndZip(Vector<sbyte> mask, sbyte* address, (Vector<sbyte> Value1, Vector<sbyte> Value2) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st2_s8", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<sbyte> mask, sbyte* address, Vector128<sbyte> value1, Vector128<sbyte> value2);

		public static void StoreAndZip(Vector<short> mask, short* address, (Vector<short> Value1, Vector<short> Value2, Vector<short> Value3, Vector<short> Value4) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128(), data.Value4.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st4_s16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<short> mask, short* address, Vector128<short> value1, Vector128<short> value2, Vector128<short> value3, Vector128<short> value4);

		public static void StoreAndZip(Vector<short> mask, short* address, (Vector<short> Value1, Vector<short> Value2, Vector<short> Value3) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st3_s16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<short> mask, short* address, Vector128<short> value1, Vector128<short> value2, Vector128<short> value3);

		public static void StoreAndZip(Vector<short> mask, short* address, (Vector<short> Value1, Vector<short> Value2) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st2_s16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<short> mask, short* address, Vector128<short> value1, Vector128<short> value2);

		public static void StoreAndZip(Vector<uint> mask, uint* address, (Vector<uint> Value1, Vector<uint> Value2, Vector<uint> Value3, Vector<uint> Value4) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128(), data.Value4.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st4_u32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<uint> mask, uint* address, Vector128<uint> value1, Vector128<uint> value2, Vector128<uint> value3, Vector128<uint> value4);

		public static void StoreAndZip(Vector<uint> mask, uint* address, (Vector<uint> Value1, Vector<uint> Value2, Vector<uint> Value3) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st3_u32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<uint> mask, uint* address, Vector128<uint> value1, Vector128<uint> value2, Vector128<uint> value3);

		public static void StoreAndZip(Vector<uint> mask, uint* address, (Vector<uint> Value1, Vector<uint> Value2) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st2_u32", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<uint> mask, uint* address, Vector128<uint> value1, Vector128<uint> value2);

		public static void StoreAndZip(Vector<ulong> mask, ulong* address, (Vector<ulong> Value1, Vector<ulong> Value2, Vector<ulong> Value3, Vector<ulong> Value4) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128(), data.Value4.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st4_u64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<ulong> mask, ulong* address, Vector128<ulong> value1, Vector128<ulong> value2, Vector128<ulong> value3, Vector128<ulong> value4);

		public static void StoreAndZip(Vector<ulong> mask, ulong* address, (Vector<ulong> Value1, Vector<ulong> Value2, Vector<ulong> Value3) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st3_u64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<ulong> mask, ulong* address, Vector128<ulong> value1, Vector128<ulong> value2, Vector128<ulong> value3);

		public static void StoreAndZip(Vector<ulong> mask, ulong* address, (Vector<ulong> Value1, Vector<ulong> Value2) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st2_u64", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<ulong> mask, ulong* address, Vector128<ulong> value1, Vector128<ulong> value2);

		public static void StoreAndZip(Vector<ushort> mask, ushort* address, (Vector<ushort> Value1, Vector<ushort> Value2, Vector<ushort> Value3, Vector<ushort> Value4) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128(), data.Value4.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st4_u16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<ushort> mask, ushort* address, Vector128<ushort> value1, Vector128<ushort> value2, Vector128<ushort> value3, Vector128<ushort> value4);

		public static void StoreAndZip(Vector<ushort> mask, ushort* address, (Vector<ushort> Value1, Vector<ushort> Value2, Vector<ushort> Value3) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128(), data.Value3.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st3_u16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<ushort> mask, ushort* address, Vector128<ushort> value1, Vector128<ushort> value2, Vector128<ushort> value3);

		public static void StoreAndZip(Vector<ushort> mask, ushort* address, (Vector<ushort> Value1, Vector<ushort> Value2) data) => StoreAndZip128(mask.AsVector128(), address, data.Value1.AsVector128(), data.Value2.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_st2_u16", Header = "il2x_simd.h")]
		private static extern void StoreAndZip128(Vector128<ushort> mask, ushort* address, Vector128<ushort> value1, Vector128<ushort> value2);

		public static void StoreNarrowing(Vector<int> mask, sbyte* address, Vector<int> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_s32_ps8_s32_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<int> mask, sbyte* address, Vector128<int> data);

		public static void StoreNarrowing(Vector<int> mask, short* address, Vector<int> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_s32_ps16_s32_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<int> mask, short* address, Vector128<int> data);

		public static void StoreNarrowing(Vector<long> mask, int* address, Vector<long> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_s64_ps32_s64_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<long> mask, int* address, Vector128<long> data);

		public static void StoreNarrowing(Vector<long> mask, sbyte* address, Vector<long> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_s64_ps8_s64_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<long> mask, sbyte* address, Vector128<long> data);

		public static void StoreNarrowing(Vector<long> mask, short* address, Vector<long> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_s64_ps16_s64_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<long> mask, short* address, Vector128<long> data);

		public static void StoreNarrowing(Vector<short> mask, sbyte* address, Vector<short> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_s16_ps8_s16_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<short> mask, sbyte* address, Vector128<short> data);

		public static void StoreNarrowing(Vector<uint> mask, byte* address, Vector<uint> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_u32_pu8_u32_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<uint> mask, byte* address, Vector128<uint> data);

		public static void StoreNarrowing(Vector<uint> mask, ushort* address, Vector<uint> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_u32_pu16_u32_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<uint> mask, ushort* address, Vector128<uint> data);

		public static void StoreNarrowing(Vector<ulong> mask, byte* address, Vector<ulong> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_u64_pu8_u64_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<ulong> mask, byte* address, Vector128<ulong> data);

		public static void StoreNarrowing(Vector<ulong> mask, uint* address, Vector<ulong> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_u64_pu32_u64_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<ulong> mask, uint* address, Vector128<ulong> data);

		public static void StoreNarrowing(Vector<ulong> mask, ushort* address, Vector<ulong> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_u64_pu16_u64_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<ulong> mask, ushort* address, Vector128<ulong> data);

		public static void StoreNarrowing(Vector<ushort> mask, byte* address, Vector<ushort> data) => StoreNarrowing128(mask.AsVector128(), address, data.AsVector128());
		[NativeExtern(NativeTarget.C, "il2x_svx_StoreNarrowing_u16_pu8_u16_rv", Header = "il2x_simd.h")]
		private static extern void StoreNarrowing128(Vector128<ushort> mask, byte* address, Vector128<ushort> data);

		public static Vector<byte> TransposeEven(Vector<byte> left, Vector<byte> right) => TransposeEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeEven_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> TransposeEven128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> TransposeEven(Vector<double> left, Vector<double> right) => TransposeEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeEven_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> TransposeEven128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> TransposeEven(Vector<float> left, Vector<float> right) => TransposeEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeEven_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> TransposeEven128(Vector128<float> left, Vector128<float> right);

		public static Vector<int> TransposeEven(Vector<int> left, Vector<int> right) => TransposeEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeEven_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> TransposeEven128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> TransposeEven(Vector<long> left, Vector<long> right) => TransposeEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeEven_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> TransposeEven128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> TransposeEven(Vector<sbyte> left, Vector<sbyte> right) => TransposeEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeEven_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> TransposeEven128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> TransposeEven(Vector<short> left, Vector<short> right) => TransposeEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeEven_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> TransposeEven128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> TransposeEven(Vector<uint> left, Vector<uint> right) => TransposeEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeEven_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> TransposeEven128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> TransposeEven(Vector<ulong> left, Vector<ulong> right) => TransposeEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeEven_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> TransposeEven128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> TransposeEven(Vector<ushort> left, Vector<ushort> right) => TransposeEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeEven_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> TransposeEven128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> TransposeOdd(Vector<byte> left, Vector<byte> right) => TransposeOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeOdd_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> TransposeOdd128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> TransposeOdd(Vector<double> left, Vector<double> right) => TransposeOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeOdd_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> TransposeOdd128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> TransposeOdd(Vector<float> left, Vector<float> right) => TransposeOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeOdd_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> TransposeOdd128(Vector128<float> left, Vector128<float> right);

		public static Vector<int> TransposeOdd(Vector<int> left, Vector<int> right) => TransposeOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeOdd_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> TransposeOdd128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> TransposeOdd(Vector<long> left, Vector<long> right) => TransposeOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeOdd_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> TransposeOdd128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> TransposeOdd(Vector<sbyte> left, Vector<sbyte> right) => TransposeOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeOdd_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> TransposeOdd128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> TransposeOdd(Vector<short> left, Vector<short> right) => TransposeOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeOdd_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> TransposeOdd128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> TransposeOdd(Vector<uint> left, Vector<uint> right) => TransposeOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeOdd_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> TransposeOdd128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> TransposeOdd(Vector<ulong> left, Vector<ulong> right) => TransposeOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeOdd_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> TransposeOdd128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> TransposeOdd(Vector<ushort> left, Vector<ushort> right) => TransposeOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TransposeOdd_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> TransposeOdd128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<double> TrigonometricMultiplyAddCoefficient(Vector<double> left, Vector<double> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(7))] byte control)
		{
			if (control > 7) throw new ArgumentOutOfRangeException(nameof(control));
			return TrigonometricMultiplyAddCoefficient128(left.AsVector128(), right.AsVector128(), control).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_TrigonometricMultiplyAddCoefficient_f64_f64_nu8_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> TrigonometricMultiplyAddCoefficient128(Vector128<double> left, Vector128<double> right, int control);

		public static Vector<float> TrigonometricMultiplyAddCoefficient(Vector<float> left, Vector<float> right, [ConstantExpected(Min = (byte)(0), Max = (byte)(7))] byte control)
		{
			if (control > 7) throw new ArgumentOutOfRangeException(nameof(control));
			return TrigonometricMultiplyAddCoefficient128(left.AsVector128(), right.AsVector128(), control).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svx_TrigonometricMultiplyAddCoefficient_f32_f32_nu8_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> TrigonometricMultiplyAddCoefficient128(Vector128<float> left, Vector128<float> right, int control);

		public static Vector<double> TrigonometricSelectCoefficient(Vector<double> value, Vector<ulong> selector) => TrigonometricSelectCoefficient128(value.AsVector128(), selector.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TrigonometricSelectCoefficient_f64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> TrigonometricSelectCoefficient128(Vector128<double> value, Vector128<ulong> selector);

		public static Vector<float> TrigonometricSelectCoefficient(Vector<float> value, Vector<uint> selector) => TrigonometricSelectCoefficient128(value.AsVector128(), selector.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TrigonometricSelectCoefficient_f32_u32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> TrigonometricSelectCoefficient128(Vector128<float> value, Vector128<uint> selector);

		public static Vector<double> TrigonometricStartingValue(Vector<double> value, Vector<ulong> sign) => TrigonometricStartingValue128(value.AsVector128(), sign.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TrigonometricStartingValue_f64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> TrigonometricStartingValue128(Vector128<double> value, Vector128<ulong> sign);

		public static Vector<float> TrigonometricStartingValue(Vector<float> value, Vector<uint> sign) => TrigonometricStartingValue128(value.AsVector128(), sign.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_TrigonometricStartingValue_f32_u32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> TrigonometricStartingValue128(Vector128<float> value, Vector128<uint> sign);

		public static Vector<byte> UnzipEven(Vector<byte> left, Vector<byte> right) => UnzipEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipEven_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> UnzipEven128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> UnzipEven(Vector<double> left, Vector<double> right) => UnzipEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipEven_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> UnzipEven128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> UnzipEven(Vector<float> left, Vector<float> right) => UnzipEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipEven_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> UnzipEven128(Vector128<float> left, Vector128<float> right);

		public static Vector<int> UnzipEven(Vector<int> left, Vector<int> right) => UnzipEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipEven_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> UnzipEven128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> UnzipEven(Vector<long> left, Vector<long> right) => UnzipEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipEven_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> UnzipEven128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> UnzipEven(Vector<sbyte> left, Vector<sbyte> right) => UnzipEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipEven_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> UnzipEven128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> UnzipEven(Vector<short> left, Vector<short> right) => UnzipEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipEven_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> UnzipEven128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> UnzipEven(Vector<uint> left, Vector<uint> right) => UnzipEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipEven_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> UnzipEven128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> UnzipEven(Vector<ulong> left, Vector<ulong> right) => UnzipEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipEven_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> UnzipEven128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> UnzipEven(Vector<ushort> left, Vector<ushort> right) => UnzipEven128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipEven_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> UnzipEven128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> UnzipOdd(Vector<byte> left, Vector<byte> right) => UnzipOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipOdd_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> UnzipOdd128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> UnzipOdd(Vector<double> left, Vector<double> right) => UnzipOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipOdd_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> UnzipOdd128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> UnzipOdd(Vector<float> left, Vector<float> right) => UnzipOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipOdd_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> UnzipOdd128(Vector128<float> left, Vector128<float> right);

		public static Vector<int> UnzipOdd(Vector<int> left, Vector<int> right) => UnzipOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipOdd_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> UnzipOdd128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> UnzipOdd(Vector<long> left, Vector<long> right) => UnzipOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipOdd_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> UnzipOdd128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> UnzipOdd(Vector<sbyte> left, Vector<sbyte> right) => UnzipOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipOdd_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> UnzipOdd128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> UnzipOdd(Vector<short> left, Vector<short> right) => UnzipOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipOdd_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> UnzipOdd128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> UnzipOdd(Vector<uint> left, Vector<uint> right) => UnzipOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipOdd_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> UnzipOdd128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> UnzipOdd(Vector<ulong> left, Vector<ulong> right) => UnzipOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipOdd_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> UnzipOdd128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> UnzipOdd(Vector<ushort> left, Vector<ushort> right) => UnzipOdd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_UnzipOdd_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> UnzipOdd128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> VectorTableLookup(Vector<byte> data, Vector<byte> indices) => VectorTableLookup128(data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_VectorTableLookup_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> VectorTableLookup128(Vector128<byte> data, Vector128<byte> indices);

		public static Vector<double> VectorTableLookup(Vector<double> data, Vector<ulong> indices) => VectorTableLookup128(data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_VectorTableLookup_f64_u64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> VectorTableLookup128(Vector128<double> data, Vector128<ulong> indices);

		public static Vector<float> VectorTableLookup(Vector<float> data, Vector<uint> indices) => VectorTableLookup128(data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_VectorTableLookup_f32_u32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> VectorTableLookup128(Vector128<float> data, Vector128<uint> indices);

		public static Vector<int> VectorTableLookup(Vector<int> data, Vector<uint> indices) => VectorTableLookup128(data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_VectorTableLookup_s32_u32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> VectorTableLookup128(Vector128<int> data, Vector128<uint> indices);

		public static Vector<long> VectorTableLookup(Vector<long> data, Vector<ulong> indices) => VectorTableLookup128(data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_VectorTableLookup_s64_u64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> VectorTableLookup128(Vector128<long> data, Vector128<ulong> indices);

		public static Vector<sbyte> VectorTableLookup(Vector<sbyte> data, Vector<byte> indices) => VectorTableLookup128(data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_VectorTableLookup_s8_u8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> VectorTableLookup128(Vector128<sbyte> data, Vector128<byte> indices);

		public static Vector<short> VectorTableLookup(Vector<short> data, Vector<ushort> indices) => VectorTableLookup128(data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_VectorTableLookup_s16_u16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> VectorTableLookup128(Vector128<short> data, Vector128<ushort> indices);

		public static Vector<uint> VectorTableLookup(Vector<uint> data, Vector<uint> indices) => VectorTableLookup128(data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_VectorTableLookup_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> VectorTableLookup128(Vector128<uint> data, Vector128<uint> indices);

		public static Vector<ulong> VectorTableLookup(Vector<ulong> data, Vector<ulong> indices) => VectorTableLookup128(data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_VectorTableLookup_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> VectorTableLookup128(Vector128<ulong> data, Vector128<ulong> indices);

		public static Vector<ushort> VectorTableLookup(Vector<ushort> data, Vector<ushort> indices) => VectorTableLookup128(data.AsVector128(), indices.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_VectorTableLookup_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> VectorTableLookup128(Vector128<ushort> data, Vector128<ushort> indices);

		public static Vector<uint> ZeroExtend16(Vector<uint> value) => ZeroExtend16128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtend16_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ZeroExtend16128(Vector128<uint> value);

		public static Vector<ulong> ZeroExtend16(Vector<ulong> value) => ZeroExtend16128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtend16_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ZeroExtend16128(Vector128<ulong> value);

		public static Vector<ulong> ZeroExtend32(Vector<ulong> value) => ZeroExtend32128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtend32_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ZeroExtend32128(Vector128<ulong> value);

		public static Vector<uint> ZeroExtend8(Vector<uint> value) => ZeroExtend8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtend8_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ZeroExtend8128(Vector128<uint> value);

		public static Vector<ulong> ZeroExtend8(Vector<ulong> value) => ZeroExtend8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtend8_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ZeroExtend8128(Vector128<ulong> value);

		public static Vector<ushort> ZeroExtend8(Vector<ushort> value) => ZeroExtend8128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtend8_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ZeroExtend8128(Vector128<ushort> value);

		public static Vector<ushort> ZeroExtendWideningLower(Vector<byte> value) => ZeroExtendWideningLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtendWideningLower_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ZeroExtendWideningLower128(Vector128<byte> value);

		public static Vector<ulong> ZeroExtendWideningLower(Vector<uint> value) => ZeroExtendWideningLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtendWideningLower_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ZeroExtendWideningLower128(Vector128<uint> value);

		public static Vector<uint> ZeroExtendWideningLower(Vector<ushort> value) => ZeroExtendWideningLower128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtendWideningLower_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ZeroExtendWideningLower128(Vector128<ushort> value);

		public static Vector<ushort> ZeroExtendWideningUpper(Vector<byte> value) => ZeroExtendWideningUpper128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtendWideningUpper_u8_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ZeroExtendWideningUpper128(Vector128<byte> value);

		public static Vector<ulong> ZeroExtendWideningUpper(Vector<uint> value) => ZeroExtendWideningUpper128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtendWideningUpper_u32_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ZeroExtendWideningUpper128(Vector128<uint> value);

		public static Vector<uint> ZeroExtendWideningUpper(Vector<ushort> value) => ZeroExtendWideningUpper128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZeroExtendWideningUpper_u16_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ZeroExtendWideningUpper128(Vector128<ushort> value);

		public static Vector<byte> ZipHigh(Vector<byte> left, Vector<byte> right) => ZipHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipHigh_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ZipHigh128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> ZipHigh(Vector<double> left, Vector<double> right) => ZipHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipHigh_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ZipHigh128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> ZipHigh(Vector<float> left, Vector<float> right) => ZipHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipHigh_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ZipHigh128(Vector128<float> left, Vector128<float> right);

		public static Vector<int> ZipHigh(Vector<int> left, Vector<int> right) => ZipHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipHigh_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ZipHigh128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> ZipHigh(Vector<long> left, Vector<long> right) => ZipHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipHigh_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ZipHigh128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> ZipHigh(Vector<sbyte> left, Vector<sbyte> right) => ZipHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipHigh_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ZipHigh128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> ZipHigh(Vector<short> left, Vector<short> right) => ZipHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipHigh_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ZipHigh128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> ZipHigh(Vector<uint> left, Vector<uint> right) => ZipHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipHigh_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ZipHigh128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> ZipHigh(Vector<ulong> left, Vector<ulong> right) => ZipHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipHigh_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ZipHigh128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> ZipHigh(Vector<ushort> left, Vector<ushort> right) => ZipHigh128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipHigh_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ZipHigh128(Vector128<ushort> left, Vector128<ushort> right);

		public static Vector<byte> ZipLow(Vector<byte> left, Vector<byte> right) => ZipLow128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipLow_u8_u8_ru8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> ZipLow128(Vector128<byte> left, Vector128<byte> right);

		public static Vector<double> ZipLow(Vector<double> left, Vector<double> right) => ZipLow128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipLow_f64_f64_rf64", Header = "il2x_simd.h")]
		private static extern Vector128<double> ZipLow128(Vector128<double> left, Vector128<double> right);

		public static Vector<float> ZipLow(Vector<float> left, Vector<float> right) => ZipLow128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipLow_f32_f32_rf32", Header = "il2x_simd.h")]
		private static extern Vector128<float> ZipLow128(Vector128<float> left, Vector128<float> right);

		public static Vector<int> ZipLow(Vector<int> left, Vector<int> right) => ZipLow128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipLow_s32_s32_rs32", Header = "il2x_simd.h")]
		private static extern Vector128<int> ZipLow128(Vector128<int> left, Vector128<int> right);

		public static Vector<long> ZipLow(Vector<long> left, Vector<long> right) => ZipLow128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipLow_s64_s64_rs64", Header = "il2x_simd.h")]
		private static extern Vector128<long> ZipLow128(Vector128<long> left, Vector128<long> right);

		public static Vector<sbyte> ZipLow(Vector<sbyte> left, Vector<sbyte> right) => ZipLow128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipLow_s8_s8_rs8", Header = "il2x_simd.h")]
		private static extern Vector128<sbyte> ZipLow128(Vector128<sbyte> left, Vector128<sbyte> right);

		public static Vector<short> ZipLow(Vector<short> left, Vector<short> right) => ZipLow128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipLow_s16_s16_rs16", Header = "il2x_simd.h")]
		private static extern Vector128<short> ZipLow128(Vector128<short> left, Vector128<short> right);

		public static Vector<uint> ZipLow(Vector<uint> left, Vector<uint> right) => ZipLow128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipLow_u32_u32_ru32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> ZipLow128(Vector128<uint> left, Vector128<uint> right);

		public static Vector<ulong> ZipLow(Vector<ulong> left, Vector<ulong> right) => ZipLow128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipLow_u64_u64_ru64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> ZipLow128(Vector128<ulong> left, Vector128<ulong> right);

		public static Vector<ushort> ZipLow(Vector<ushort> left, Vector<ushort> right) => ZipLow128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svx_ZipLow_u16_u16_ru16", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ZipLow128(Vector128<ushort> left, Vector128<ushort> right);
	}
}
