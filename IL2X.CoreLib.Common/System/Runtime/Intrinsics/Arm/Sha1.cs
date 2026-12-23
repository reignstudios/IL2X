using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The SHA-1 instructions of ARMv8. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension sha1, and without it the methods throw.
	///
	/// Deviation from .NET, where Vector64&lt;T&gt; is a register: it is plain code here (see <see cref="AdvSimd"/>),
	/// so the methods that take the fifth word of the hash as a Vector64 read the number out of it and give it
	/// to the instruction, which has the same result.
	///
	/// Tested on ARM64 (Linux, Windows and macOS).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSha1)]
	public abstract class Sha1 : ArmBase
	{
		internal Sha1() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>The word turned left by 30 bits: what the first word of the hash is after four rounds, as the fifth.</summary>
		public static Vector64<uint> FixedRotate(Vector64<uint> hash_e) => Vector64.CreateScalar(FixedRotate(hash_e.ToScalar()));

		/// <summary>Four rounds with the function of rounds 0 to 19.</summary>
		public static Vector128<uint> HashUpdateChoose(Vector128<uint> hash_abcd, Vector64<uint> hash_e, Vector128<uint> wk) => HashUpdateChoose(hash_abcd, hash_e.ToScalar(), wk);

		/// <summary>Four rounds with the function of rounds 40 to 59.</summary>
		public static Vector128<uint> HashUpdateMajority(Vector128<uint> hash_abcd, Vector64<uint> hash_e, Vector128<uint> wk) => HashUpdateMajority(hash_abcd, hash_e.ToScalar(), wk);

		/// <summary>Four rounds with the function of rounds 20 to 39 and 60 to 79.</summary>
		public static Vector128<uint> HashUpdateParity(Vector128<uint> hash_abcd, Vector64<uint> hash_e, Vector128<uint> wk) => HashUpdateParity(hash_abcd, hash_e.ToScalar(), wk);

		[NativeExtern(NativeTarget.C, "vsha1su0q_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ScheduleUpdate0(Vector128<uint> w0_3, Vector128<uint> w4_7, Vector128<uint> w8_11);

		[NativeExtern(NativeTarget.C, "vsha1su1q_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ScheduleUpdate1(Vector128<uint> tw0_3, Vector128<uint> w12_15);

		[NativeExtern(NativeTarget.C, "vsha1h_u32", Header = "il2x_simd.h")]
		private static extern uint FixedRotate(uint hash_e);

		[NativeExtern(NativeTarget.C, "vsha1cq_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> HashUpdateChoose(Vector128<uint> hash_abcd, uint hash_e, Vector128<uint> wk);

		[NativeExtern(NativeTarget.C, "vsha1mq_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> HashUpdateMajority(Vector128<uint> hash_abcd, uint hash_e, Vector128<uint> wk);

		[NativeExtern(NativeTarget.C, "vsha1pq_u32", Header = "il2x_simd.h")]
		private static extern Vector128<uint> HashUpdateParity(Vector128<uint> hash_abcd, uint hash_e, Vector128<uint> wk);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSha1, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
