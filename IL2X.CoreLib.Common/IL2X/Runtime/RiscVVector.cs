using System.Runtime.Intrinsics;

namespace IL2X.Runtime
{
	/// <summary>
	/// The vector extension of RISC-V (V 1.0), on vectors of 128 bits: what <see cref="Vector128"/> runs on in a
	/// build for the SIMD level riscv64-v1. Vector&lt;T&gt; is Vector128 there, and Vector256 and Vector512 are halves
	/// of it, as on ARM.
	///
	/// .NET has no intrinsics classes for RISC-V, so this class is internal: a program cannot name it, and what it
	/// can ask is <c>Vector128.IsHardwareAccelerated</c>. The methods are functions and macros of il2x_simd.h, written
	/// with the vector types of Clang and GCC, which make instructions of the vector extension of them for
	/// registers of any width from 128 bits up.
	///
	/// A comparison sets all bits of an element where it holds, in a vector of the type it compares. Signed
	/// integers are added, subtracted and multiplied as unsigned ones, which is the same bits.
	/// </summary>
	[InstructionSet(InstructionSet.RiscVVector)]
	internal static unsafe class RiscVVector
	{
		internal static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>Reads 16 bytes at any address.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv_load_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> Load(byte* address);

		/// <summary>Writes 16 bytes at any address.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv_store_u8", Header = "il2x_simd.h")]
		internal static extern void Store(byte* address, Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_dup_s8", Header = "il2x_simd.h")]
		internal static extern Vector128<sbyte> Duplicate(sbyte value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_dup_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> Duplicate(byte value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_dup_s16", Header = "il2x_simd.h")]
		internal static extern Vector128<short> Duplicate(short value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_dup_u16", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> Duplicate(ushort value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_dup_s32", Header = "il2x_simd.h")]
		internal static extern Vector128<int> Duplicate(int value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_dup_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> Duplicate(uint value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_dup_s64", Header = "il2x_simd.h")]
		internal static extern Vector128<long> Duplicate(long value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_dup_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> Duplicate(ulong value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_dup_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> Duplicate(float value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_dup_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> Duplicate(double value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_add_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> Add(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_add_u16", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> Add(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_add_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> Add(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_add_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> Add(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_add_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> Add(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_add_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> Add(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_sub_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> Subtract(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_sub_u16", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> Subtract(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_sub_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> Subtract(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_sub_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> Subtract(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_sub_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> Subtract(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_sub_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> Subtract(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_mul_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> Multiply(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_mul_u16", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> Multiply(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_mul_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> Multiply(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_mul_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> Multiply(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_mul_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> Multiply(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_mul_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> Multiply(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_div_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> Divide(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_div_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> Divide(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_neg_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> Negate(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_neg_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> Negate(Vector128<double> value);

		/// <summary>The smallest value of the type stays what it is.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv_abs_s8", Header = "il2x_simd.h")]
		internal static extern Vector128<sbyte> Abs(Vector128<sbyte> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_abs_s16", Header = "il2x_simd.h")]
		internal static extern Vector128<short> Abs(Vector128<short> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_abs_s32", Header = "il2x_simd.h")]
		internal static extern Vector128<int> Abs(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_abs_s64", Header = "il2x_simd.h")]
		internal static extern Vector128<long> Abs(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_abs_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> Abs(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_abs_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> Abs(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_sqrt_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> Sqrt(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_sqrt_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> Sqrt(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_min_s8", Header = "il2x_simd.h")]
		internal static extern Vector128<sbyte> Min(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_min_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> Min(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_min_s16", Header = "il2x_simd.h")]
		internal static extern Vector128<short> Min(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_min_u16", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> Min(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_min_s32", Header = "il2x_simd.h")]
		internal static extern Vector128<int> Min(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_min_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> Min(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_min_s64", Header = "il2x_simd.h")]
		internal static extern Vector128<long> Min(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_min_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> Min(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_max_s8", Header = "il2x_simd.h")]
		internal static extern Vector128<sbyte> Max(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_max_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> Max(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_max_s16", Header = "il2x_simd.h")]
		internal static extern Vector128<short> Max(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_max_u16", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> Max(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_max_s32", Header = "il2x_simd.h")]
		internal static extern Vector128<int> Max(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_max_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> Max(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_max_s64", Header = "il2x_simd.h")]
		internal static extern Vector128<long> Max(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_max_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> Max(Vector128<ulong> left, Vector128<ulong> right);

		/// <summary>The IEEE 754 minimum, like Math.Min: NaN wins and -0 is smaller than +0. The same holds for the maximum.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv_min_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> Min(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_min_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> Min(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_max_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> Max(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_max_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> Max(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_and_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> And(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_or_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> Or(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_xor_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> Xor(Vector128<ulong> left, Vector128<ulong> right);

		/// <summary>left &amp; ~right</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv_andnot_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> AndNot(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_not_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> Not(Vector128<ulong> value);

		/// <summary>The bits of left where the bits of the mask are set and the bits of right where they are not.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv_select_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> Select(Vector128<ulong> mask, Vector128<ulong> left, Vector128<ulong> right);

		/// <summary>The count has to be below the width of an element, here and in the shifts to the right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv_shl_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> ShiftLeft(Vector128<byte> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_shl_u16", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> ShiftLeft(Vector128<ushort> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_shl_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> ShiftLeft(Vector128<uint> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_shl_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> ShiftLeft(Vector128<ulong> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_shr_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> ShiftRightLogical(Vector128<byte> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_shr_u16", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> ShiftRightLogical(Vector128<ushort> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_shr_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> ShiftRightLogical(Vector128<uint> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_shr_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> ShiftRightLogical(Vector128<ulong> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_shr_s8", Header = "il2x_simd.h")]
		internal static extern Vector128<sbyte> ShiftRightArithmetic(Vector128<sbyte> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_shr_s16", Header = "il2x_simd.h")]
		internal static extern Vector128<short> ShiftRightArithmetic(Vector128<short> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_shr_s32", Header = "il2x_simd.h")]
		internal static extern Vector128<int> ShiftRightArithmetic(Vector128<int> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_shr_s64", Header = "il2x_simd.h")]
		internal static extern Vector128<long> ShiftRightArithmetic(Vector128<long> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv_eq_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> CompareEqual(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_eq_u16", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> CompareEqual(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_eq_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> CompareEqual(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_eq_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> CompareEqual(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_eq_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> CompareEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_eq_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> CompareEqual(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_gt_s8", Header = "il2x_simd.h")]
		internal static extern Vector128<sbyte> CompareGreaterThan(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_gt_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> CompareGreaterThan(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_gt_s16", Header = "il2x_simd.h")]
		internal static extern Vector128<short> CompareGreaterThan(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_gt_u16", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> CompareGreaterThan(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_gt_s32", Header = "il2x_simd.h")]
		internal static extern Vector128<int> CompareGreaterThan(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_gt_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> CompareGreaterThan(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_gt_s64", Header = "il2x_simd.h")]
		internal static extern Vector128<long> CompareGreaterThan(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_gt_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> CompareGreaterThan(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_gt_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> CompareGreaterThan(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_gt_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> CompareGreaterThan(Vector128<double> left, Vector128<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_ge_s8", Header = "il2x_simd.h")]
		internal static extern Vector128<sbyte> CompareGreaterThanOrEqual(Vector128<sbyte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_ge_u8", Header = "il2x_simd.h")]
		internal static extern Vector128<byte> CompareGreaterThanOrEqual(Vector128<byte> left, Vector128<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_ge_s16", Header = "il2x_simd.h")]
		internal static extern Vector128<short> CompareGreaterThanOrEqual(Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_ge_u16", Header = "il2x_simd.h")]
		internal static extern Vector128<ushort> CompareGreaterThanOrEqual(Vector128<ushort> left, Vector128<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_ge_s32", Header = "il2x_simd.h")]
		internal static extern Vector128<int> CompareGreaterThanOrEqual(Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_ge_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> CompareGreaterThanOrEqual(Vector128<uint> left, Vector128<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_ge_s64", Header = "il2x_simd.h")]
		internal static extern Vector128<long> CompareGreaterThanOrEqual(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_ge_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> CompareGreaterThanOrEqual(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_ge_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> CompareGreaterThanOrEqual(Vector128<float> left, Vector128<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv_ge_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> CompareGreaterThanOrEqual(Vector128<double> left, Vector128<double> right);

		/// <summary>Like a cast in .NET: a value out of range becomes the closest value of the type and NaN becomes 0. The same holds for the three conversions after this one.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv_f32_to_s32", Header = "il2x_simd.h")]
		internal static extern Vector128<int> ConvertToInt32(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_f32_to_u32", Header = "il2x_simd.h")]
		internal static extern Vector128<uint> ConvertToUInt32(Vector128<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_f64_to_s64", Header = "il2x_simd.h")]
		internal static extern Vector128<long> ConvertToInt64(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_f64_to_u64", Header = "il2x_simd.h")]
		internal static extern Vector128<ulong> ConvertToUInt64(Vector128<double> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_s32_to_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> ConvertToSingle(Vector128<int> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_u32_to_f32", Header = "il2x_simd.h")]
		internal static extern Vector128<float> ConvertToSingle(Vector128<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_s64_to_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> ConvertToDouble(Vector128<long> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv_u64_to_f64", Header = "il2x_simd.h")]
		internal static extern Vector128<double> ConvertToDouble(Vector128<ulong> value);
	}
}
