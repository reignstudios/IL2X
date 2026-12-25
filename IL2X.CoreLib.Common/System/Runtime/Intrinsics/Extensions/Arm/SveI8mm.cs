using System;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The sums of products of unsigned with signed bytes and the products of matrices of bytes on SVE
	/// registers (USDOT, SUDOT, SMMLA, UMMLA, USMMLA): what <see cref="I8mm"/> has on NEON registers. .NET has
	/// no class for them. An extension: <see cref="IsSupported"/> is true in a build with --simd-extension
	/// svei8mm, which is a build with SVE too, and without it the methods throw.
	///
	/// The vectors are Vector&lt;T&gt; of 128 bits, as in the class Sve, and the functions are those of
	/// il2x_simd.h. The index of a method that takes one does not have to be a constant, and a value outside
	/// its range throws ArgumentOutOfRangeException, as in the class Sve.
	///
	/// Tested on Linux ARM64 (Cortex-A720) and Windows ARM64 (Nvidia N1X): each method against plain code
	/// (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSveI8mm)]
	public abstract class SveI8mm : ArmBase
	{
		internal SveI8mm() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>USDOT: to each number of the addend, the sum of the four products of unsigned bytes of left with signed bytes of right.</summary>
		public static Vector<int> DotProduct(Vector<int> addend, Vector<byte> left, Vector<sbyte> right) => DotProduct128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_usdot_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> DotProduct128(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right);

		/// <summary>The same with the signed bytes on the left (USDOT with its operands exchanged).</summary>
		public static Vector<int> DotProduct(Vector<int> addend, Vector<sbyte> left, Vector<byte> right) => DotProduct128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_sudot_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> DotProduct128(Vector128<int> addend, Vector128<sbyte> left, Vector128<byte> right);

		/// <summary>USDOT by element: every four unsigned bytes of left with the same four signed bytes of right, those at 4 * rightIndex.</summary>
		public static Vector<int> DotProductBySelectedQuadruplet(Vector<int> addend, Vector<byte> left, Vector<sbyte> right, [ConstantExpected(Max = (byte)3)] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return DotProductBySelectedQuadruplet128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svo_usdot_lane_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> DotProductBySelectedQuadruplet128(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right, int rightIndex);

		/// <summary>SUDOT by element: every four signed bytes of left with the same four unsigned bytes of right, those at 4 * rightIndex.</summary>
		public static Vector<int> DotProductBySelectedQuadruplet(Vector<int> addend, Vector<sbyte> left, Vector<byte> right, [ConstantExpected(Max = (byte)3)] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return DotProductBySelectedQuadruplet128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svo_sudot_lane_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> DotProductBySelectedQuadruplet128(Vector128<int> addend, Vector128<sbyte> left, Vector128<byte> right, int rightIndex);

		/// <summary>SMMLA: the product of two matrices of 2 by 8 signed bytes, a matrix of 2 by 2 numbers, added to the addend.</summary>
		public static Vector<int> MatrixMultiplyAdd(Vector<int> addend, Vector<sbyte> left, Vector<sbyte> right) => MatrixMultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_mmla_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MatrixMultiplyAdd128(Vector128<int> addend, Vector128<sbyte> left, Vector128<sbyte> right);

		/// <summary>UMMLA: the same for unsigned bytes.</summary>
		public static Vector<uint> MatrixMultiplyAdd(Vector<uint> addend, Vector<byte> left, Vector<byte> right) => MatrixMultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_mmla_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> MatrixMultiplyAdd128(Vector128<uint> addend, Vector128<byte> left, Vector128<byte> right);

		/// <summary>USMMLA: the same for unsigned bytes on the left and signed bytes on the right.</summary>
		public static Vector<int> MatrixMultiplyAdd(Vector<int> addend, Vector<byte> left, Vector<sbyte> right) => MatrixMultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_usmmla_s32", Header = "il2x_simd.h")]
		private static extern Vector128<int> MatrixMultiplyAdd128(Vector128<int> addend, Vector128<byte> left, Vector128<sbyte> right);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSveI8mm, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
