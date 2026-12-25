using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// The SHA-512 instructions of x86. .NET has no class for them. An extension: <see cref="IsSupported"/> is
	/// true in a build with --simd-extension sha512, and without it the methods throw PlatformNotSupportedException.
	///
	/// Tested on x64 (Windows): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.X86Sha512)]
	public abstract class Sha512 : Avx2
	{
		internal Sha512() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>VSHA512MSG1: the first step of the next four words of the message.</summary>
		[NativeExtern(NativeTarget.C, "_mm256_sha512msg1_epi64", Header = "il2x_simd.h")]
		public static extern Vector256<ulong> MessageSchedule1(Vector256<ulong> left, Vector128<ulong> right);

		/// <summary>VSHA512MSG2: the last step of the next four words of the message.</summary>
		[NativeExtern(NativeTarget.C, "_mm256_sha512msg2_epi64", Header = "il2x_simd.h")]
		public static extern Vector256<ulong> MessageSchedule2(Vector256<ulong> left, Vector256<ulong> right);

		/// <summary>VSHA512RNDS2: two rounds. <paramref name="state"/> holds C, D, G, H, <paramref name="other"/> A, B, E, F, and the third vector the two message words with their constants added.</summary>
		[NativeExtern(NativeTarget.C, "_mm256_sha512rnds2_epi64", Header = "il2x_simd.h")]
		public static extern Vector256<ulong> TwoRounds(Vector256<ulong> state, Vector256<ulong> other, Vector128<ulong> messageAndConstants);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.X86Sha512, Is64Bit = true)]
		public new abstract class X64 : Avx2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
