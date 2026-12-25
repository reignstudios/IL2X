using System.Diagnostics.CodeAnalysis;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.X86
{
	/// <summary>
	/// The SHA instructions of x86 (SHA-NI), for SHA-1 and SHA-256. .NET has no class for them. An extension:
	/// <see cref="IsSupported"/> is true in a build with --simd-extension sha, and without it the methods throw
	/// PlatformNotSupportedException.
	///
	/// The methods are the instructions: a vector holds four numbers of the hash, the first one in its highest
	/// element for SHA-1 (A, B, C, D) and as the documentation of the processor has them for SHA-256.
	///
	/// Tested on x64 (Windows and Linux): against plain code (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.X86Sha)]
	public abstract class Sha : Sse2
	{
		internal Sha() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>SHA1MSG1: the first step of the next four words of the message of SHA-1.</summary>
		[NativeExtern(NativeTarget.C, "_mm_sha1msg1_epu32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Sha1MessageSchedule1(Vector128<uint> left, Vector128<uint> right);

		/// <summary>SHA1MSG2: the last step of the next four words of the message of SHA-1.</summary>
		[NativeExtern(NativeTarget.C, "_mm_sha1msg2_epu32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Sha1MessageSchedule2(Vector128<uint> left, Vector128<uint> right);

		/// <summary>SHA1NEXTE: the value E after four rounds, added to the highest element of the message words.</summary>
		[NativeExtern(NativeTarget.C, "_mm_sha1nexte_epu32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Sha1NextE(Vector128<uint> state, Vector128<uint> message);

		/// <summary>SHA1RNDS4: four rounds of SHA-1 with the function and the constant of the rounds 0 to 19 (0), 20 to 39 (1), 40 to 59 (2) or 60 to 79 (3).</summary>
		[NativeExtern(NativeTarget.C, "_mm_sha1rnds4_epu32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Sha1FourRounds(Vector128<uint> state, Vector128<uint> message, [ConstantExpected(Max = (byte)3)] byte function);

		/// <summary>SHA256MSG1: the first step of the next four words of the message of SHA-256.</summary>
		[NativeExtern(NativeTarget.C, "_mm_sha256msg1_epu32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Sha256MessageSchedule1(Vector128<uint> left, Vector128<uint> right);

		/// <summary>SHA256MSG2: the last step of the next four words of the message of SHA-256.</summary>
		[NativeExtern(NativeTarget.C, "_mm_sha256msg2_epu32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Sha256MessageSchedule2(Vector128<uint> left, Vector128<uint> right);

		/// <summary>SHA256RNDS2: two rounds of SHA-256. <paramref name="state"/> holds C, D, G, H, <paramref name="other"/> A, B, E, F, and the two low elements of the third vector the two message words with their constants added.</summary>
		[NativeExtern(NativeTarget.C, "_mm_sha256rnds2_epu32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Sha256TwoRounds(Vector128<uint> state, Vector128<uint> other, Vector128<uint> messageAndConstants);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.X86Sha, Is64Bit = true)]
		public new abstract class X64 : Sse2.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
