using System.Diagnostics.CodeAnalysis;
using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>AES-NI: the rounds of AES. It is part of no level of --simd-level (a CPU of any level has it or not): IsSupported is true in a build with --simd-extension aes, and without it the methods throw PlatformNotSupportedException.</summary>
	[InstructionSet(InstructionSet.X86Aes)]
	public abstract unsafe class Aes : Sse2
	{
		internal Aes() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_mm_aesdec_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Decrypt(Vector128<byte> value, Vector128<byte> roundKey);

		[NativeExtern(NativeTarget.C, "_mm_aesdeclast_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> DecryptLast(Vector128<byte> value, Vector128<byte> roundKey);

		[NativeExtern(NativeTarget.C, "_mm_aesenc_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> Encrypt(Vector128<byte> value, Vector128<byte> roundKey);

		[NativeExtern(NativeTarget.C, "_mm_aesenclast_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> EncryptLast(Vector128<byte> value, Vector128<byte> roundKey);

		[NativeExtern(NativeTarget.C, "_mm_aesimc_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> InverseMixColumns(Vector128<byte> value);

		[NativeExtern(NativeTarget.C, "_mm_aeskeygenassist_si128", Header = "il2x_simd.h")]
		public static extern Vector128<byte> KeygenAssist(Vector128<byte> value, [ConstantExpected] byte control);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.X86Aes, Is64Bit = true)]
		public new abstract class X64 : Sse2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
