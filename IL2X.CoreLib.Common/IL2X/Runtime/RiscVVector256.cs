using System.Runtime.Intrinsics;

namespace IL2X.Runtime
{
	/// <summary>
	/// The vector extension of RISC-V on vectors of 256 bits: what <see cref="Vector256"/> and Vector&lt;T&gt; run on
	/// in a build for the SIMD level rv64gcv with the extension zvl256b, which says that the registers of the CPU
	/// have at least 256 bits. Vector512 is two halves of Vector256 there.
	///
	/// The methods are those of <see cref="RiscVVector"/> on vectors of twice the size, and so are their functions
	/// in il2x_simd.h (il2x_rvv256_*). The class is internal for the same reason: .NET has no intrinsics classes
	/// for RISC-V, and what a program can ask is <c>Vector256.IsHardwareAccelerated</c>.
	/// </summary>
	[InstructionSet(InstructionSet.RiscVVector256)]
	internal static unsafe class RiscVVector256
	{
		internal static extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>Reads 32 bytes at any address.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv256_load_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> Load(byte* address);

		/// <summary>Writes 32 bytes at any address.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv256_store_u8", Header = "il2x_simd.h")]
		internal static extern void Store(byte* address, Vector256<byte> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_dup_s8", Header = "il2x_simd.h")]
		internal static extern Vector256<sbyte> Duplicate(sbyte value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_dup_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> Duplicate(byte value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_dup_s16", Header = "il2x_simd.h")]
		internal static extern Vector256<short> Duplicate(short value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_dup_u16", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> Duplicate(ushort value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_dup_s32", Header = "il2x_simd.h")]
		internal static extern Vector256<int> Duplicate(int value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_dup_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> Duplicate(uint value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_dup_s64", Header = "il2x_simd.h")]
		internal static extern Vector256<long> Duplicate(long value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_dup_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> Duplicate(ulong value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_dup_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> Duplicate(float value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_dup_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> Duplicate(double value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_add_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> Add(Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_add_u16", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> Add(Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_add_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> Add(Vector256<uint> left, Vector256<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_add_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> Add(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_add_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> Add(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_add_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> Add(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_sub_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> Subtract(Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_sub_u16", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> Subtract(Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_sub_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> Subtract(Vector256<uint> left, Vector256<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_sub_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> Subtract(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_sub_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> Subtract(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_sub_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> Subtract(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_mul_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> Multiply(Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_mul_u16", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> Multiply(Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_mul_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> Multiply(Vector256<uint> left, Vector256<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_mul_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> Multiply(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_mul_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> Multiply(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_mul_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> Multiply(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_div_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> Divide(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_div_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> Divide(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_neg_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> Negate(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_neg_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> Negate(Vector256<double> value);

		/// <summary>The smallest value of the type stays what it is.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv256_abs_s8", Header = "il2x_simd.h")]
		internal static extern Vector256<sbyte> Abs(Vector256<sbyte> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_abs_s16", Header = "il2x_simd.h")]
		internal static extern Vector256<short> Abs(Vector256<short> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_abs_s32", Header = "il2x_simd.h")]
		internal static extern Vector256<int> Abs(Vector256<int> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_abs_s64", Header = "il2x_simd.h")]
		internal static extern Vector256<long> Abs(Vector256<long> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_abs_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> Abs(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_abs_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> Abs(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_sqrt_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> Sqrt(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_sqrt_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> Sqrt(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_min_s8", Header = "il2x_simd.h")]
		internal static extern Vector256<sbyte> Min(Vector256<sbyte> left, Vector256<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_min_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> Min(Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_min_s16", Header = "il2x_simd.h")]
		internal static extern Vector256<short> Min(Vector256<short> left, Vector256<short> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_min_u16", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> Min(Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_min_s32", Header = "il2x_simd.h")]
		internal static extern Vector256<int> Min(Vector256<int> left, Vector256<int> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_min_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> Min(Vector256<uint> left, Vector256<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_min_s64", Header = "il2x_simd.h")]
		internal static extern Vector256<long> Min(Vector256<long> left, Vector256<long> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_min_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> Min(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_max_s8", Header = "il2x_simd.h")]
		internal static extern Vector256<sbyte> Max(Vector256<sbyte> left, Vector256<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_max_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> Max(Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_max_s16", Header = "il2x_simd.h")]
		internal static extern Vector256<short> Max(Vector256<short> left, Vector256<short> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_max_u16", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> Max(Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_max_s32", Header = "il2x_simd.h")]
		internal static extern Vector256<int> Max(Vector256<int> left, Vector256<int> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_max_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> Max(Vector256<uint> left, Vector256<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_max_s64", Header = "il2x_simd.h")]
		internal static extern Vector256<long> Max(Vector256<long> left, Vector256<long> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_max_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> Max(Vector256<ulong> left, Vector256<ulong> right);

		/// <summary>The IEEE 754 minimum, like Math.Min: NaN wins and -0 is smaller than +0. The same holds for the maximum.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv256_min_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> Min(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_min_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> Min(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_max_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> Max(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_max_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> Max(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_and_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> And(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_or_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> Or(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_xor_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> Xor(Vector256<ulong> left, Vector256<ulong> right);

		/// <summary>left &amp; ~right</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv256_andnot_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> AndNot(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_not_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> Not(Vector256<ulong> value);

		/// <summary>The bits of left where the bits of the mask are set and the bits of right where they are not.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv256_select_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> Select(Vector256<ulong> mask, Vector256<ulong> left, Vector256<ulong> right);

		/// <summary>The count has to be below the width of an element, here and in the shifts to the right.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv256_shl_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> ShiftLeft(Vector256<byte> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_shl_u16", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> ShiftLeft(Vector256<ushort> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_shl_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> ShiftLeft(Vector256<uint> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_shl_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> ShiftLeft(Vector256<ulong> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_shr_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> ShiftRightLogical(Vector256<byte> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_shr_u16", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> ShiftRightLogical(Vector256<ushort> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_shr_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> ShiftRightLogical(Vector256<uint> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_shr_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> ShiftRightLogical(Vector256<ulong> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_shr_s8", Header = "il2x_simd.h")]
		internal static extern Vector256<sbyte> ShiftRightArithmetic(Vector256<sbyte> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_shr_s16", Header = "il2x_simd.h")]
		internal static extern Vector256<short> ShiftRightArithmetic(Vector256<short> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_shr_s32", Header = "il2x_simd.h")]
		internal static extern Vector256<int> ShiftRightArithmetic(Vector256<int> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_shr_s64", Header = "il2x_simd.h")]
		internal static extern Vector256<long> ShiftRightArithmetic(Vector256<long> value, int count);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_eq_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> CompareEqual(Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_eq_u16", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> CompareEqual(Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_eq_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> CompareEqual(Vector256<uint> left, Vector256<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_eq_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> CompareEqual(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_eq_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> CompareEqual(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_eq_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> CompareEqual(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_gt_s8", Header = "il2x_simd.h")]
		internal static extern Vector256<sbyte> CompareGreaterThan(Vector256<sbyte> left, Vector256<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_gt_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> CompareGreaterThan(Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_gt_s16", Header = "il2x_simd.h")]
		internal static extern Vector256<short> CompareGreaterThan(Vector256<short> left, Vector256<short> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_gt_u16", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> CompareGreaterThan(Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_gt_s32", Header = "il2x_simd.h")]
		internal static extern Vector256<int> CompareGreaterThan(Vector256<int> left, Vector256<int> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_gt_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> CompareGreaterThan(Vector256<uint> left, Vector256<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_gt_s64", Header = "il2x_simd.h")]
		internal static extern Vector256<long> CompareGreaterThan(Vector256<long> left, Vector256<long> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_gt_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> CompareGreaterThan(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_gt_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> CompareGreaterThan(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_gt_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> CompareGreaterThan(Vector256<double> left, Vector256<double> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_ge_s8", Header = "il2x_simd.h")]
		internal static extern Vector256<sbyte> CompareGreaterThanOrEqual(Vector256<sbyte> left, Vector256<sbyte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_ge_u8", Header = "il2x_simd.h")]
		internal static extern Vector256<byte> CompareGreaterThanOrEqual(Vector256<byte> left, Vector256<byte> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_ge_s16", Header = "il2x_simd.h")]
		internal static extern Vector256<short> CompareGreaterThanOrEqual(Vector256<short> left, Vector256<short> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_ge_u16", Header = "il2x_simd.h")]
		internal static extern Vector256<ushort> CompareGreaterThanOrEqual(Vector256<ushort> left, Vector256<ushort> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_ge_s32", Header = "il2x_simd.h")]
		internal static extern Vector256<int> CompareGreaterThanOrEqual(Vector256<int> left, Vector256<int> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_ge_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> CompareGreaterThanOrEqual(Vector256<uint> left, Vector256<uint> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_ge_s64", Header = "il2x_simd.h")]
		internal static extern Vector256<long> CompareGreaterThanOrEqual(Vector256<long> left, Vector256<long> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_ge_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> CompareGreaterThanOrEqual(Vector256<ulong> left, Vector256<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_ge_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> CompareGreaterThanOrEqual(Vector256<float> left, Vector256<float> right);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_ge_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> CompareGreaterThanOrEqual(Vector256<double> left, Vector256<double> right);

		/// <summary>Like a cast in .NET: a value out of range becomes the closest value of the type and NaN becomes 0. The same holds for the three conversions after this one.</summary>
		[NativeExtern(NativeTarget.C, "il2x_rvv256_f32_to_s32", Header = "il2x_simd.h")]
		internal static extern Vector256<int> ConvertToInt32(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_f32_to_u32", Header = "il2x_simd.h")]
		internal static extern Vector256<uint> ConvertToUInt32(Vector256<float> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_f64_to_s64", Header = "il2x_simd.h")]
		internal static extern Vector256<long> ConvertToInt64(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_f64_to_u64", Header = "il2x_simd.h")]
		internal static extern Vector256<ulong> ConvertToUInt64(Vector256<double> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_s32_to_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> ConvertToSingle(Vector256<int> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_u32_to_f32", Header = "il2x_simd.h")]
		internal static extern Vector256<float> ConvertToSingle(Vector256<uint> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_s64_to_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> ConvertToDouble(Vector256<long> value);

		[NativeExtern(NativeTarget.C, "il2x_rvv256_u64_to_f64", Header = "il2x_simd.h")]
		internal static extern Vector256<double> ConvertToDouble(Vector256<ulong> value);
	}
}
