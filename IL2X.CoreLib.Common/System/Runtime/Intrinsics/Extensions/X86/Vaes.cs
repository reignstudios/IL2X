using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// VAES: a round of AES on every 128 bits of a wider vector, what the class Aes does for one block.
	/// .NET has no class for it. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension vaes, which also has the class Aes, and without it the methods throw
	/// PlatformNotSupportedException. The class <see cref="V512"/> is there in such a build for x86-64-v4.
	///
	/// Tested on x64 (Windows and Linux): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.Vaes)]
	public abstract class Vaes : Avx2
	{
		internal Vaes() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm256_aesdec_epi128", Header = "il2x_simd.h")]
		public static extern Vector256<byte> Decrypt(Vector256<byte> value, Vector256<byte> roundKey);

		[NativeExtern(NativeTarget.C, "_mm256_aesdeclast_epi128", Header = "il2x_simd.h")]
		public static extern Vector256<byte> DecryptLast(Vector256<byte> value, Vector256<byte> roundKey);

		[NativeExtern(NativeTarget.C, "_mm256_aesenc_epi128", Header = "il2x_simd.h")]
		public static extern Vector256<byte> Encrypt(Vector256<byte> value, Vector256<byte> roundKey);

		[NativeExtern(NativeTarget.C, "_mm256_aesenclast_epi128", Header = "il2x_simd.h")]
		public static extern Vector256<byte> EncryptLast(Vector256<byte> value, Vector256<byte> roundKey);

		/// <summary>The instructions on 512 bit vectors: there in a build with the extension for x86-64-v4.</summary>
		[InstructionSet(InstructionSet.VaesV512)]
		public abstract class V512
		{
			internal V512() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "_mm512_aesdec_epi128", Header = "il2x_simd.h")]
			public static extern Vector512<byte> Decrypt(Vector512<byte> value, Vector512<byte> roundKey);

			[NativeExtern(NativeTarget.C, "_mm512_aesdeclast_epi128", Header = "il2x_simd.h")]
			public static extern Vector512<byte> DecryptLast(Vector512<byte> value, Vector512<byte> roundKey);

			[NativeExtern(NativeTarget.C, "_mm512_aesenc_epi128", Header = "il2x_simd.h")]
			public static extern Vector512<byte> Encrypt(Vector512<byte> value, Vector512<byte> roundKey);

			[NativeExtern(NativeTarget.C, "_mm512_aesenclast_epi128", Header = "il2x_simd.h")]
			public static extern Vector512<byte> EncryptLast(Vector512<byte> value, Vector512<byte> roundKey);
		}

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.Vaes, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
