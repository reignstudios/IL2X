using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The 8 bit integer matrix multiply instructions of ARMv8.6 (an option from ARMv8.2 on): the dot product of
	/// unsigned with signed bytes (USDOT, SUDOT), which <see cref="Dp"/> has only for bytes of one sign, and the
	/// product of two matrices of bytes added to a matrix of 2 by 2 numbers of 32 bits (SMMLA, UMMLA, USMMLA).
	/// .NET has no class for them. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension i8mm, and without it the methods throw.
	///
	/// A matrix product takes each vector of 16 bytes as two rows of 8: element 2 * i + j of the result gets the
	/// sum of the 8 products of row i of <c>left</c> with row j of <c>right</c>.
	///
	/// Tested on ARM64 (Linux, Windows and macOS): each method against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmI8mm)]
	public abstract class I8mm : AdvSimd
	{
		internal I8mm() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>USDOT: each element of 32 bits gets the sum of the four products of the unsigned bytes of <paramref name="left"/> and the signed bytes of <paramref name="right"/> that lie in it.</summary>
		[NativeExtern(NativeTarget.C, "vusdotq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> DotProduct(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right);

		[NativeExtern(NativeTarget.C, "vusdot_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> DotProduct(Vector64<int> addend, Vector64<byte> left, Vector64<sbyte> right);

		/// <summary>The dot product of every four bytes of <paramref name="left"/> with the same four bytes of <paramref name="right"/>: the ones of its element <paramref name="rightScaledIndex"/>.</summary>
		[NativeExtern(NativeTarget.C, "vusdotq_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex);

		[NativeExtern(NativeTarget.C, "vusdotq_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<byte> left, Vector64<sbyte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex);

		[NativeExtern(NativeTarget.C, "vusdot_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<byte> left, Vector128<sbyte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex);

		[NativeExtern(NativeTarget.C, "vusdot_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<byte> left, Vector64<sbyte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex);

		/// <summary>SUDOT: the same with signed bytes on the left and four unsigned bytes of <paramref name="right"/>.</summary>
		[NativeExtern(NativeTarget.C, "vsudotq_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<sbyte> left, Vector128<byte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex);

		[NativeExtern(NativeTarget.C, "vsudotq_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> DotProductBySelectedQuadruplet(Vector128<int> addend, Vector128<sbyte> left, Vector64<byte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex);

		[NativeExtern(NativeTarget.C, "vsudot_laneq_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<sbyte> left, Vector128<byte> right, [ConstantExpected(Max = (byte)3)] byte rightScaledIndex);

		[NativeExtern(NativeTarget.C, "vsudot_lane_s32", Header = "il2x_simd.h")]
		public static extern Vector64<int> DotProductBySelectedQuadruplet(Vector64<int> addend, Vector64<sbyte> left, Vector64<byte> right, [ConstantExpected(Max = (byte)1)] byte rightScaledIndex);

		/// <summary>SMMLA: the product of two matrices of signed bytes, added to <paramref name="addend"/>.</summary>
		[NativeExtern(NativeTarget.C, "vmmlaq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MatrixMultiplyAdd(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		/// <summary>UMMLA: the same for unsigned bytes.</summary>
		[NativeExtern(NativeTarget.C, "vmmlaq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> MatrixMultiplyAdd(Vector128<uint> addend, Vector128<byte> left, Vector128<byte> right);

		/// <summary>USMMLA: the same for unsigned bytes on the left and signed bytes on the right.</summary>
		[NativeExtern(NativeTarget.C, "vusmmlaq_s32", Header = "il2x_simd.h")]
		public static extern Vector128<int> MatrixMultiplyAdd(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmI8mm, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
