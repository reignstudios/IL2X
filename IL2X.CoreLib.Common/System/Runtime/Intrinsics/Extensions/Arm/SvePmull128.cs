using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The products of polynomials of 64 bits of SVE2 (PMULLB and PMULLT with a result of 128 bits). .NET has
	/// no class for them: its class Sve2 has the forms with results of 16 and 64 bits, which every CPU with
	/// SVE2 has. An extension: <see cref="IsSupported"/> is true in a build with --simd-extension
	/// svepmull128, which is a build with SVE2 and with the AES instructions of SVE2 too (a CPU with these
	/// has those, and the compilers have one option for both), and without it the methods throw. Not every
	/// CPU with <see cref="SveAes"/> has them: the Nvidia N1X does not.
	///
	/// Tested on Linux ARM64 (Cortex-A720) against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSvePmull128)]
	public abstract class SvePmull128 : ArmBase
	{
		internal SvePmull128() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>PMULLB: the product of the two lower numbers as polynomials, 128 bits, its lower half first.</summary>
		public static Vector<ulong> PolynomialMultiplyWideningEven(Vector<ulong> left, Vector<ulong> right) => Even128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_pmullb_pair_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Even128(Vector128<ulong> left, Vector128<ulong> right);

		/// <summary>PMULLT: the product of the two upper numbers as polynomials, 128 bits, its lower half first.</summary>
		public static Vector<ulong> PolynomialMultiplyWideningOdd(Vector<ulong> left, Vector<ulong> right) => Odd128(left.AsVector128(), right.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_pmullt_pair_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> Odd128(Vector128<ulong> left, Vector128<ulong> right);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSvePmull128, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
