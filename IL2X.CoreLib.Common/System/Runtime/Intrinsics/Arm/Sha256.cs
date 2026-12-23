using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The SHA-256 instructions of ARMv8. An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension sha256, and without it the methods throw.
	///
	/// Tested on ARM64 (Linux, Windows and macOS).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSha256)]
	public abstract class Sha256 : ArmBase
	{
		internal Sha256() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		/// <summary>Four rounds: the first four words of the hash after them.</summary>
		[NativeExtern(NativeTarget.C, "vsha256hq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> HashUpdate1(Vector128<uint> hash_abcd, Vector128<uint> hash_efgh, Vector128<uint> wk);

		/// <summary>Four rounds: the last four words of the hash after them, from the first four as they were before.</summary>
		[NativeExtern(NativeTarget.C, "vsha256h2q_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> HashUpdate2(Vector128<uint> hash_efgh, Vector128<uint> hash_abcd, Vector128<uint> wk);

		[NativeExtern(NativeTarget.C, "vsha256su0q_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ScheduleUpdate0(Vector128<uint> w0_3, Vector128<uint> w4_7);

		[NativeExtern(NativeTarget.C, "vsha256su1q_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> ScheduleUpdate1(Vector128<uint> w0_3, Vector128<uint> w8_11, Vector128<uint> w12_15);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSha256, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
