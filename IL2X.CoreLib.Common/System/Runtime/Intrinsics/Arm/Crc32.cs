using IL2X;

namespace System.Runtime.Intrinsics.Arm
{
	/// <summary>
	/// The CRC32 instructions of ARMv8, for the polynomial of zlib and Ethernet (ComputeCrc32) and for the one of
	/// Castagnoli (ComputeCrc32C). An extension: <see cref="IsSupported"/> is true in a build with
	/// --simd-extension crc32, and without it the methods throw.
	///
	/// Tested on ARM64 (Linux, Windows and macOS).
	/// </summary>
	[InstructionSet(InstructionSet.ArmCrc32)]
	public abstract class Crc32 : ArmBase
	{
		internal Crc32() { }

		public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

		[NativeExtern(NativeTarget.C, "__crc32b", Header = "il2x_simd.h")]
		public static extern uint ComputeCrc32(uint crc, byte data);

		[NativeExtern(NativeTarget.C, "__crc32h", Header = "il2x_simd.h")]
		public static extern uint ComputeCrc32(uint crc, ushort data);

		[NativeExtern(NativeTarget.C, "__crc32w", Header = "il2x_simd.h")]
		public static extern uint ComputeCrc32(uint crc, uint data);

		/// <summary>The form on a number of the size of a pointer: eight bytes in a 64 bit process, four otherwise.</summary>
		[NativeExtern(NativeTarget.C, "il2x_arm_crc32_pointer", Header = "il2x_simd.h")]
		public static extern uint ComputeCrc32(uint crc, nuint data);

		[NativeExtern(NativeTarget.C, "__crc32cb", Header = "il2x_simd.h")]
		public static extern uint ComputeCrc32C(uint crc, byte data);

		[NativeExtern(NativeTarget.C, "__crc32ch", Header = "il2x_simd.h")]
		public static extern uint ComputeCrc32C(uint crc, ushort data);

		[NativeExtern(NativeTarget.C, "__crc32cw", Header = "il2x_simd.h")]
		public static extern uint ComputeCrc32C(uint crc, uint data);

		[NativeExtern(NativeTarget.C, "il2x_arm_crc32c_pointer", Header = "il2x_simd.h")]
		public static extern uint ComputeCrc32C(uint crc, nuint data);

		/// <summary>The instructions that only exist in 64 bit processes.</summary>
		[InstructionSet(InstructionSet.ArmCrc32, Is64Bit = true)]
		public new abstract class Arm64 : ArmBase.Arm64
		{
			internal Arm64() { }

			public static new extern bool IsSupported { [RuntimeIntrinsic(RuntimeIntrinsics.InstructionSetIsSupported)] get; }

			[NativeExtern(NativeTarget.C, "__crc32d", Header = "il2x_simd.h")]
			public static extern uint ComputeCrc32(uint crc, ulong data);

			[NativeExtern(NativeTarget.C, "__crc32cd", Header = "il2x_simd.h")]
			public static extern uint ComputeCrc32C(uint crc, ulong data);
		}
	}
}
