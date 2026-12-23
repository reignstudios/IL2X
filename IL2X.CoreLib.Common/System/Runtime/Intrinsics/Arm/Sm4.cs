using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The SM4 instructions of ARMv8.2: four rounds of the cipher (SM4E) and four round keys (SM4EKEY). An
	/// extension: <see cref="IsSupported"/> is true in a build with --simd-extension sm4, and without it the
	/// methods throw. Not for macOS: no CPU of Apple has these instructions.
	///
	/// Tested on ARM64 (Linux): both methods are compared with what .NET 11 computes (Tests/Neon).
	/// </summary>
	[InstructionSet(InstructionSet.ArmSm4)]
	public abstract class Sm4 : ArmBase
	{
		internal Sm4() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "vsm4eq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> Encode(Vector128<uint> value, Vector128<uint> roundKeys);

		[NativeExtern(NativeTarget.C, "vsm4ekeyq_u32", Header = "il2x_simd.h")]
		public static extern Vector128<uint> KeyUpdate(Vector128<uint> value, Vector128<uint> constant);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmSm4, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
