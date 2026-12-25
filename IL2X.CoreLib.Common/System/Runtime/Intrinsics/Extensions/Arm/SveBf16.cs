using System;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The BFloat16 instructions on SVE registers (BFDOT, BFMMLA, BFMLALB, BFMLALT, BFCVT, BFCVTNT): what
	/// <see cref="Bf16"/> has on NEON registers. .NET has no class for them. An extension:
	/// <see cref="IsSupported"/> is true in a build with --simd-extension svebf16, which is a build with SVE
	/// too, and without it the methods throw.
	///
	/// A BFloat16 number is the upper 16 bits of a float, in a vector of ushort. The vectors are
	/// Vector&lt;T&gt; of 128 bits, as in the class Sve, and the functions are those of il2x_simd.h. The index
	/// of a method that takes one does not have to be a constant, and a value outside its range throws
	/// ArgumentOutOfRangeException, as in the class Sve.
	///
	/// Tested on Linux ARM64 (Cortex-A720) and Windows ARM64 (Nvidia N1X): each method against plain code
	/// (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSveBf16)]
	public abstract class SveBf16 : ArmBase
	{
		internal SveBf16() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>BFDOT: to each number of the addend, the sum of the two products of the pairs of BFloat16 numbers at its place.</summary>
		public static Vector<float> DotProduct(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => DotProduct128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bfdot_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> DotProduct128(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>BFDOT by element: every pair of left with the same pair of right, the one at 2 * rightIndex.</summary>
		public static Vector<float> DotProductBySelectedPair(Vector<float> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex)
		{
			if (rightIndex > 3) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return DotProductBySelectedPair128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svo_bfdot_lane_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> DotProductBySelectedPair128(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		/// <summary>BFMMLA: the product of two matrices of 2 by 4 BFloat16 numbers, a matrix of 2 by 2 floats, added to the addend.</summary>
		public static Vector<float> MatrixMultiplyAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => MatrixMultiplyAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bfmmla_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MatrixMultiplyAdd128(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>BFMLALB: to each number of the addend, the product of the even BFloat16 numbers at its place.</summary>
		public static Vector<float> MultiplyWideningEvenAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => MultiplyWideningEvenAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bfmlalb_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MultiplyWideningEvenAndAdd128(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>BFMLALT: the same for the odd BFloat16 numbers.</summary>
		public static Vector<float> MultiplyWideningOddAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right) => MultiplyWideningOddAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_bfmlalt_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MultiplyWideningOddAndAdd128(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>BFMLALB by element: the even numbers of left times the one number of right at rightIndex.</summary>
		public static Vector<float> MultiplyWideningEvenBySelectedScalarAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyWideningEvenBySelectedScalarAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svo_bfmlalb_lane_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MultiplyWideningEvenBySelectedScalarAndAdd128(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		/// <summary>BFMLALT by element: the odd numbers of left times the one number of right at rightIndex.</summary>
		public static Vector<float> MultiplyWideningOddBySelectedScalarAndAdd(Vector<float> addend, Vector<ushort> left, Vector<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex)
		{
			if (rightIndex > 7) throw new ArgumentOutOfRangeException(nameof(rightIndex));
			return MultiplyWideningOddBySelectedScalarAndAdd128(addend.AsVector128(), left.AsVector128(), right.AsVector128(), rightIndex).AsVector();
		}
		[NativeExtern(NativeTarget.C, "il2x_svo_bfmlalt_lane_f32", Header = "il2x_simd.h")]
		private static extern Vector128<float> MultiplyWideningOddBySelectedScalarAndAdd128(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, int rightIndex);

		/// <summary>BFCVT: each float rounded to a BFloat16 number, at the even places; the odd places are 0.</summary>
		public static Vector<ushort> ConvertToBFloat16Even(Vector<float> value) => ConvertToBFloat16Even128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_cvt_bf16_f32", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ConvertToBFloat16Even128(Vector128<float> value);

		/// <summary>BFCVTNT: each float rounded to a BFloat16 number, at the odd places; the even places are those of <paramref name="even"/>.</summary>
		public static Vector<ushort> ConvertToBFloat16Odd(Vector<ushort> even, Vector<float> value) => ConvertToBFloat16Odd128(even.AsVector128(), value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_cvtnt_bf16_f32", Header = "il2x_simd.h")]
		private static extern Vector128<ushort> ConvertToBFloat16Odd128(Vector128<ushort> even, Vector128<float> value);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSveBf16, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
