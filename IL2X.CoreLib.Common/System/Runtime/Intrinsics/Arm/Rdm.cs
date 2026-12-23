using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The rounding doubling multiply accumulate instructions of ARMv8.1 (SQRDMLAH and SQRDMLSH): each element gets
	/// the high half of twice the product of two elements, rounded, added to or subtracted from a third, and the
	/// result saturates. An extension: <see cref="IsSupported"/> is true in a build with --simd-extension rdm, and
	/// without it the methods throw. Each method is the NEON function the documentation of .NET names for it; the
	/// forms on the lowest element take it out of the vector and put the result into a vector of zeros.
	///
	/// Tested on ARM64 (Linux, Windows and macOS): every method is compared with what .NET 11 computes (Tests/Neon).
	/// </summary>
	[InstructionSet(InstructionSet.ArmRdm)]
	public abstract class Rdm : AdvSimd
	{
		internal Rdm() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "vqrdmlahq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyRoundedDoublingAndAddSaturateHigh(Vector128<short> addend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vqrdmlahq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyRoundedDoublingAndAddSaturateHigh(Vector128<int> addend, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vqrdmlah_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyRoundedDoublingAndAddSaturateHigh(Vector64<short> addend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vqrdmlah_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyRoundedDoublingAndAddSaturateHigh(Vector64<int> addend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqrdmlshq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyRoundedDoublingAndSubtractSaturateHigh(Vector128<short> minuend, Vector128<short> left, Vector128<short> right);

		[NativeExtern(NativeTarget.C, "vqrdmlshq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyRoundedDoublingAndSubtractSaturateHigh(Vector128<int> minuend, Vector128<int> left, Vector128<int> right);

		[NativeExtern(NativeTarget.C, "vqrdmlsh_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyRoundedDoublingAndSubtractSaturateHigh(Vector64<short> minuend, Vector64<short> left, Vector64<short> right);

		[NativeExtern(NativeTarget.C, "vqrdmlsh_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyRoundedDoublingAndSubtractSaturateHigh(Vector64<int> minuend, Vector64<int> left, Vector64<int> right);

		[NativeExtern(NativeTarget.C, "vqrdmlahq_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyRoundedDoublingBySelectedScalarAndAddSaturateHigh(Vector128<short> addend, Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlahq_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyRoundedDoublingBySelectedScalarAndAddSaturateHigh(Vector128<short> addend, Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlahq_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyRoundedDoublingBySelectedScalarAndAddSaturateHigh(Vector128<int> addend, Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlahq_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyRoundedDoublingBySelectedScalarAndAddSaturateHigh(Vector128<int> addend, Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlah_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyRoundedDoublingBySelectedScalarAndAddSaturateHigh(Vector64<short> addend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlah_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyRoundedDoublingBySelectedScalarAndAddSaturateHigh(Vector64<short> addend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlah_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyRoundedDoublingBySelectedScalarAndAddSaturateHigh(Vector64<int> addend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlah_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyRoundedDoublingBySelectedScalarAndAddSaturateHigh(Vector64<int> addend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlshq_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyRoundedDoublingBySelectedScalarAndSubtractSaturateHigh(Vector128<short> minuend, Vector128<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlshq_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector128<short> MultiplyRoundedDoublingBySelectedScalarAndSubtractSaturateHigh(Vector128<short> minuend, Vector128<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlshq_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyRoundedDoublingBySelectedScalarAndSubtractSaturateHigh(Vector128<int> minuend, Vector128<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlshq_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MultiplyRoundedDoublingBySelectedScalarAndSubtractSaturateHigh(Vector128<int> minuend, Vector128<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlsh_laneq_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyRoundedDoublingBySelectedScalarAndSubtractSaturateHigh(Vector64<short> minuend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlsh_lane_s16", Header = "il2x_simd.h")]
		public static extern Vector64<short> MultiplyRoundedDoublingBySelectedScalarAndSubtractSaturateHigh(Vector64<short> minuend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlsh_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyRoundedDoublingBySelectedScalarAndSubtractSaturateHigh(Vector64<int> minuend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "vqrdmlsh_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> MultiplyRoundedDoublingBySelectedScalarAndSubtractSaturateHigh(Vector64<int> minuend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmRdm, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlahh_s16__s16_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyRoundedDoublingAndAddSaturateHighScalar(Vector64<short> addend, Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlahs_s32__s32_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyRoundedDoublingAndAddSaturateHighScalar(Vector64<int> addend, Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlshh_s16__s16_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyRoundedDoublingAndSubtractSaturateHighScalar(Vector64<short> addend, Vector64<short> left, Vector64<short> right);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlshs_s32__s32_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyRoundedDoublingAndSubtractSaturateHighScalar(Vector64<int> addend, Vector64<int> left, Vector64<int> right);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlahh_laneq_s16__s16_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyRoundedDoublingScalarBySelectedScalarAndAddSaturateHigh(Vector64<short> addend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlahh_lane_s16__s16_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyRoundedDoublingScalarBySelectedScalarAndAddSaturateHigh(Vector64<short> addend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlahs_laneq_s32__s32_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyRoundedDoublingScalarBySelectedScalarAndAddSaturateHigh(Vector64<int> addend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlahs_lane_s32__s32_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyRoundedDoublingScalarBySelectedScalarAndAddSaturateHigh(Vector64<int> addend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlshh_laneq_s16__s16_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyRoundedDoublingScalarBySelectedScalarAndSubtractSaturateHigh(Vector64<short> minuend, Vector64<short> left, Vector128<short> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlshh_lane_s16__s16_s16_s16", Header = "il2x_simd.h")]
			public static extern Vector64<short> MultiplyRoundedDoublingScalarBySelectedScalarAndSubtractSaturateHigh(Vector64<short> minuend, Vector64<short> left, Vector64<short> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlshs_laneq_s32__s32_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyRoundedDoublingScalarBySelectedScalarAndSubtractSaturateHigh(Vector64<int> minuend, Vector64<int> left, Vector128<int> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

			[NativeExtern(NativeTarget.C, "il2x_vqrdmlshs_lane_s32__s32_s32_s32", Header = "il2x_simd.h")]
			public static extern Vector64<int> MultiplyRoundedDoublingScalarBySelectedScalarAndSubtractSaturateHigh(Vector64<int> minuend, Vector64<int> left, Vector64<int> right, [ConstantExpected(Max = (byte)1)] byte rightIndex);
		}
	}
}
