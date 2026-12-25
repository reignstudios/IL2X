using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using IL2X;

namespace System.Runtime.Intrinsics.Extensions.Arm
{
	/// <summary>
	/// The SHA-512 instructions of ARMv8.2: two halves of a round of SHA-512 (SHA512H, SHA512H2) and the two
	/// steps of its message schedule (SHA512SU0, SHA512SU1). .NET has no class for them. A CPU has them
	/// together with the SHA-3 instructions and the compilers switch both on with one option, so
	/// <see cref="IsSupported"/> is true in a build with --simd-extension sha3, and without it the methods
	/// throw.
	///
	/// Tested on ARM64 (Linux, Windows and macOS): each method against plain code, and a whole hash against
	/// the one of the standard (Tests/IntrinsicsExtensions).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSha3)]
	public abstract class Sha512 : ArmBase
	{
		internal Sha512() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>SHA512H: the half of two rounds that gives the new E and F, in a vector with F in its upper half.</summary>
		[NativeExtern(NativeTarget.C, "vsha512hq_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> HashUpdate1(Vector128<ulong> hash_ed, Vector128<ulong> hash_gf, Vector128<ulong> kwh_kwh2);

		/// <summary>SHA512H2: the half of two rounds that gives the new A and B.</summary>
		[NativeExtern(NativeTarget.C, "vsha512h2q_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> HashUpdate2(Vector128<ulong> sum_ab, Vector128<ulong> hash_c_, Vector128<ulong> hash_ab);

		/// <summary>SHA512SU0: the first step for two words of the message schedule (the small sigma 0 of the next two words is added).</summary>
		[NativeExtern(NativeTarget.C, "vsha512su0q_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ScheduleUpdate0(Vector128<ulong> w0_1, Vector128<ulong> w2_);

		/// <summary>SHA512SU1: the second step (the small sigma 1 of two earlier words and two more words are added).</summary>
		[NativeExtern(NativeTarget.C, "vsha512su1q_u64", Header = "il2x_simd.h")]
		public static extern Vector128<ulong> ScheduleUpdate1(Vector128<ulong> s01_s02, Vector128<ulong> w14_15, Vector128<ulong> w9_10);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSha3, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
