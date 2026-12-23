using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The AES instructions of ARMv8 and the multiplication of polynomials of 64 bits (PMULL). An extension:
	/// <see cref="IsSupported"/> is true in a build with --simd-extension aes, and without it the methods throw.
	///
	/// Deviation from .NET, where Vector64&lt;T&gt; is a register: it is plain code here (see <see cref="AdvSimd"/>),
	/// so PolynomialMultiplyWideningLower reads the numbers out of its vectors and gives them to the
	/// instruction, which has the same result.
	///
	/// Tested on ARM64 (Linux, Windows and macOS).
	/// </summary>
	[InstructionSet(InstructionSet.ArmAes)]
	public abstract class Aes : ArmBase
	{
		internal Aes() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>One round of decryption without its last step: the round key is added, then the rows are shifted back and the bytes substituted back.</summary>
		[NativeExtern(NativeTarget.C, "vaesdq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Decrypt(Vector128<byte> value, Vector128<byte> roundKey);

		/// <summary>One round of encryption without its last step: the round key is added, then the bytes are substituted and the rows shifted.</summary>
		[NativeExtern(NativeTarget.C, "vaeseq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Encrypt(Vector128<byte> value, Vector128<byte> roundKey);

		[NativeExtern(NativeTarget.C, "vaesimcq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> InverseMixColumns(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "vaesmcq_u8", Header = "il2x_simd.h")]
		public static extern Vector128<byte> MixColumns(Vector128<byte> value);

		public static Vector128<long> PolynomialMultiplyWideningLower(Vector64<long> left, Vector64<long> right) => PolynomialMultiply(left.ToScalar(), right.ToScalar());

		public static Vector128<ulong> PolynomialMultiplyWideningLower(Vector64<ulong> left, Vector64<ulong> right) => PolynomialMultiply(left.ToScalar(), right.ToScalar());

		[NativeExtern(NativeTarget.C, "il2x_arm_pmull_high_s64", Header = "il2x_simd.h")]
		public static extern Vector128<long> PolynomialMultiplyWideningUpper(Vector128<long> left, Vector128<long> right);

		[NativeExtern(NativeTarget.C, "il2x_arm_pmull_high_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> PolynomialMultiplyWideningUpper(Vector128<ulong> left, Vector128<ulong> right);

		[NativeExtern(NativeTarget.C, "il2x_arm_pmull_s64", Header = "il2x_simd.h")]
		private static extern Vector128<long> PolynomialMultiply(long left, long right);

		[NativeExtern(NativeTarget.C, "il2x_arm_pmull_u64", Header = "il2x_simd.h")]
		private static extern Vector128<ulong> PolynomialMultiply(ulong left, ulong right);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmAes, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
