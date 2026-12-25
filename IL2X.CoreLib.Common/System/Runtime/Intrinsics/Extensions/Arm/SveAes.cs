using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The AES instructions of SVE2 (AESE, AESD, AESMC, AESIMC on SVE registers). .NET has no class for them.
	/// An extension: <see cref="IsSupported"/> is true in a build with --simd-extension sveaes, which is a
	/// build with SVE2 too, and without it the methods throw.
	///
	/// The vectors are Vector&lt;T&gt; of 128 bits, as in the class Sve, and the functions are those of
	/// il2x_simd.h.
	///
	/// Tested on Linux ARM64 (Cortex-A720) and Windows ARM64 (Nvidia N1X): each method against plain code
	/// (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSveAes)]
	public abstract class SveAes : ArmBase
	{
		internal SveAes() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>AESD: one round of decryption without its last step (the key is added first, then the rows are shifted back and the bytes substituted back).</summary>
		public static Vector<byte> Decrypt(Vector<byte> value, Vector<byte> roundKey) => Decrypt128(value.AsVector128(), roundKey.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_aesd_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Decrypt128(Vector128<byte> value, Vector128<byte> roundKey);

		/// <summary>AESE: one round of encryption without its last step (the key is added first, then the rows are shifted and the bytes substituted).</summary>
		public static Vector<byte> Encrypt(Vector<byte> value, Vector<byte> roundKey) => Encrypt128(value.AsVector128(), roundKey.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_aese_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> Encrypt128(Vector128<byte> value, Vector128<byte> roundKey);

		/// <summary>AESIMC: the columns mixed back.</summary>
		public static Vector<byte> InverseMixColumns(Vector<byte> value) => InverseMixColumns128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_aesimc_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> InverseMixColumns128(Vector128<byte> value);

		/// <summary>AESMC: the columns mixed.</summary>
		public static Vector<byte> MixColumns(Vector<byte> value) => MixColumns128(value.AsVector128()).AsVector();
		[NativeExtern(NativeTarget.C, "il2x_svo_aesmc_u8", Header = "il2x_simd.h")]
		private static extern Vector128<byte> MixColumns128(Vector128<byte> value);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSveAes, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
