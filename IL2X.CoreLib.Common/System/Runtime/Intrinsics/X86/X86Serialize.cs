using IL2X;

namespace System.Runtime.Intrinsics.X86
{
	/// <summary>
	/// SERIALIZE: one instruction that lets everything before it finish, which is what a measurement or code
	/// that has just been written needs. It is part of no level of --simd-level: IsSupported is true in a build with
	/// --simd-extension serialize, and without it the method throws PlatformNotSupportedException.
	/// </summary>
	[InstructionSet(InstructionSet.X86Serialize)]
	public abstract class X86Serialize : X86Base
	{
		internal X86Serialize() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "_serialize", Header = "il2x_simd.h")]
		public static extern void Serialize();

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.X86Serialize, Is64Bit = true)]
		public new abstract class X64 : X86Base.X64
		{
			internal X64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }
		}
	}
}
