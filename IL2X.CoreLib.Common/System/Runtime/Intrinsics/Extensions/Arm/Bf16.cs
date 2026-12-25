using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The BFloat16 instructions of ARMv8.6 (an option from ARMv8.2 on): BFDOT, BFMMLA, BFMLALB, BFMLALT and
	/// BFCVT. .NET has no class for them, and no type for such a number either: a BFloat16 number is the upper
	/// 16 bits of a <c>float</c> (its sign, its exponent and 7 bits of its fraction), and a vector of them is
	/// a vector of <c>ushort</c> here, each element the bits of one number. An extension:
	/// <see cref="IsSupported"/> is true in a build with --simd-extension bf16, and without it the methods
	/// throw.
	///
	/// A sum of products is computed as the processor does it: the two products of a dot product are added
	/// to each other first and then to the addend, and the sum of the two is rounded once. The results of
	/// numbers that all of this is exact for are the same everywhere; SPEC.md says what else to expect.
	///
	/// Tested on ARM64 (Linux and macOS): each method against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmBf16)]
	public abstract class Bf16 : AdvSimd
	{
		internal Bf16() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>BFDOT: each element gets the sum of the two products of the BFloat16 numbers of <paramref name="left"/> and <paramref name="right"/> that lie in it.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vbfdotq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> DotProduct(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>The dot product of every two numbers of <paramref name="left"/> with the same two numbers of <paramref name="right"/>: the ones of its pair <paramref name="rightIndex"/>.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vbfdotq_laneq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> DotProductBySelectedPair(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)3)] byte rightIndex);

		/// <summary>BFMMLA: each vector of 8 numbers is two rows of 4, and element 2 * i + j of the result gets the sum of the 4 products of row i of <paramref name="left"/> with row j of <paramref name="right"/>.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vbfmmlaq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MatrixMultiplyAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>BFMLALB: each element gets the product of the numbers with an even index that lie in it (the lower one of each pair).</summary>
		[NativeExtern(NativeTarget.C, "il2x_vbfmlalbq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningEvenAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>BFMLALT: the same for the numbers with an odd index.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vbfmlaltq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningOddAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right);

		/// <summary>The numbers with an even index, each times number <paramref name="rightIndex"/> of <paramref name="right"/>.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vbfmlalbq_laneq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningEvenBySelectedScalarAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		[NativeExtern(NativeTarget.C, "il2x_vbfmlaltq_laneq_f32", Header = "il2x_simd.h")]
		public static extern Vector128<float> MultiplyWideningOddBySelectedScalarAndAdd(Vector128<float> addend, Vector128<ushort> left, Vector128<ushort> right, [ConstantExpected(Max = (byte)7)] byte rightIndex);

		/// <summary>BFCVTN: four numbers rounded to BFloat16.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvt_bf16_f32", Header = "il2x_simd.h")]
		public static extern Vector64<ushort> ConvertToBFloat16(Vector128<float> value);

		/// <summary>BFCVTN: the same as the lower half of a vector whose upper half is 0.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtq_low_bf16_f32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToBFloat16Lower(Vector128<float> value);

		/// <summary>BFCVTN2: the same as the upper half of a vector with the lower half of <paramref name="lower"/>.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtq_high_bf16_f32", Header = "il2x_simd.h")]
		public static extern Vector128<ushort> ConvertToBFloat16Upper(Vector128<ushort> lower, Vector128<float> value);

		/// <summary>Four BFloat16 numbers as floats, which is exact.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvt_f32_bf16", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertToSingle(Vector64<ushort> value);

		/// <summary>The same for the lower four numbers of a vector.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtq_low_f32_bf16", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertToSingleLower(Vector128<ushort> value);

		/// <summary>The same for the upper four numbers of a vector.</summary>
		[NativeExtern(NativeTarget.C, "il2x_vcvtq_high_f32_bf16", Header = "il2x_simd.h")]
		public static extern Vector128<float> ConvertToSingleUpper(Vector128<ushort> value);

		/// <summary>BFCVT: one number rounded to BFloat16, as its bits.</summary>
		public static ushort ConvertToBFloat16(float value) => ConvertToBFloat16Lower(Vector128.CreateScalar(value)).ToScalar();

		/// <summary>One BFloat16 number as a float, which is exact.</summary>
		public static float ConvertToSingle(ushort value) => ConvertToSingleLower(Vector128.CreateScalar(value)).ToScalar();

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmBf16, Is64Bit = true)]
		public new abstract class Arm64 : AdvSimd.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
